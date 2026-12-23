using Semicolon.Core;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Semicolon.Games.Puzzle
{
    public sealed class StationDeck : MonoBehaviour
    {
        PuzzleManager game;
        Camera view;
        SessionHud session;
        bool restoreSession;
        TransitHull hull;
        public BridgeDoor Door {get; private set;}
        MissionFinale finale;
        Font storyFont;
        public const string Radio=PuzzleCopy.Radio;
        public static string Transmission(float elapsed) =>
            Radio.Substring(0,Mathf.Clamp((int)(elapsed*11),0,Radio.Length));
        CoopPlayer paused;
        GUIStyle text;
        AudioSource alarm, gas;
        AudioClip beep, hiss;
        LineRenderer[] jets;
        Material vapor;
        LineRenderer outline;
        string LookHint=>Site==4?"오른쪽 계기판을 바라보세요":TransitHull.Side(Site)<0?"왼쪽 장치를 바라보세요":"오른쪽 장치를 바라보세요";

        bool FocusPanel()
        {
            Vector3 center=TransitHull.PanelPoint(Site);
            Vector3 delta=center-view.transform.position;
            bool bridge=Site==4;
            if(delta.sqrMagnitude>12.25f || Mathf.Abs(Offset)>2.65f ||
                (bridge && delta.z<0) || Vector3.Dot(view.transform.forward,delta.normalized)<.86f)return false;
            Vector3 side=bridge?Vector3.right*.58f:Vector3.forward*.94f;
            Vector3 up=Vector3.up*(bridge?.30f:TransitHull.Inset(Site)?.8f:1f);
            outline.SetPosition(0,center-side-up);
            outline.SetPosition(1,center-side+up);
            outline.SetPosition(2,center+side+up);
            outline.SetPosition(3,center+side-up);
            outline.enabled=true;
            return true;
        }
        float nextTone;
        int lastCue=-1;
        PuzzleResult observed;
        void SoundCue()
        {
            if(observed!=game.Result.Value)
            {
                observed=game.Result.Value;
                lastCue=-1;
                alarm.Stop();
            }
            if(observed==PuzzleResult.None)return;
            bool win=observed==PuzzleResult.Won;
            float t=finale.Age;
            int cue=win?(t<.35f?0:t<2?1:t<MissionFinale.End?2:t<MissionFinale.End+.4f?3:4):
                (t<4.4f?(int)(t/.66f):t<12?7:t<12.38f?8:t<12.76f?9:10);
            if(cue==lastCue)return;
            lastCue=cue;
            if(!win && cue==7)return;
            alarm.pitch=win?new[]{.74f,1f,1.27f,.82f,1.23f}[cue]:cue<7?1.24f-cue*.082f:1.45f;
            alarm.PlayOneShot(beep);
        }

        public bool Ready => view && hull;
        public int AlertSector { get; private set; } = -1;
        public bool Located { get; private set; }
        public int Site => AlertSector>=0 && game.Solved.Value==game.Target-1 ? 4 : AlertSector;
        Vector3 rest;
        float shakeUntil, feedbackUntil;
        int seenRevision, seenMistakes, seenSolved;
        string partnerAction;
        const float ShockDuration=.68f;
        DeckEquipment equipment;
        float Flash => Mathf.Clamp01((shakeUntil-Time.unscaledTime)/ShockDuration);
        float Offset => TransitHull.Bay(Site)-view.transform.position.z;

        void Awake()
        {
            game=GetComponent<PuzzleManager>();
            var root=new GameObject("Transit deck 07");
            root.transform.SetParent(transform,false);
            root.transform.localScale=new Vector3(TransitHull.Width,1,1);
            hull=root.AddComponent<TransitHull>();
            Door=gameObject.AddComponent<BridgeDoor>();
            equipment=gameObject.AddComponent<DeckEquipment>();
            if(!game.IsHost)
            {
                hull.HideClues();
                return;
            }
            finale=gameObject.AddComponent<MissionFinale>();
            storyFont=PuzzleStyle.Face;
            alarm=root.AddComponent<AudioSource>();
            gas=new GameObject("Leak").AddComponent<AudioSource>();
            gas.transform.SetParent(root.transform,false);
            gas.spatialBlend=1;
            gas.minDistance=2;
            gas.loop=true;
            gas.volume=.19f;
            alarm.volume=.11f;
            var samples=new float[24000];
            var random=new System.Random(21);
            float prev=0;
            for(int i=0;i<samples.Length;i++)
            {
                float noise=(float)random.NextDouble()-.5f;
                samples[i]=noise-prev;
                prev=noise;
            }
            hiss=AudioClip.Create("Oxygen vent",samples.Length,1,24000,false);
            hiss.SetData(samples,0);
            gas.clip=hiss;
            samples=new float[4800];
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/24000f;
                samples[i]=Mathf.Sin(Mathf.PI*i/samples.Length)*(.48f*Mathf.Sin(2*Mathf.PI*570*t)+.18f*Mathf.Sin(2*Mathf.PI*855*t));
            }
            beep=AudioClip.Create("Pressure alarm",samples.Length,1,24000,false);
            beep.SetData(samples,0);
            vapor=new Material(Resources.Load<Material>("QuestPanelBase"));
            vapor.SetColor("_BaseColor",new Color(.65f,.91f,1));
            outline=new GameObject("Focused equipment").AddComponent<LineRenderer>();
            outline.transform.SetParent(transform,false);
            outline.sharedMaterial=vapor;
            outline.useWorldSpace=true;
            outline.loop=true;
            outline.positionCount=4;
            outline.startWidth=outline.endWidth=.018f;
            outline.enabled=false;
            jets=new LineRenderer[24];
            for(int i=0;i<jets.Length;i++)
            {
                var l=new GameObject("Vapor").AddComponent<LineRenderer>();
                l.transform.SetParent(gas.transform,false);
                l.sharedMaterial=vapor;
                l.useWorldSpace=false;
                l.positionCount=2;
                l.startWidth=.014f; l.endWidth=.002f;
                jets[i]=l;
            }
            gas.gameObject.SetActive(false);
        }

        CharacterController runner;
        CoopPlayer walker;
        Vector3 lastStep;
        float sprint, normalFov, stepPhase, previousMinMove;
        AudioSource thump;
        AudioClip knock;
        float nextHit, hitAge=1, push;
        int hitIndex;
        Vector3 HullImpact(bool preview)
        {
            if(!game.Running.Value || game.Practice.Value || game.FinalSync || game.TimeLeft<6 ||
                preview || !runner.enabled || !runner.isGrounded)
            {
                hitAge=1;
                return Vector3.zero;
            }
            if(hitIndex<3 && Time.time>=nextHit)
            {
                hitIndex++;
                nextHit=Time.time+19+((roundSeed>>8*hitIndex)&7);
                hitAge=0;
                push=((roundSeed>>hitIndex)&1)==0?-.105f:.105f;
                thump.pitch=.91f+hitIndex*.055f;
                thump.PlayOneShot(knock,.5f);
            }
            if(hitAge>=.56f)return Vector3.zero;
            float previous=hitAge;
            hitAge+=Time.deltaTime;
            float amount=Mathf.SmoothStep(0,1,hitAge/.24f)-Mathf.SmoothStep(0,1,previous/.24f);
            if(amount>0)
            {
                runner.Move(new Vector3(push,-.006f,-.055f)*amount);
                lastStep=runner.transform.position;
            }
            float decay=Mathf.Clamp01(1-hitAge/.56f);
            return game.cameraBob?MissionFinale.Turbulence(hitAge,hitIndex*31)*(.052f*decay*decay):Vector3.zero;
        }

        AudioSource breath, heart;
        AudioClip breathing, heartbeat;

        void BuildVitals()
        {
            const int rate=24000;
            var impact=new float[rate];
            var rng=new System.Random(166);
            for(int i=0;i<impact.Length;i++)
            {
                float t=i/(float)rate;
                float bass=Mathf.Sin(305*t+5*(1-Mathf.Exp(-45*t)))*Mathf.Exp(-8*t);
                float clang=Mathf.Sin(1220*t)*Mathf.Exp(-12*t)+Mathf.Sin(2137*t)*Mathf.Exp(-17*t);
                impact[i]=Mathf.Min(1,t*350)*(.66f*bass+.11f*clang+.2f*((float)rng.NextDouble()-.5f)*Mathf.Exp(-42*t));
            }
            knock=AudioClip.Create("Hull strike",rate,1,rate,false);
            knock.SetData(impact,0);
            thump=gameObject.AddComponent<AudioSource>();
            var air=new float[rate*3];
            var beat=new float[rate];
            var noise=new System.Random(1107);
            float low=0, high=0;
            for(int i=0;i<air.Length;i++)
            {
                float t=i/(float)rate;
                float n=(float)noise.NextDouble()*2-1;
                low+=.075f*(n-low);
                high+=(t<1.15f?.38f:.24f)*(n-high);
                float phase=t<1.15f?t/1.15f:Mathf.Clamp01((t-1.25f)/1.65f);
                float envelope=Mathf.Sin(phase*Mathf.PI);
                air[i]=(high-low)*envelope*envelope*(t<1.15f?.86f:1.12f);
                if(i>=rate)continue;
                float u=t<.19f?t:t-.19f;
                beat[i]=Mathf.Sin(u*(t<.19f?430:550))*Mathf.Exp(-24*u)*
                    Mathf.Clamp01(u*160)*(t<.19f?1:.64f);
            }
            breathing=AudioClip.Create("Cabin breathing",air.Length,1,rate,false);
            breathing.SetData(air,0);
            heartbeat=AudioClip.Create("Cabin pulse",beat.Length,1,rate,false);
            heartbeat.SetData(beat,0);
            breath=gameObject.AddComponent<AudioSource>();
            heart=gameObject.AddComponent<AudioSource>();
            breath.clip=breathing;
            heart.clip=heartbeat;
            breath.loop=heart.loop=true;
        }

        void Vitals()
        {
            bool mission=game.Running.Value && !game.Practice.Value;
            float pressure=mission?Mathf.InverseLerp(60,0,game.TimeLeft):0;
            hull.WindowDamage(mission?.23f+.77f*pressure:0);
            breath.pitch=1+pressure*.64f;
            heart.pitch=1.12f+pressure*.94f;
            breath.volume=.24f*pressure;
            heart.volume=.21f*pressure*pressure;
            if(pressure>0 && !heart.isPlaying){heart.Play();breath.Play();}
            if(pressure==0 && heart.isPlaying){heart.Stop();breath.Stop();}
        }

        AudioSource boots;
        AudioClip footfall;
        Vector3 gait;
        float stepWeight;
        void BootSound()
        {
            boots=gameObject.AddComponent<AudioSource>();
            boots.playOnAwake=false;
            const int rate=24000;
            var samples=new float[rate/4];
            var random=new System.Random(735);
            float low=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate;
                low+=.19f*((float)random.NextDouble()*2-1-low);
                float toe=Mathf.Max(0,t-.046f);
                samples[i]=Mathf.Clamp01(t*600)*(
                    .42f*Mathf.Sin(6.283f*(118-132*t)*t)*Mathf.Exp(-29*t)+
                    low*(.9f*Mathf.Exp(-68*t)+.42f*Mathf.Exp(-50*toe)*Mathf.Clamp01(toe*600))+
                    .073f*Mathf.Sin(6.283f*426*t)*Mathf.Exp(-21*t));
            }
            footfall=AudioClip.Create("Deck contact",samples.Length,1,rate,false);
            footfall.SetData(samples,0);
        }

        Vector3 RunPC(bool preview)
        {
            if(!runner || !view)return Vector3.zero;
            Vector3 stride=runner.transform.position-lastStep;
            stride.y=0;
            var kb=Keyboard.current;
            float dt=Time.deltaTime;
            bool active=game.Result.Value==PuzzleResult.None && !game.Briefing && !game.PracticeComplete && !preview &&
                runner.enabled && runner.isGrounded && dt>0 && kb!=null;
            bool moving=active && (kb.wKey.isPressed || kb.sKey.isPressed || kb.aKey.isPressed || kb.dKey.isPressed)
                && stride.sqrMagnitude>.0000001f && stride.magnitude<=dt*8;
            bool fast=moving && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
            float duration=fast?game.sprintAcceleration:game.sprintDeceleration;
            sprint=active?Mathf.MoveTowards(sprint,fast?1:0,dt/Mathf.Max(.01f,duration)):0;
            // Apply puzzle acceleration to the shared motor's single movement step.
            if(walker) walker.SetMovementSpeedOverride(walker.WalkSpeed * Mathf.Lerp(1, Mathf.Max(1,game.sprintMultiplier), sprint));
            float distance=Vector3.ProjectOnPlane(runner.transform.position-lastStep,Vector3.up).magnitude;
            lastStep=runner.transform.position;
            view.fieldOfView=normalFov+7*sprint;
            float speed=moving?distance/dt:0;
            if(moving)
            {
                float previous=stepPhase;
                stepPhase+=distance/Mathf.Lerp(1.65f,2.05f,sprint);
                if(Mathf.FloorToInt(previous)!=Mathf.FloorToInt(stepPhase))
                {
                    boots.pitch=(Mathf.FloorToInt(stepPhase)%2==0?.95f:1.04f)+sprint*.08f;
                    boots.PlayOneShot(footfall,.29f+sprint*.13f);
                }
            }
            if(!game.cameraBob || preview || game.Briefing || game.Result.Value!=PuzzleResult.None)
            {
                stepWeight=0;
                return gait=Vector3.zero;
            }
            stepWeight=Mathf.MoveTowards(stepWeight,Mathf.Clamp01(speed/4),dt*8);
            float phase=stepPhase*Mathf.PI;
            float contact=Mathf.Repeat(stepPhase,1);
            float roll=Mathf.Sin(phase-.37f);
            float rise=.032f*Mathf.Sin(contact*Mathf.PI)-.016f-.012f*Mathf.Exp(-contact*12);
            var target=new Vector3(.023f*roll,rise,.012f*Mathf.Sin(2*phase-.5f));
            gait=Vector3.Lerp(gait,target*stepWeight*(1+.42f*sprint),1-Mathf.Exp(-dt*26));
            return gait;
        }

        int roundSeed;
        bool inBriefing, walked;
        void LateUpdate()
        {
            if (!game.IsSpawned) return;
            if (!game.IsHost)
            {
                // The VR player sees the same ship and space backdrop without the PC's search clues.
                hull.Cruise(game.Running.Value,game.Result.Value==PuzzleResult.None);
                hull.LifeSupport(game.Running.Value && game.Mission==0);
                hull.Signal(-1,0);
                return;
            }
            if (!view)
            {
                var local = NetworkManager.Singleton.LocalClient?.PlayerObject;
                if (!local || !local.TryGetComponent<CoopPlayer>(out var pc) || !pc.IsOwner) return;
                view = pc.GetComponentInChildren<Camera>();
                if (!view) return;
                rest=view.transform.localPosition;
                normalFov=view.fieldOfView;
                BootSound();
                BuildVitals();
                runner=pc.GetComponent<CharacterController>();
                walker=pc;
                walker.SetMovementSpeedOverride(walker.WalkSpeed);
                // Very small vertical steps must still report contact on high-refresh PCs.
                previousMinMove=runner.minMoveDistance;
                runner.minMoveDistance=0;
                var motor = pc.GetComponent<CharacterController>();
                motor.enabled = false;
                pc.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                view.transform.localRotation = Quaternion.identity;
                motor.enabled = true;
                foreach (var camera in Camera.allCameras)
                    if (camera != view && camera.gameObject.scene == gameObject.scene && camera.CompareTag("MainCamera"))
                        camera.gameObject.SetActive(false);
                session = FindAnyObjectByType<SessionHud>();
                restoreSession = session && session.enabled;
                if (session) session.enabled = false;
            }
            if((game.Briefing && !inBriefing) || (game.Running.Value && roundSeed!=game.Seed.Value))
            {
                var controller=view.GetComponentInParent<CharacterController>();
                controller.enabled=false;
                controller.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                controller.enabled=true;
                sprint=stepPhase=stepWeight=0;
                gait=Vector3.zero;
                lastStep=controller.transform.position;
                view.transform.localRotation=Quaternion.identity;
                Located=false;
                if(game.Running.Value)
                {
                    walked=false;
                    roundSeed=game.Seed.Value;
                    hitIndex=0;
                    hitAge=1;
                    nextHit=Time.time+11+roundSeed%6;
                    seenRevision=game.Revision.Value;
                    seenMistakes=seenSolved=0;
                    feedbackUntil=0;
                    hull.RefreshCodes();
                    AlertSector=-1;
                }
            }
            inBriefing=game.Briefing;
            bool freeze=game.Briefing || game.PracticeComplete;
            if(freeze && !paused && view.gameObject.activeInHierarchy)
            {
                paused=view.GetComponentInParent<CoopPlayer>();
                if(paused) paused.enabled=false;
            }
            if(!freeze && paused){paused.enabled=true;paused=null;}
            bool preview=game.TryGetComponent<ValveConsole>(out var soloBoard) && soloBoard.Visible;
            Door.Tick(view.transform.position,!preview && !freeze && game.Result.Value==PuzzleResult.None);
            finale.Tick(game.Result.Value,view,game.EndingAge);
            Vitals();
            hull.Cruise(game.Running.Value,game.Result.Value==PuzzleResult.None);
            int next=game.Running.Value && !freeze?game.CurrentLeakSector.Value:-1;
            if(next!=AlertSector)
            {
                if(next>=0 && AlertSector<0 && !game.Practice.Value)
                {
                    shakeUntil=Time.unscaledTime+ShockDuration;
                    equipment.Strike(view.GetComponentInParent<CharacterController>());
                }
                hull.LifeSupport(next>=0 && game.Mission==0);
                AlertSector=next;
                Located=false;
                nextTone=0;
                gas.gameObject.SetActive(next>=0 && game.Mission==0);
                if(next>=0)
                {
                    gas.transform.localPosition=TransitHull.Leak(Site);
                    if(game.Mission==0)gas.Play();
                }
                else { alarm.Stop(); hull.Signal(-1,0); }
            }
            outline.enabled=false;
            SoundCue();
            float left=Flash;
            var jolt=MissionFinale.Turbulence(Time.unscaledTime,game.Seed.Value%997);
            view.transform.localPosition=rest+RunPC(preview)+HullImpact(preview)+left*left*.112f*jolt;
            if(next<0)
            {
                view.transform.localPosition+=finale.Impact;
                if(game.Result.Value==PuzzleResult.Lost && finale.Age<5)
                {
                    hull.Power(.18f);
                    if(!gas.gameObject.activeSelf){gas.gameObject.SetActive(true);gas.Play();}
                    gas.volume=.25f*Mathf.Clamp01((5-finale.Age)/1.8f);
                }
                else
                {
                    gas.gameObject.SetActive(false);
                    gas.volume=.19f;
                    hull.Power(1f);
                }
                return;
            }
            float age=ShockDuration*(1-Flash);
            hull.Power(age<.3f ? .22f : .72f);
            walked |= view.transform.position.z>.6f;
            bool focused=!preview && FocusPanel();
            Located |= focused;
            if(Located && !game.FinalSync && !game.Unlocked.Value && !game.PracticeComplete) game.UnlockAt(next);
            game.SetBreaker(focused && Keyboard.current?.eKey.isPressed==true);
            if(seenRevision!=game.Revision.Value)
            {
                bool changed=seenSolved!=game.Solved.Value;
                partnerAction=game.Mistakes.Value>seenMistakes?"VR · 입력 오류":
                    changed?"VR · 수리 완료":game.Mission==3?(game.BreakerHeld.Value?"차단기 유지 중":"차단기 해제"):"VR · 입력 수신";
                feedbackUntil=Time.unscaledTime+(changed?1.6f:.85f);
                seenRevision=game.Revision.Value;
                seenMistakes=game.Mistakes.Value;
                seenSolved=game.Solved.Value;
            }
            bool urgent=!game.Practice.Value && game.TimeLeft<=15;
            if(!game.Practice.Value && Time.time>=nextTone)
            {
                alarm.pitch=urgent?1.25f:1;
                alarm.PlayOneShot(beep);
                nextTone=Time.time+(urgent?1.5f:game.Unlocked.Value?6f:4.2f);
            }
            float pulse=.68f+.31f*Mathf.Sin(Time.time*(urgent?6:3.4f));
            hull.Signal(Site,pulse);
            for(int i=0;i<jets.Length;i++)
            {
                float t=Mathf.Repeat(Time.time*1.45f+i*.318f,1);
                var dir=new Vector3(-TransitHull.Side(Site)*(Site==4?2.5f:1.35f),.38f*Mathf.Cos(i*8)-.26f,.41f*Mathf.Sin(i*4));
                jets[i].SetPosition(0,dir*t);
                jets[i].SetPosition(1,dir*(t+.125f));
            }
        }

        void OnDestroy()
        {
            if(walker)walker.SetMovementSpeedOverride(null);
            if(runner)runner.minMoveDistance=previousMinMove;
            if(view){view.transform.localPosition=rest;view.fieldOfView=normalFov;}
            if (restoreSession && session) session.enabled=true;
            if(paused) paused.enabled=true;
            if(hull) Destroy(hull.gameObject);
            if(vapor) Destroy(vapor);
            if(beep) Destroy(beep);
            if(hiss) Destroy(hiss);
            if(thump)Destroy(thump);
            if(knock)Destroy(knock);
            if(breath)Destroy(breath);
            if(heart)Destroy(heart);
            if(breathing)Destroy(breathing);
            if(heartbeat)Destroy(heartbeat);
            if(boots)Destroy(boots);
            if(footfall)Destroy(footfall);
        }

        static Color Cyan=>PuzzleStyle.Cyan;
        static Color Red=>PuzzleStyle.Danger;
        static Color Dark=>PuzzleStyle.Panel;
        static void Fill(Rect rect,Color color)
        {
            var old=GUI.color;
            GUI.color=color;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=old;
        }

        void Label(Rect rect,string value,int size,Color color)
        {
            bool ascii=value.Length>0;
            for(int i=0;i<value.Length && ascii;i++)ascii=value[i]<128;
            text.font=ascii?PuzzleStyle.Display:storyFont;
            text.fontSize=size;
            text.normal.textColor=color;
            GUI.Label(rect,value,text);
        }

        public static Vector2 MapPoint(Vector3 p)
        {
            float y=Mathf.Clamp((26-p.z)*2.9f,-77,83);
            float limit=y <= -69 ? 20:5.5f;
            return new Vector2(Mathf.Clamp(p.x*4.3f,-limit,limit),y);
        }

        void Map(float w,float h)
        {
            float x=w-73,y=h*.5f;
            PuzzleStyle.Card(new(x-55,y-127,110,254),Dark);
            Label(new(x-52,y-124,104,18),"선실 07",13,Cyan);
            Fill(new(x-16,y-88,32,182),new Color(.11f,.21f,.29f));
            Fill(new(x-31,y-88,62,30),Site==4?new Color(.58f,.13f,.06f):new Color(.16f,.27f,.35f));
            Label(new(x-30,y-105,60,16),"조종실",14,Site==4?Red:Cyan);
            for(int k=0;k<4;k++)
            {
                int side=TransitHull.Side(k);
                float z=y+(26-TransitHull.Bay(k))*2.9f;
                bool hot=k==Site;
                Fill(new(x+side*20-4,z-9,8,18),hot?Red:Cyan);
                Label(new(x+side*38-14,z-11,28,22),hot?"!":game.SectorCode(k),hot?19:13,hot?Red:PuzzleStyle.Cream);
                if(hot) Fill(new(x-16,z-9,32,18),new Color(1,.24f,.06f,.32f));
            }
            var point=MapPoint(runner.transform.position);
            var here=new Vector2(x,y)+point;
            var forward=runner.transform.forward;
            var heading=new Vector2(forward.x,-forward.z).normalized;
            var glow=new Color(.30f,.89f,.88f,.17f);
            // Intersect the field of view with each horizontal row of the deck plan.
            for(int row=-23;row<=23;row++)
            {
                float py=point.y+row;
                if(py< -88 || py+1>94)continue;
                int limit=py+1<=-58?31:16;
                int first=24,last=-24;
                for(int col=-23;col<=23;col++)
                {
                    float px=point.x+col;
                    if(px< -limit || px+1>limit)continue;
                    float dx=col+.5f,dy=row+.5f;
                    float along=dx*heading.x+dy*heading.y;
                    if(dx*dx+dy*dy>529 || Mathf.Abs(dx*heading.y-dy*heading.x)>along*.7002f)continue;
                    first=Mathf.Min(first,col);
                    last=col;
                }
                if(last>=first)Fill(new(here.x+first,here.y+row,last-first+1,1),glow);
            }
            var matrix=GUI.matrix;
            GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(here.x,here.y,0),
                Quaternion.Euler(0,0,Mathf.Atan2(heading.x,-heading.y)*Mathf.Rad2Deg),Vector3.one);
            var ink=new Color(.012f,.04f,.09f,1);
            for(int layer=0;layer<2;layer++)
                for(int i=0;i<16;i++)
                {
                    float half=i<10?.45f+i*.42f:1.45f;
                    float edge=layer==0?1.1f:0;
                    Fill(new(-half-edge,-8+i-edge,2*(half+edge),1.12f+2*edge),layer==0?ink:Cyan);
                }
            GUI.matrix=matrix;
            Label(new(x-50,y+98,100,21),AlertSector<0?"대기 중":$"{Mathf.Abs(Offset):0.0} m",14,AlertSector<0?Cyan:Red);
        }

        void TypeBriefing(float mid,float h)
        {

            text.font=storyFont;
            float y=h*.5f;
            if(!game.Instructions)
            {
                float top=h-220;
                PuzzleStyle.Card(new(mid-433,top,866,164),PuzzleStyle.Cream,28);
                Label(new(mid-400,top+13,202,32),"달 기지  /  긴급 교신",20,Cyan);
                Label(new(mid-418,top+52,836,87),Transmission(game.BriefingTime),24,PuzzleStyle.Cream);
                for(int j=0;j<18;j++)Fill(new(mid-334+j,top+159+j,36-2*j,2),PuzzleStyle.Glass);
                text.font=storyFont;
                return;
            }
            Fill(new(0,0,mid*2,h),new Color(.02f,.035f,.08f,.81f));
            Label(new(mid-420,y-294,840,52),"두 사람이 함께 비상 착륙을 준비한다",33,PuzzleStyle.Cream);
            for(int role=0;role<2;role++)
            {
                bool pc=role==0;
                float x=mid+(pc?-240:240);
                bool ready=(pc?game.PcReady.Value:game.VrReady.Value)>=1;
                PuzzleStyle.Card(new(x-229,y-220,458,228),PuzzleStyle.Cream,26);
                Label(new(x-207,y-204,222,40),pc?"PC  ·  현장 탐색":"VR  ·  장치 조작",24,PuzzleStyle.Cream);
                PuzzleStyle.Card(new(x+48,y-204,151,40),ready?PuzzleStyle.Success:PuzzleStyle.Ink,15);
                Label(new(x+48,y-204,151,40),ready?"준비 완료":"준비 중",21,ready?Dark:PuzzleStyle.Cream);
                Label(new(x-215,y-148,430,68),pc?"이동 WASD · 시점 마우스\n문 열기 E · 달리기 Shift":PuzzleCopy.Quest,19,PuzzleStyle.Cream);
                Label(new(x-217,y-79,434,68),pc?PuzzleCopy.Report.Replace("순서, ","순서,\n"):"PC 팀원의 안내를 기다려 주세요.",17,PuzzleStyle.Cream);
            }
            Label(new(mid-480,y+21,960,40),PuzzleCopy.Rules,20,Cyan);
            for(int side=0;side<2;side++)
            {
                float amount=side==0?game.PcReady.Value:game.VrReady.Value;
                for(int i=0;i<90;i++)
                {
                    float a=i*Mathf.PI/90;
                    Fill(new(mid+(side==0?-1:1)*Mathf.Sin(a)*73-2,y+143-Mathf.Cos(a)*73-2,4,4),
                        i<amount*90?(side==0?Cyan:new Color(1,.7f,.24f)):new Color(.2f,.24f,.3f));
                }
            }
            Label(new(mid-77,y+120,154,46),PuzzleCopy.Skip,16,PuzzleStyle.Cream);
            Label(new(mid-320,y+230,640,36),game.SoloTest?"Enter를 길게 누르세요.":PuzzleCopy.Ready,19,PuzzleStyle.Cream);
            text.font=storyFont;
        }

        static void Star(float x,float y,bool lit)
        {
            // Scan convert a five-point star using two intersections per arm.
            Color c=lit?PuzzleStyle.Focus:new Color(.28f,.34f,.46f);
            for(int row=-21;row<=17;row++)
            {
                float width=row< -6?(row+22)*.41f:row<3?21-(row+6)*1.07f:11.4f+(row-3)*.19f;
                float gap=Mathf.Max(0,(row-10)*1.85f);
                Fill(new(x-width,y+row,width-gap,1.2f),c);
                Fill(new(x+gap,y+row,width-gap,1.2f),c);
            }
        }

        static void Warning(float w,float h,float amount)
        {
            float strength=amount*(.32f+.12f*Mathf.Sin(Time.unscaledTime*7));
            for(int i=0;i<16;i++)
            {
                var tint=Red;
                tint.a=strength*Mathf.Pow(1-i/16f,2);
                Fill(new(i*4,0,4,h),tint);
                Fill(new(w-4-i*4,0,4,h),tint);
                Fill(new(0,i*3,w,3),tint);
                Fill(new(0,h-3-i*3,w,3),tint);
            }
        }

        void OnGUI()
        {
            if(!Ready || !game.IsSpawned || !game.IsHost || Event.current.type!=EventType.Repaint) return;
            if(game.TryGetComponent<ValveConsole>(out var console) && console.Visible) return;
            bool ending=game.Result.Value!=PuzzleResult.None;
            float elapsed=ending?finale.Age:game.LaunchFadeStart>=0?Time.unscaledTime-game.LaunchFadeStart:-1f;
            if(!ending || elapsed>=PuzzleManager.FadeOut)DrawHud();
            if(elapsed<0 || elapsed>=1f)return;
            float opacity=elapsed<PuzzleManager.FadeOut
                ?Mathf.SmoothStep(0,1,elapsed/PuzzleManager.FadeOut)
                :Mathf.SmoothStep(1,0,(elapsed-.48f)/.52f);
            Fill(new(0,0,Screen.width,Screen.height),new Color(0,0,0,opacity));
        }

        void DrawHud()
        {
            text ??= new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,font=storyFont,fontStyle=FontStyle.Normal,padding=new RectOffset()};
            float scale=Mathf.Min(Screen.width/1100f,Screen.height/640f);
            if(scale<=0) return;
            float w=Screen.width/scale,h=Screen.height/scale,mid=w/2;
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            if(game.Briefing){TypeBriefing(mid,h);GUI.matrix=old;return;}
            if(game.Result.Value!=PuzzleResult.None)
            {
                bool won=game.Result.Value==PuzzleResult.Won;
                float t=finale.Age;
                float fade=Mathf.Clamp01(1-Mathf.Abs(t-MissionFinale.Cut)/.68f);
                if(won)fade=Mathf.Max(fade,Mathf.Clamp01(1-Mathf.Abs(t-MissionFinale.Approach)/.42f));
                if(!won && t<MissionFinale.Cut)
                    Warning(w,h,1);
                Fill(new(0,0,w,h),new Color(0,0,0,fade));
                string line=won?
                    t<MissionFinale.Cut?PuzzleCopy.Clear:t<MissionFinale.Approach?"항로가 고정되었습니다. 달 궤도로 진입합니다.":"추진을 멈추고 착륙합니다.":
                    t<MissionFinale.Cut?"선내 기압이 떨어집니다. 착륙을 중지합니다.":t<MissionFinale.Approach?"자세 제어에 실패했습니다.":"추진기가 정지했습니다. 구조 신호를 송신합니다.";
                text.font=storyFont;
                if(t>=MissionFinale.End)
                {
                    PuzzleStyle.Card(new(mid-341,h-236,682,215),Dark,26);
                    float settle=Mathf.Clamp01((t-MissionFinale.End)/.36f);
                    Label(new(mid-328,h-227+6*(1-settle),656,48),won?PuzzleCopy.Win:PuzzleCopy.Fail,won?28:23,won?PuzzleStyle.Success:Red);
                    for(int n=0;n<3;n++) Star(mid+(n-1)*57,h-154,n<game.Stars);
                    Label(new(mid-330,h-130,660,46),PuzzleCopy.Score(game),28,PuzzleStyle.Cream);
                    PuzzleStyle.Card(new(mid-164,h-84,328,52),PuzzleStyle.Focus,18);
                    Label(new(mid-164,h-84,328,52),PuzzleCopy.Retry,30,Dark);
                    GUI.matrix=old;
                    return;
                }
                PuzzleStyle.Card(new(mid-435,h-133,870,88),Dark);
                Label(new(mid-428,h-127,856,44),line,23,t<14.8f?PuzzleStyle.Cream:won?Cyan:Red);
                Label(new(mid-415,h-82,830,25),t>=MissionFinale.End?"R을 누르면 새 임무를 시작한다.":won?"비상 착륙 절차":"착륙 중단 절차",16,won?Cyan:Red);
                text.font=storyFont;
                GUI.matrix=old;
                return;
            }
            if(game.PracticeComplete)
            {
                PuzzleStyle.Card(new(mid-352,h*.5f-46,704,92),Dark);
                Label(new(mid-342,h*.5f-42,684,44),PuzzleCopy.PracticeDone,26,Cyan);
                Label(new(mid-342,h*.5f+4,684,34),game.SoloTest?$"Enter를 길게 누르세요   {game.PcReady.Value:P0}":$"다시 길게 누르세요   PC Enter {game.PcReady.Value:P0}   VR 핀치 {game.VrReady.Value:P0}",19,PuzzleStyle.Cream);
                GUI.matrix=old;
                return;
            }
            if(!game.Practice.Value && Door.Prompt!=null) {
                PuzzleStyle.Card(new(mid-123,h*.62f,246,40),Dark);
                Label(new(mid-123,h*.62f,246,40),Door.Prompt,17,Cyan);
            }
            if(Flash>0)
                GUI.matrix*=Matrix4x4.Translate(new Vector3(Flash*4*MissionFinale.Turbulence(Time.unscaledTime,21).x,Flash*3*MissionFinale.Turbulence(Time.unscaledTime,21).y,0));
            Map(w,h);
            if(game.Practice.Value)
            {
                PuzzleStyle.Card(new(mid-307,h-186,614,170),Dark);
                Label(new(mid-300,h-176,600,33),PuzzleCopy.Practice,21,PuzzleStyle.Focus);
                string instruction=Located && AlertSector>=0?(game.SoloTest?$"Tab을 눌러 {game.SectorCode(AlertSector)} 밸브를 찾으세요":$"{game.SectorCode(AlertSector)} 코드를 VR 팀원에게 알려 주세요"):
                    !walked?"WASD로 앞으로 이동하세요":Mathf.Abs(Offset)>2.65f?"빨간 표시까지 이동하세요":LookHint;
                Label(new(mid-300,h-132,600,45),instruction,23,PuzzleStyle.Cream);
                Label(new(mid-300,h-72,600,40),game.SoloTest?$"Enter 길게 · 연습 건너뛰기 {game.PcReady.Value:P0}":$"{PuzzleCopy.Skip}   Enter {game.PcReady.Value:P0}   핀치 {game.VrReady.Value:P0}",17,Cyan);
                GUI.matrix=old;
                return;
            }
            bool running=AlertSector>=0;
            int seconds=Mathf.CeilToInt(game.TimeLeft);
            bool lost=game.Result.Value==PuzzleResult.Lost;
            Color accent=running?PuzzleStyle.Focus:Cyan;
            if(running && !game.Practice.Value)Warning(w,h,Mathf.Max(Flash,seconds<=15?.92f:.28f));
            PuzzleStyle.Card(new(mid-278,22,556,72),Dark);

            int mode=game.Mission;
            Label(new(mid-266,27,118,23),mode==0?"OXYGEN":mode==1?"POWER":mode==3?"WIRING":"ROUTE",18,Cyan);
            Label(new(mid-266,48,118,38),running?$"0{game.Solved.Value+1}":"--",25,accent);
            string status=game.FinalSync?"비상 복구":running?(Located?(mode==0?game.SectorCode(game.ValveSector):mode==1?game.SequenceText:mode==3?game.WiringHint:"항로 설정"):
                (Offset*view.transform.forward.z<0?"뒤로 도세요":Site==4?"조종실":PuzzleCopy.Find)):
                lost?"산소 부족":game.Result.Value==PuzzleResult.Won?"복구 완료":PuzzleCopy.Standby;
            Label(new(mid-146,28,292,58),status,Located?36:27,accent);
            Label(new(mid+149,27,122,23),"TIME LEFT",18,Cyan);
            bool urgentTimer=running && !game.Practice.Value && seconds<=15;
            int timerSize=urgentTimer?30+Mathf.RoundToInt(2*Mathf.Sin(Time.unscaledTime*7)):30;
            Label(new(mid+144,48,132,38),running && !game.Practice.Value?$"{seconds/60:00}:{seconds%60:00}":"--:--",timerSize,urgentTimer?Red:PuzzleStyle.Cream);
            PuzzleStyle.Card(new(mid-325,h-89,650,68),Dark);
            Label(new(mid-306,h-85,306,28),$"REPAIRED   {game.Solved.Value} / {game.Target}",17,Cyan);
            Label(new(mid,h-85,306,28),$"ERRORS   {game.Mistakes.Value} / {game.MistakeLimit}",17,game.Mistakes.Value>0?Red:PuzzleStyle.Cream);
            if(game.FinalSync)
            {
                PuzzleStyle.Card(new(mid-315,112,630,118),Dark);
                Label(new(mid-300,120,600,42),game.SoloTest?"Enter를 길게 눌러 복구하세요":"키를 뗀 뒤 Enter와 VR 핀치를 동시에 길게 누르세요",22,PuzzleStyle.Cream);
                Fill(new(mid-260,171,520,13),PuzzleStyle.Ink);
                Fill(new(mid-260,171,520*game.PcReady.Value,13),Cyan);
                Label(new(mid-290,188,580,32),$"비상 복구   {game.PcReady.Value:P0}",19,Cyan);
                Label(new(mid-320,h-55,640,28),game.SoloTest?"혼자 연습 중 · VR 입력 자동 처리":game.VrReady.Value>0?"VR 입력 중":"VR 입력 대기 중",18,Cyan);
                GUI.matrix=old;
                return;
            }
            if(running && !game.SoloTest)
            {
                string state=Time.unscaledTime<feedbackUntil?partnerAction:Located?"VR · 입력 대기":"VR · PC 안내 대기";
                if(Located && mode==3 && !(Time.unscaledTime<feedbackUntil && partnerAction=="VR · 입력 오류"))state=!game.BreakerHeld.Value?"차단기 조작 대기":game.Plug.Value<0?"차단기 유지 · VR 연결 대기":$"VR · {game.Plug.Value+1}번 선택";
                PuzzleStyle.Card(new(16,22,240,46),Dark);
                Label(new(20,26,232,38),state,17,Cyan);
            }
            string hint=running && !Located && Mathf.Abs(Offset)<=2.65f?LookHint:!running?"R  시작    ·    두 사람이 준비되면 시작합니다.":PuzzleCopy.Move;
            if(running && Located)
            {
                if(mode==2)
                {
                    PuzzleStyle.Card(new(mid-207,110,414,342),Dark);
                    for(int i=0;i<9;i++)
                    {
                        var tile=new Rect(mid-126+(i%3)*84,124+i/3*84,84,84);
                        GUI.DrawTextureWithTexCoords(tile,RouteSymbols.Atlas,RouteSymbols.UV(RouteSymbols.Kind(game,i,true)));
                    }
                    Label(new(mid-201,378,402,29),PuzzleCopy.Route,21,PuzzleStyle.Cream);
                    Label(new(mid-201,408,402,31),game.SoloTest?"1 왼쪽    2 위    3 아래    4 오른쪽":PuzzleCopy.Direction,19,Cyan);
                }
                hint=game.Solved.Value switch
                {
                    0=>PuzzleCopy.Code,
                    1=>$"{PuzzleCopy.Order}  {game.Progress.Value}/4",
                    2=>game.SoloTest?$"차단기 자동 유지 · 단자를 두 개씩 연결하세요  {game.Progress.Value}/2":
                        game.BreakerHeld.Value?$"E를 유지하고 VR에 단자 두 쌍을 알려 주세요  {game.Progress.Value}/2":"배선함을 바라보고 E를 누른 채 유지하세요",
                    3=>$"오른쪽부터 거꾸로 읽어 주세요  {game.Progress.Value}/5",
                    _=>game.ReturnLeg?"위험 칸이 바뀌었어요. 출발점까지 안내하세요.":PuzzleCopy.Guide
                };

            }
            if(game.SoloTest && Located && running && Keyboard.current?.hKey.isPressed==true)
                hint=$"다음 입력 {game.PracticeHint}";
            Label(new(mid-320,h-55,640,28),hint,20,PuzzleStyle.Cream);
            GUI.matrix=old;
        }
    }
}
