using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Semicolon.Core;

namespace Semicolon.Games.Puzzle
{
    public enum PuzzleResult : byte { None, Won, Lost }

    // 1막 규칙: PC 플레이어는 "어느 구획에서 새는지"를 보고, VR 플레이어는 "어느 밸브가 그 구획용인지"를 안다.
    // 둘이 말로 정보를 합쳐서 밸브를 순서대로 닫는다.
    // 모든 판정은 Host(PC)에서만 한다. 클라이언트(VR)는 "이 밸브를 눌렀다"는 요청만 보낸다.
    // 이 오브젝트는 씬에 미리 배치하고 NetworkObject를 같이 붙여야 한다.
    public sealed class PuzzleManager : NetworkBehaviour
    {
        [Header("퍼즐 데이터")]
        [SerializeField] private ValveDefinition[] valves;
        [Tooltip("valves와 같은 개수. 예: A-7, C-7, D-3, A-3")]
        [SerializeField] private string[] sectorCodes;
        [SerializeField] private CoopGameState gameState;

        [Header("1막 규칙")]
        [SerializeField] private int solvesToWin = 5;
        [SerializeField] private int maxMistakes = 3;
        [SerializeField] private float roundSeconds = 120f;

        [Header("테스트용 (에디터 혼자 시험할 때)")]
        [Tooltip("켜면 2인 접속이 있어야 시작된다. 혼자 시험할 때만 끈다.")]
        [SerializeField] private bool requireTwoPlayers = true;
        [Tooltip("켜면 Host도 밸브 요청을 보낼 수 있다. 실제 플레이 때는 끈다.")]
        [SerializeField] private bool allowHostDebugInput = false;

        // 모든 기기가 같은 값을 읽는 상태. 쓰기는 서버만 가능하다.
        public readonly NetworkVariable<bool> Running = new();
        readonly NetworkVariable<double> endingStart = new();
        public float EndingAge => Mathf.Max(0, (float)(NetworkManager.ServerTime.Time - endingStart.Value));
        public readonly NetworkVariable<PuzzleResult> Result = new();
        public readonly NetworkVariable<int> Seed = new();
        public readonly NetworkVariable<int> CurrentLeakSector = new(-1);
        public readonly NetworkVariable<int> Solved = new();
        public readonly NetworkVariable<int> Mistakes = new();
        // 남은 시간을 매 프레임 동기화하지 않고, "끝나는 서버 시각" 하나만 공유한다.
        public readonly NetworkVariable<bool> Practice=new();
        public readonly NetworkVariable<double> PracticeEnd=new();
        public bool PracticeComplete=>PracticeEnd.Value>0;
        bool enterReleased, gripReleased;
        [Header("PC 달리기")]
        [Min(1)] public float sprintMultiplier=1.6f;
        [Min(.01f)] public float sprintAcceleration=.32f;
        [Min(.01f)] public float sprintDeceleration=.24f;
        public bool cameraBob=true;
        public const float IntroDuration=7.5f;
        public readonly NetworkVariable<double> IntroUntil = new();
        public bool Briefing => IntroUntil.Value>0;
        public float BriefingTime => IntroDuration-(float)(IntroUntil.Value-NetworkManager.ServerTime.Time);
        public bool Instructions => Briefing && NetworkManager.ServerTime.Time>=IntroUntil.Value;
        public const float HoldSeconds=1.35f;
        public readonly NetworkVariable<float> PcReady=new(), VrReady=new();
        double remoteUntil;
        float nextSend;
        bool sent;
        public readonly NetworkVariable<bool> BreakerHeld=new();
        public bool CanWire=>Solo || BreakerHeld.Value;
        public void SetBreaker(bool held)
        {
            if(!IsHost || Solo)return;
            bool active=held && Running.Value && Mission==3 && Unlocked.Value;
            if(BreakerHeld.Value==active)return;
            BreakerHeld.Value=active;
            if(!active)Plug.Value=-1;
            Revision.Value++;
        }

        public bool FinalSync=>Running.Value && Mission==2 && Progress.Value==2;
        double HoldPhase=>FinalSync?-Seed.Value:PracticeComplete?PracticeEnd.Value:IntroUntil.Value;
        double lastHoldPhase;
        void SyncTick()
        {
            bool press=Keyboard.current?.enterKey.isPressed==true;
            enterReleased|=!press;
            bool pc=enterReleased && press;
            bool vr=Solo || (gripReleased && NetworkManager.ServerTime.Time<remoteUntil);
            PcReady.Value=pc && vr?Advance(PcReady.Value,true):0;
            VrReady.Value=vr?1:0;
            if(PcReady.Value<1)return;
            Progress.Value=0;
            Solved.Value=solvesToWin;
            Finish(true);
        }

        public void SetQuestHold(bool pressed)
        {
            if(IsHost || (!Instructions && !Practice.Value && !FinalSync)){sent=false;return;}
            if(lastHoldPhase==HoldPhase && pressed==sent && (!pressed || Time.unscaledTime<nextSend)) return;
            sent=pressed;
            nextSend=Time.unscaledTime+.12f;
            lastHoldPhase=HoldPhase;
            HoldRpc(pressed,HoldPhase);
        }

        [Rpc(SendTo.Server,InvokePermission=RpcInvokePermission.Everyone)]
        void HoldRpc(bool pressed,double intro,RpcParams rpc=default)
        {
            ulong id=rpc.Receive.SenderClientId;
            if((!Instructions && !Practice.Value && !FinalSync) || intro!=HoldPhase || Solo || id==NetworkManager.ServerClientId ||
                !NetworkManager.ConnectedClients.TryGetValue(id,out var c) || !c.PlayerObject ||
                !c.PlayerObject.TryGetComponent<CoopPlayer>(out var player) ||
                player.OwnerClientId!=id || player.Role!=CoopPlayer.PlayerRole.VR) return;
            if(FinalSync && !pressed)gripReleased=true;
            remoteUntil=pressed?NetworkManager.ServerTime.Time+.45:0;
        }

        static float Advance(float value,bool held)=>value>=1?1:held?
            Mathf.Min(1,value+Mathf.Min(.1f,Time.unscaledDeltaTime)/HoldSeconds):0;
        void ReadyTick()
        {
            if(!Solo && NetworkManager.ConnectedClientsIds.Count!=2)
            {
                IntroUntil.Value=0;
                PcReady.Value=VrReady.Value=0;
                return;
            }
            if(!Instructions) return;
            PcReady.Value=Advance(PcReady.Value,Keyboard.current?.enterKey.isPressed==true);
            VrReady.Value=Solo?1:Advance(VrReady.Value,NetworkManager.ServerTime.Time<remoteUntil);
            if(PcReady.Value>=1 && VrReady.Value>=1) StartRound();
        }

        public readonly NetworkVariable<double> RoundEndTime = new();

        // 서버만 아는 정보
        private int[] permutation;   // 구획 번호 -> 정답 밸브 번호
        private int[] leakOrder;     // 누출이 일어나는 구획 순서
        private int leakCursor;

        public readonly NetworkVariable<int> RemainingSeconds=new();
        public int Stars=>Result.Value==PuzzleResult.Won?Mathf.Clamp(3-Mistakes.Value,1,3):0;
        public float TimeLeft => Mathf.Max(0f, (float)(RoundEndTime.Value - NetworkManager.ServerTime.Time));
        int codeSeed;
        int[] codeOrder;
        public string SectorCode(int sector)
        {
            if(sector<0 || sector>=sectorCodes.Length)return "-";
            if(codeOrder==null || codeSeed!=Seed.Value)
            {
                codeSeed=Seed.Value;
                codeOrder=Shuffle(codeSeed ^ 9321,sectorCodes.Length);
            }
            return sectorCodes[codeOrder[sector]];
        }
        public ValveDefinition Valve(int index) => valves[index];

        // VR 콘솔의 안내판용: 같은 Seed에서 모든 기기가 같은 짝짓기를 계산한다.
        public int[] BuildPermutation() => Shuffle(Seed.Value, valves.Length);

        public int Target => solvesToWin;
        public int MistakeLimit => maxMistakes;
        public int SectorCount => sectorCodes.Length;
        public bool SoloTest => Solo;
        public readonly NetworkVariable<bool> Unlocked=new();
        public readonly NetworkVariable<int> Progress=new(), Cell=new(6), Revision=new();
        public int Mission=>Solved.Value==2?3:Solved.Value>=4?2:Solved.Value%2;
        public bool ReturnLeg=>Mission==2 && Progress.Value==1;
        public int Destination=>ReturnLeg?6:2;
        public int Required=>Solved.Value switch {1=>4,2=>2,3=>5,_=>1};
        int[] sequence, manifold;
        public int ValveSector=>CurrentLeakSector.Value;
        public readonly NetworkVariable<int> Plug=new(-1), WiredMask=new();
        public string WiringHint=>$"{manifold[0]+1}–{manifold[1]+1}   {manifold[2]+1}–{manifold[3]+1}";
        int Partner(int pin)=>manifold[System.Array.IndexOf(manifold,pin)^1];

        bool Connect(int pin)
        {
            if((WiredMask.Value & (1<<pin))!=0)return false;
            int from=Plug.Value;
            if(from<0){Plug.Value=pin;return false;}
            Plug.Value=-1;
            if(from==pin)return false;
            if(Partner(from)!=pin){Error();return false;}
            WiredMask.Value|=(1<<from)|(1<<pin);
            return ++Progress.Value==Required;
        }
        public string KeyLabel(int i)=>"ABCD"[Shuffle(Seed.Value ^ 1709,4)[i]].ToString();
        public string SequenceText {get;private set;}
        int PowerKey=>sequence[Solved.Value==3?4-Progress.Value:Progress.Value];
        void PreparePower()
        {
            sequence=Shuffle(Random.Range(1,int.MaxValue),4);
            if(Solved.Value==3)
            {
                System.Array.Resize(ref sequence,5);
                sequence[4]=sequence[Random.Range(0,3)];
            }
            SequenceText=string.Join(" ",System.Array.ConvertAll(sequence,KeyLabel));
        }
        public bool Blocked(int cell)=>cell==4 || cell==((((Seed.Value&1)==0)^ReturnLeg)?1:7);
        public int PracticeHint
        {
            get
            {
                if(!Solo || !Running.Value || !Unlocked.Value)return 0;
                if(Mission==0)return permutation[ValveSector]+1;
                if(Mission==1)return PowerKey+1;
                if(Mission==3)
                {
                    if(Plug.Value>=0)return Partner(Plug.Value)+1;
                    for(int pin=0;pin<4;pin++)if((WiredMask.Value & (1<<pin))==0)return pin+1;
                }
                int c=ReturnLeg?8-Cell.Value:Cell.Value;
                int key=Blocked(ReturnLeg?7:1)
                    ? (c==0||c==3?3:c==6||c==7?4:2)
                    : (c==8||c==5||c==6||c==3?2:4);
                return ReturnLeg?5-key:key;
            }
        }
        public void UnlockAt(int sector)
        {
            if(IsHost && Running.Value && !PracticeComplete && !FinalSync && sector==CurrentLeakSector.Value)Unlocked.Value=true;
        }

        private double nextRemoteInput;
        private bool Solo => Application.isEditor && !requireTwoPlayers && allowHostDebugInput;

#if UNITY_EDITOR
        public void ConfigureSolo()
        {
            if (!Application.isPlaying || IsSpawned) return;
            requireTwoPlayers = false;
            allowHostDebugInput = true;
        }
#endif

        public bool ValidSetup()
        {
            if (!gameState || valves == null || sectorCodes == null || valves.Length != 4 ||
                valves.Length != sectorCodes.Length || solvesToWin != 5 ||
                maxMistakes < 1 || roundSeconds <= 0) return false;
            for (int i = 0; i < valves.Length; i++)
            {
                if (!valves[i] || string.IsNullOrWhiteSpace(sectorCodes[i])) return false;
                for (int j = 0; j < i; j++)
                    if (valves[j] == valves[i] || sectorCodes[j] == sectorCodes[i]) return false;
            }
            return true;
        }

        public override void OnNetworkSpawn()
        {
            if (!ValidSetup()) Debug.LogError("[Puzzle] Invalid station configuration.", this);
            else
            {
                if (IsClient && !GetComponent<PuzzleAudio>()) gameObject.AddComponent<PuzzleAudio>();
                if (IsClient && !GetComponent<StationDeck>()) gameObject.AddComponent<StationDeck>();
                if (IsClient && (!IsHost || Solo) && !GetComponent<ValveConsole>()) gameObject.AddComponent<ValveConsole>();
                if (IsHost && !Solo) NetworkManager.SceneManager.OnLoadEventCompleted += OnStationLoaded;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (IsHost && !Solo && NetworkManager.SceneManager != null)
                NetworkManager.SceneManager.OnLoadEventCompleted -= OnStationLoaded;
        }

        void OnStationLoaded(string sceneName, LoadSceneMode mode, List<ulong> completed, List<ulong> timedOut)
        {
            if (sceneName == gameObject.scene.name && NetworkManager.ConnectedClientsIds.Count == 2 &&
                completed.Count == 2 && timedOut.Count == 0 && !Running.Value && !Briefing)
                BeginBriefing();
        }

        void BeginBriefing()
        {
            Result.Value=PuzzleResult.None;
            remoteUntil=0;
            PcReady.Value=VrReady.Value=0;
            IntroUntil.Value=NetworkManager.ServerTime.Time+IntroDuration;
        }

        // ---------- 서버: 라운드 시작과 종료 ----------

        public void StartRound()
        {
            if (!IsSpawned || !IsServer || Running.Value || !ValidSetup()) return;
            if ((!Solo || Briefing) && (!Instructions || PcReady.Value<1 || VrReady.Value<1)) return;
            if (Solo && NetworkManager.ConnectedClientsIds.Count != 1) return;
            if (!Solo)
            {
                if (!gameState.IsSpawned || NetworkManager.ConnectedClientsIds.Count != 2) return;
                if (gameState.Phase.Value != MatchPhase.Waiting) gameState.Restart();
                gameState.Begin();
                if (gameState.Phase.Value != MatchPhase.Playing) { Debug.LogWarning("[Puzzle] 2인 접속이 필요합니다.", this); return; }
            }

            LaunchFadeStart=-1f;
            Practice.Value=Briefing;
            IntroUntil.Value=0;
            if(Practice.Value)
            {
                PcReady.Value=VrReady.Value=0;
                enterReleased=gripReleased=false;
                remoteUntil=NetworkManager.ServerTime.Time+.45;
            }
            BeginPuzzle();
        }

        void FinishPractice()
        {
            Unlocked.Value=false;
            PracticeEnd.Value=NetworkManager.ServerTime.Time+.45;
            PcReady.Value=VrReady.Value=0;
            enterReleased=gripReleased=false;
            remoteUntil=PracticeEnd.Value;
        }

        internal const float FadeOut=.36f;
        internal float LaunchFadeStart { get; private set; } = -1f;

        void PracticeTick()
        {
            bool press=Keyboard.current?.enterKey.isPressed==true;
            bool pinch=NetworkManager.ServerTime.Time<remoteUntil;
            enterReleased|=!press;
            gripReleased|=!pinch;
            PcReady.Value=Advance(PcReady.Value,enterReleased && press);
            VrReady.Value=Solo?1:Advance(VrReady.Value,gripReleased && pinch);
            if(PcReady.Value<1 || VrReady.Value<1)return;
            if(!PracticeComplete){FinishPractice();return;}
            if(LaunchFadeStart<0)LaunchFadeStart=Time.unscaledTime;
            if(Time.unscaledTime-LaunchFadeStart<FadeOut)return;
            Practice.Value=false;
            PracticeEnd.Value=0;
            BeginPuzzle();
        }

        void BeginPuzzle()
        {
            int n = valves.Length;
            int seed=Random.Range(1,int.MaxValue);
            Seed.Value=seed==Seed.Value?seed+1:seed;
            permutation = Shuffle(Seed.Value, n);
            BreakerHeld.Value=false;
            Plug.Value=-1;
            WiredMask.Value=0;
            manifold=Shuffle(Random.Range(1,int.MaxValue),4);
            Unlocked.Value=false;
            Progress.Value=0;
            Cell.Value=6;
            Revision.Value++;
            leakOrder = Shuffle(unchecked(Seed.Value ^ 0x5bd1e995), n);
            // Visit each bay once before the bridge. Avoid short, straight runs.
            if(!Practice.Value)
            {
                int[][] routes={new[]{1,3,0,2,1},new[]{2,0,3,1,2},new[]{3,1,0,2,3},new[]{2,1,3,0,2}};
                leakOrder=routes[Seed.Value%routes.Length];
            }
            leakCursor = 0;

            nextRemoteInput = 0;
            Solved.Value = 0;
            Mistakes.Value = 0;
            Result.Value = PuzzleResult.None;
            CurrentLeakSector.Value = leakOrder[0];
            RoundEndTime.Value = NetworkManager.ServerTime.Time + roundSeconds;
            Running.Value = true;
        }

        private void Finish(bool won)
        {
            BreakerHeld.Value=false;
            Unlocked.Value=false;
            Practice.Value=false;
            PracticeEnd.Value=0;
            RemainingSeconds.Value=Mathf.CeilToInt(TimeLeft);
            Running.Value = false;
            endingStart.Value = NetworkManager.ServerTime.Time;
            Result.Value = won ? PuzzleResult.Won : PuzzleResult.Lost;
            CurrentLeakSector.Value = -1;
            if (!Solo && gameState != null)
            {
                if (won) gameState.Win(); else gameState.Lose();
            }
        }

        // ---------- 클라이언트 -> 서버 요청 ----------

        // VR 플레이어가 밸브를 눌렀다는 요청. Core의 NetworkButton과 같은 방식으로 누구나 보낼 수 있게 열어두고,
        // 서버가 보낸 사람, 게임 단계, 번호 범위를 직접 검사한다.
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void SubmitValveRpc(int valveIndex, int round = 0, int step = -1, int revision = -1, RpcParams rpc = default)
        {
            if (!IsServer || !IsSpawned || !Running.Value || permutation == null) return;
            if (PracticeComplete)return;
            if (!Practice.Value && TimeLeft <= 0) { Finish(false); return; }
            if (!Unlocked.Value || valveIndex < 0 || valveIndex >= permutation.Length) return;
            if(Mission==3 && (!CanWire || (!Solo && Keyboard.current?.eKey.isPressed!=true)))return;
            ulong sender = rpc.Receive.SenderClientId;
            if (!NetworkManager.ConnectedClients.TryGetValue(sender, out var client)) return;
            if (Solo)
            {
                if (!IsHost || sender != NetworkManager.ServerClientId || NetworkManager.ConnectedClientsIds.Count != 1) return;
            }
            else
            {
                if (round != Seed.Value || step != Solved.Value || revision!=Revision.Value) return;
                if (NetworkManager.ConnectedClientsIds.Count != 2 || gameState.Phase.Value != MatchPhase.Playing ||
                    !client.PlayerObject || !client.PlayerObject.TryGetComponent<CoopPlayer>(out var player) ||
                    player.Role != CoopPlayer.PlayerRole.VR || player.OwnerClientId != sender) return;
                if (!CanReachValve(player, valveIndex) || NetworkManager.ServerTime.Time < nextRemoteInput) return;
                nextRemoteInput = NetworkManager.ServerTime.Time + 0.25;
            }

            Revision.Value++;
            if(Mission==0)
            {
                if(valveIndex!=permutation[ValveSector]){Progress.Value=0;Error();return;}
            }
            if(Mission==3)
            {
                if(!Connect(valveIndex))return;
                BreakerHeld.Value=false;
            }
            if(Practice.Value)
            {
                FinishPractice();
                return;
            }
            if(Mission==1)
            {
                if(valveIndex!=PowerKey) {Progress.Value=0;Error();return;}
                Progress.Value++;
                if(Progress.Value<Required)return;
            }
            if(Mission==2)
            {
                int c=Cell.Value;
                int next=c+(valveIndex switch {0=>-1,1=>-3,2=>3,_=>1});
                if(next<0 || next>8 || (valveIndex==0 && c%3==0) || (valveIndex==3 && c%3==2))return;
                if(Blocked(next)){Cell.Value=ReturnLeg?2:6;Error();return;}
                Cell.Value=next;
                if(next!=Destination)return;
                if(!ReturnLeg){Progress.Value=1;return;}
                Unlocked.Value=false;
                Progress.Value=2;
                PcReady.Value=VrReady.Value=0;
                remoteUntil=0;
                enterReleased=gripReleased=false;
                return;
            }
            Unlocked.Value=false;
            Progress.Value=0;
            Solved.Value++;
            if(Solved.Value>=solvesToWin){Finish(true);return;}
            if(Mission==1)PreparePower();
            CurrentLeakSector.Value=leakOrder[++leakCursor];
        }

        void Error()
        {
            Mistakes.Value++;
            if(!Practice.Value && Mistakes.Value>=maxMistakes)Finish(false);
        }

        // The seated client aligns its tracking origin with the fixed server console.
        private bool CanReachValve(CoopPlayer player, int index)
        {
            var anchor = transform.TransformPoint(ValveConsole.Anchor(index, valves.Length));
            return (player.transform.position - anchor).sqrMagnitude <= 4f;
        }

        private void Update()
        {
            if (!IsSpawned) return;
            if (IsServer && Running.Value && ((!Practice.Value && TimeLeft <= 0f) || (!Solo && NetworkManager.ConnectedClientsIds.Count != 2))) Finish(false);
            if (IsHost)
            {
                if(Briefing) ReadyTick();
                else if(Practice.Value && Running.Value)PracticeTick();
                else if(FinalSync)SyncTick();
                DebugKeys();
            }
        }

        // ---------- 같은 Seed -> 같은 결과가 나오는 섞기 ----------

        // System.Random은 플랫폼마다 결과가 달라질 수 있어서(PC와 Quest) 직접 만든 xorshift를 쓴다.
        public static int[] Shuffle(int seed, int n)
        {
            var a = new int[n];
            for (int i = 0; i < n; i++) a[i] = i;
            uint s = unchecked((uint)seed * 2654435761u + 1u);
            if (s == 0) s = 1;
            for (int i = n - 1; i > 0; i--)
            {
                s ^= s << 13; s ^= s >> 17; s ^= s << 5;
                int j = (int)(s % (uint)(i + 1));
                (a[i], a[j]) = (a[j], a[i]);
            }
            return a;
        }

        // R: 라운드 시작, 숫자 1~9: 그 번호의 밸브를 누른 것으로 처리 (allowHostDebugInput이 켜져 있어야 함)
        private void DebugKeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.rKey.wasPressedThisFrame && !Running.Value && !Briefing &&
                (Solo || NetworkManager.ConnectedClientsIds.Count==2))
            {
                BeginBriefing();
            }
            if (!allowHostDebugInput || valves == null) return;
            for (int i = 0; i < valves.Length && i < 9; i++)
                if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) SubmitValveRpc(i);
        }

    }
}
