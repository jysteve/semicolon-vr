using System;
using System.Linq;
using Semicolon.Core;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Semicolon.Games.Puzzle
{
    [InitializeOnLoad]
    public static class PuzzleSolo
    {
        const string SessionKey = "Semicolon.Puzzle.Solo";
        const string Station = "Assets/Games/Puzzle/Scenes/PuzzleStation.unity";
        const string Bootstrap = "Assets/Core/Networking/Bootstrap.unity";
        static AsyncOperation loading;
        static double deadline;
        static bool batch => Application.isBatchMode;

        static PuzzleSolo() => EditorApplication.playModeStateChanged += Changed;

        [MenuItem("Semicolon/Puzzle/Start Solo Host Test")]
        public static void StartTest()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Stop Play and wait for compilation first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save your edited scenes first.");
            SessionState.SetString(SessionKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Bootstrap);
            EditorApplication.EnterPlaymode();
        }

        static void Changed(PlayModeStateChange mode)
        {
            string previous = SessionState.GetString(SessionKey, "-");
            if (previous == "-") return;
            if (mode == PlayModeStateChange.EnteredPlayMode)
            {
                deadline = EditorApplication.timeSinceStartup + 40;
                loading = null;
                EditorApplication.update += Tick;
            }
            if (mode == PlayModeStateChange.ExitingPlayMode || mode == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.update -= Tick;
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null :
                    AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                SessionState.EraseString(SessionKey);
            }
        }

        static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Solo host startup");
                var session = Object.FindAnyObjectByType<SessionController>();
                if (!session || !session.didStart) return;
                var net = session.GetComponent<NetworkManager>();
                if (loading == null)
                {
                    if (net.IsListening) throw new InvalidOperationException("Session already active");
                    session.GetComponent<SessionHud>().enabled = false;
                    foreach (var camera in session.GetComponentsInChildren<Camera>()) camera.gameObject.SetActive(false);
                    loading = EditorSceneManager.LoadSceneAsyncInPlayMode(Station, new LoadSceneParameters(LoadSceneMode.Single));
                    return;
                }
                if (!loading.isDone) return;
                var manager = Object.FindObjectsByType<PuzzleManager>().Single();
                if (!manager.ValidSetup()) throw new InvalidOperationException("Invalid PuzzleStation");
                if (!net.IsListening)
                {
                    manager.ConfigureSolo();
                    if (!net.NetworkConfig.PlayerPrefab) throw new InvalidOperationException("Missing PC prefab");
                    foreach (var cam in Camera.allCameras)
                        if (cam.gameObject.scene == manager.gameObject.scene && cam.CompareTag("MainCamera"))
                            cam.gameObject.SetActive(false);
                    net.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 0, "127.0.0.1");
                    if (!net.StartHost()) throw new InvalidOperationException("Solo host failed.");
                    return;
                }
                if (!manager.IsSpawned || !net.IsConnectedClient) return;
                EditorApplication.update -= Tick;
                Debug.Log("[Puzzle] Solo ready. R = start, 1-4 = valves.");
                if (batch)
                {
                    manager.StartCoroutine(RunChecks(manager));
                }
            }
            catch (Exception e)
            {
                EditorApplication.update -= Tick;
                Debug.LogException(e);
                if (batch) EditorApplication.Exit(1);
                else EditorApplication.ExitPlaymode();
            }
        }

        static System.Collections.IEnumerator RunChecks(PuzzleManager manager)
        {
            var checks = Check(manager);
            while (true)
            {
                try
                {
                    if (!checks.MoveNext()) break;
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    EditorApplication.Exit(1);
                    yield break;
                }
                yield return checks.Current;
            }
            EditorApplication.Exit(0);
        }

        static System.Collections.IEnumerator Capture(Camera eye,string file)
        {
            var rt=RenderTexture.GetTemporary(1920,1080,24);
            eye.targetTexture=rt;
            yield return null;
            var old=RenderTexture.active;
            RenderTexture.active=rt;
            var pic=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            pic.ReadPixels(new Rect(0,0,1920,1080),0,0);
            pic.Apply();
            System.IO.File.WriteAllBytes("../"+file+".png",pic.EncodeToPNG());
            RenderTexture.active=old;
            eye.targetTexture=null;
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(pic);
        }

        static System.Collections.IEnumerator Check(PuzzleManager m)
        {
            void Expect(bool ok, string step)
            {
                if (!ok) throw new InvalidOperationException(step);
                Debug.Log("[Puzzle] PASS " + step);
            }
            Expect(PuzzleStyle.Face && PuzzleStyle.Face.HasCharacter('한') && PuzzleStyle.Face.HasCharacter('복'),"bundled Korean face");
            int Answer() => m.BuildPermutation()[m.CurrentLeakSector.Value];
            InputSystem.settings = Object.Instantiate(InputSystem.settings);
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            yield return null;
            InputSystem.EnableDevice(keyboard);
            var mouse = InputSystem.AddDevice<Mouse>();
            InputSystem.EnableDevice(mouse);
            yield return null;
            var deck = m.GetComponent<StationDeck>();
            var pc = NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<CoopPlayer>();
            Expect(deck && deck.Ready && pc.IsOwner && pc.Role == CoopPlayer.PlayerRole.PC, "station and local PC");
            var plates=m.GetComponentsInChildren<TextMesh>().Where(t=>t.name=="Section code").ToArray();
            Expect(plates.Length==8 && Enumerable.Range(0,4).All(i=>plates.Count(t=>t.text==m.SectorCode(i))==2),"two labels per section");
            Expect(m.GetComponent<DeckEquipment>().OnShelf,"wrenches on shelves");
            Expect(Camera.allCamerasCount == 1 && pc.GetComponentInChildren<Camera>().enabled, "single camera");
            Expect(Physics.Raycast(Vector3.zero, Vector3.down, out var floor, 2f) && floor.collider.name == "Deck", "solid floor");
            foreach (var dir in new[]{Vector3.forward, Vector3.back, Vector3.left, Vector3.right})
                Expect(Physics.Raycast(Vector3.zero, dir, out var wall, 62f) && (wall.collider.name == "Hull" || (dir==Vector3.forward && wall.collider.GetComponentInParent<BridgeDoor>())), "hull boundary");
            var walkingCamera=pc.GetComponentInChildren<Camera>();
            float originalFov=walkingCamera.fieldOfView;
            var start = pc.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            for (int frame = 0; frame < 5; frame++) yield return null;
            Expect(pc.transform.position.z > start.z && pc.transform.position.y > -0.3f, "walk forward");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.LeftShift));
            yield return new WaitForSeconds(.55f);
            float z0=pc.transform.position.z, t0=Time.time;
            yield return new WaitForSeconds(.48f);
            float speed=(pc.transform.position.z-z0)/(Time.time-t0);
            Debug.Log($"[Puzzle] sprint speed {speed:F2} m/s, FOV delta {walkingCamera.fieldOfView-originalFov:F2}");
            Expect(speed>5.5f && speed<7.3f,"sprint speed");
            Expect(Mathf.Abs(walkingCamera.fieldOfView-originalFov-7)<.3f,"sprint FOV");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
            yield return new WaitForSeconds(.42f);
            z0=pc.transform.position.z;
            t0=Time.time;
            yield return new WaitForSeconds(.42f);
            Expect(Mathf.Abs((pc.transform.position.z-z0)/(Time.time-t0)-4)<.5f,"return to walk");
            Expect(Mathf.Abs(walkingCamera.fieldOfView-originalFov)<.3f,"restore walk FOV");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            pc.GetComponent<CharacterController>().Move(Vector3.back*pc.transform.position.z);
            if(System.Environment.GetEnvironmentVariable("PUZZLE_CAPTURE")=="1")
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                var walker=pc.GetComponent<CharacterController>();
                var cam=Camera.allCameras.Single();
                walker.Move(Vector3.forward*(.1f-pc.transform.position.z));
                yield return Capture(cam,"white-hull");
                walker.Move(Vector3.forward*(3.75f-pc.transform.position.z));
                pc.transform.rotation=Quaternion.Euler(0,90,0);
                yield return Capture(cam,"suit");
                walker.Move(Vector3.forward*(15-pc.transform.position.z));
                pc.transform.rotation=Quaternion.Euler(0,-90,0);
                yield return Capture(cam,"port-a");
                pc.transform.rotation=Quaternion.Euler(0,38,0);
                yield return Capture(cam,"window");
                pc.transform.rotation=Quaternion.Euler(0,-90,0);
                walker.Move(Vector3.forward*2);
                yield return Capture(cam,"port-b");
                pc.transform.rotation=Quaternion.identity;
                walker.Move(Vector3.forward*29);
                yield return Capture(cam,"door");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return new WaitForSeconds(.88f);
                Expect(deck.Door.IsOpen,"E opens bridge");
                walker.Move(Vector3.forward*2);
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return new WaitForSeconds(.3f);
                Expect(deck.Door.IsOpen,"doorway interlock");
                walker.Move(Vector3.forward);
                Expect(Mathf.Abs(pc.transform.position.z-49)<.2f,"bridge entrance");
                yield return Capture(cam,"bridge");
                walker.Move(Vector3.forward*4);
                yield return Capture(cam,"orbit");
                pc.transform.rotation=Quaternion.Euler(0,-14,0);
                yield return Capture(cam,"earth");
                pc.transform.rotation=Quaternion.identity;
                walker.Move(Vector3.forward*2.6f);
                walker.Move(Vector3.left*4);
                Expect(pc.transform.position.x< -3.9f,"forward aisle port");
                pc.transform.rotation=Quaternion.Euler(0,106,0);
                yield return Capture(cam,"aisle");
                walker.Move(Vector3.right*8);
                Expect(pc.transform.position.x>3.9f,"forward aisle starboard");
                pc.transform.rotation=Quaternion.Euler(0,-40,0);
                yield return Capture(cam,"lunar-view");
                walker.Move(Vector3.left*4);
                pc.transform.rotation=Quaternion.identity;
                yield return Capture(cam,"panorama");
                walker.Move(Vector3.back*3.1f);
                var close=new GameObject("Instrument detail").AddComponent<Camera>();
                close.CopyFrom(cam);
                close.transform.position=new Vector3(2.84f,.95f,51.91f);
                close.transform.rotation=Quaternion.Euler(14,0,0);
                close.fieldOfView=65;
                yield return Capture(close,"avionics");
                Object.Destroy(close.gameObject);
                pc.transform.rotation=Quaternion.identity;
                walker.Move(Vector3.left*pc.transform.position.x);
                walker.Move(Vector3.forward*(53-pc.transform.position.z));
                yield return new WaitForSeconds(4);
                Expect(deck.Door.IsClosed,"automatic door close");
                walker.Move(Vector3.back*3);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return new WaitForSeconds(.85f);
                walker.Move(Vector3.back*50);
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Expect(m.Briefing && !m.Running.Value,"briefing before countdown");
            yield return new WaitForSeconds(PuzzleManager.IntroDuration+.25f);

            yield return null;
            Expect(m.Instructions && !m.Running.Value && m.VrReady.Value==1,"solo instructions");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));
            yield return new WaitForSeconds(.34f);
            Expect(m.PcReady.Value>0 && !m.Running.Value,"partial hold");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            yield return null;
            Expect(m.PcReady.Value==0,"hold release");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));
            float readyDeadline=Time.time+4;
            while(!m.Running.Value && Time.time<readyDeadline)yield return null;
            Expect(m.Practice.Value,"valve practice");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            yield return null;
            m.UnlockAt(m.CurrentLeakSector.Value);
            m.RoundEndTime.Value=-1;
            for(int i=0;i<4;i++)m.SubmitValveRpc((Answer()+1)%4);
            Expect(m.Running.Value && m.Practice.Value,"unlimited mistakes");
            m.SubmitValveRpc(Answer());
            Expect(m.PracticeComplete,"practice success");
            yield return new WaitForSeconds(3.2f);
            Expect(m.PracticeComplete && !m.Unlocked.Value,"wait for confirmation");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));
            readyDeadline=Time.time+4;
            while(m.Practice.Value && Time.time<readyDeadline)yield return null;
            Expect(!m.Practice.Value && m.Running.Value && m.Mistakes.Value==0,"real round");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            Debug.Log($"[Puzzle] keyboard={keyboard.enabled}, current={Keyboard.current==keyboard}, running={m.Running.Value}, spawned={m.IsSpawned}");
            Expect(m.Running.Value && m.BuildPermutation().OrderBy(x => x).SequenceEqual(new[]{0,1,2,3}), "start and shuffle");
            Expect(deck.AlertSector == m.CurrentLeakSector.Value && deck.AlertSector >= 0, "leak indicator");
            if (System.Environment.GetEnvironmentVariable("PUZZLE_CAPTURE")=="1")
                yield return Capture(Camera.allCameras.Single(),"corridor");
            m.SubmitValveRpc(Answer());
            Expect(!m.Unlocked.Value && m.Solved.Value==0,"locked panel");
            bool inside=true;
            for(int z=-2;z<=57;z++) for(int x=-5;x<=5;x++)
            {
                var dot=StationDeck.MapPoint(new Vector3(x,0,z));
                inside &= Mathf.Abs(dot.y)<=86 && Mathf.Abs(dot.x)<=(dot.y< -67?24:9);
            }
            Expect(inside,"map margins");
            var equipment=m.GetComponent<DeckEquipment>();
            Expect(Physics.Raycast(Vector3.zero,Vector3.right,out var width,4) && Mathf.Abs(width.distance-2.025f)<.01f,"widened hull");
            yield return new WaitForSeconds(.15f);
            Expect(equipment.Swinging,"locker response");
            yield return new WaitForSeconds(1.4f);
            Expect(equipment.Dropped,"loose tools reached deck");
            var motor = pc.GetComponent<CharacterController>();
            bool sawLeak=false;
            for(int z=1;z<=46;z++)
            {
                motor.Move(Vector3.forward*(z-pc.transform.position.z));
                yield return null;
                Expect(Mathf.Abs(pc.transform.position.z-z)<.15f,"walk metre "+z);
                if (z==TransitHull.Bay(deck.AlertSector)-2)
                {
                    pc.transform.forward=(TransitHull.PanelPoint(deck.Site)-pc.transform.position).normalized;
                    yield return null;
                    sawLeak=deck.Located;
                    pc.transform.rotation=Quaternion.identity;
                    if(System.Environment.GetEnvironmentVariable("PUZZLE_CAPTURE")=="1")
                        yield return Capture(Camera.allCameras.Single(),"breach");
                }
            }
            Expect(sawLeak && deck.Located,"identify and retain sector");
            if(deck.Door.IsOpen)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return new WaitForSeconds(.88f);
            }
            Expect(deck.Door.IsClosed,"closed bridge");
            motor.Move(Vector3.forward*3);
            Expect(pc.transform.position.z<48,"collider stops PC");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
            yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return new WaitForSeconds(.86f);
            Expect(deck.Door.IsOpen,"reopen door");
            motor.Move(Vector3.back*pc.transform.position.z);
            yield return null;
            Expect(Mathf.Abs(pc.transform.position.z)<.2f,"return along corridor");
            m.SubmitValveRpc(-1);
            m.SubmitValveRpc(4);
            Expect(m.Mistakes.Value == 0 && m.Solved.Value == 0, "invalid index");
            for (int i = 0; i < m.Target; i++)
            {
                if(i==4)
                {
                    Expect(deck.Site==4 && !deck.Located,"bridge route");
                    motor.Move(Vector3.forward*(46-pc.transform.position.z));
                    yield return null;
                    if(!deck.Door.IsOpen)
                    {
                        yield return new WaitForSeconds(.9f);
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
                        yield return null;
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                        yield return new WaitForSeconds(.9f);
                    }
                }
                if(i>0)
                {
                    motor.Move(Vector3.forward*(TransitHull.Bay(deck.Site)-pc.transform.position.z));
                    yield return null;
                    yield return null;
                    var aim=TransitHull.PanelPoint(deck.Site)-pc.transform.position;
                    pc.transform.forward=new Vector3(aim.x,0,aim.z);
                    yield return null;
                    yield return null;
                    pc.transform.rotation=Quaternion.identity;
                    Expect(deck.Located && m.Unlocked.Value,"unlock step "+i);
                    if(i==1)
                    {
                        m.SubmitValveRpc(m.PracticeHint-1);
                        Expect(m.Progress.Value==1,"relay first");
                        m.SubmitValveRpc(m.PracticeHint%4);
                        Expect(m.Progress.Value==0 && m.Mistakes.Value==1,"relay reset");
                    }
                    else if(i==4)
                    {
                        if(!m.Blocked(7))m.SubmitValveRpc(1);
                        m.SubmitValveRpc(3);
                        Expect(m.Cell.Value==6 && m.Mistakes.Value==2,"hazard reset");
                    }
                    if((i==1 || i==4) && System.Environment.GetEnvironmentVariable("PUZZLE_CAPTURE")=="1")
                    {

                        yield return null;
                        for(int j=0;j<2;j++)
                        {
                            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Tab));
                            yield return null;
                            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                            yield return null;
                            if(j==0)yield return Capture(Camera.allCameras.Single(),i==1?"relay":"route");
                        }
                    }
                }
                for(int press=0;press<9 && !m.FinalSync && m.Solved.Value==i;press++)
                {
                    int key=m.PracticeHint-1;
                    Expect(key>=0 && key<4,"valid solo clue");
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState((Key)((int)Key.Digit1+key)));
                    yield return null;
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                }
                if(i==4)
                {
                    Expect(m.FinalSync && !m.Unlocked.Value,"paired recovery");
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));
                    yield return new WaitForSecondsRealtime(.35f);
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                    yield return null;
                    Expect(m.FinalSync && m.PcReady.Value==0,"release cancels recovery");
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));
                    yield return new WaitForSecondsRealtime(PuzzleManager.HoldSeconds+.4f);
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                }
                Expect(m.Solved.Value==i+1,"completed step "+i);
            }
            yield return null;
            Expect(m.Stars==1 && m.RemainingSeconds.Value>0,"result grade and time");
            Expect(deck.AlertSector == -1, "alert cleared");
            Expect(!m.Running.Value && m.Result.Value == PuzzleResult.Won, "win via host RPC");
            if(System.Environment.GetEnvironmentVariable("PUZZLE_CAPTURE")=="1")
            {
                yield return new WaitForSeconds(6.3f);
                yield return Capture(Camera.allCameras.Single(),"warp");
                yield return new WaitForSeconds(10);
                yield return Capture(Camera.allCameras.Single(),"descent");
                yield return new WaitForSeconds(2.7f);
                Expect(Camera.allCameras.Single().name=="Mission camera","lunar camera");
                yield return Capture(Camera.allCameras.Single(),"moon");
            }
            m.StartRound();
            yield return null;
            yield return null;
            Expect(pc.enabled && Camera.allCameras.Single()==pc.GetComponentInChildren<Camera>(),"PC restored");
            Expect(m.Solved.Value == 0 && m.Result.Value == PuzzleResult.None, "restart");
            Expect(Mathf.Abs(pc.transform.position.z)<.1f && pc.transform.forward.z>.99f,"restart returns to entry");
            m.UnlockAt(m.CurrentLeakSector.Value);
            for (int i = 0; i < 3; i++) m.SubmitValveRpc((Answer()+1)%4);
            Expect(m.Stars==0,"failed grade");
            Expect(m.Result.Value == PuzzleResult.Lost && m.Mistakes.Value == 3, "mistakes");
            if(System.Environment.GetEnvironmentVariable("PUZZLE_CAPTURE")=="1")
            {
                float peak=0;
                for(float until=Time.time+2.25f;Time.time<until;)
                {
                    peak=Mathf.Max(peak,m.GetComponent<MissionFinale>().Impact.magnitude);
                    yield return null;
                }
                Expect(Camera.allCameras.Single()==pc.GetComponentInChildren<Camera>() && peak>.02f,"pressure loss in cabin");
                yield return Capture(Camera.allCameras.Single(),"failure");
                yield return new WaitForSeconds(6);
                Expect(Camera.allCameras.Single().name=="Mission camera","abort camera");
                yield return Capture(Camera.allCameras.Single(),"abort");
                yield return new WaitForSeconds(11.1f);
                Expect(m.GetComponent<MissionFinale>().Age>=MissionFinale.End && m.Result.Value==PuzzleResult.Lost,"rescue waiting");
                yield return Capture(Camera.allCameras.Single(),"rescue");
            }
            m.StartRound();
            m.RoundEndTime.Value = -1;
            m.SubmitValveRpc(Answer());
            Expect(m.Result.Value == PuzzleResult.Lost && m.Solved.Value == 0, "expired input");
            m.StartRound();
            m.RoundEndTime.Value = -1;
            yield return null;
            Expect(!m.Running.Value && m.Result.Value == PuzzleResult.Lost, "timeout");
            m.StartRound();
            m.UnlockAt(m.CurrentLeakSector.Value);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            var console = m.GetComponent<ValveConsole>();
            Expect(console.Visible && Camera.allCamerasCount == 1 && !pc.enabled, "console preview");
            var eye = Camera.allCameras.Single();
            var wheels = console.GetComponentsInChildren<PuzzleValve>();
            Expect(wheels.Length == 4, "four valve targets");
            var codes = console.GetComponentsInChildren<TextMesh>();
            for (int i=0;i<4;i++)
            {
                var wheel = wheels.Single(v=>v.Matches(m,m.BuildPermutation()[i]));
                var code = codes.Single(t=>t.name=="Readout" && t.text==m.SectorCode(i));
                Expect(Mathf.Abs(wheel.transform.position.x-code.transform.position.x)<.001f, "mapping "+i);
            }
            if (System.Environment.GetEnvironmentVariable("PUZZLE_CAPTURE")=="1")
                yield return Capture(eye,"console");
            var point = eye.WorldToScreenPoint(wheels.Single(v=>v.Matches(m,Answer())).transform.position);
            var click = new MouseState {position = point};
            InputSystem.QueueStateEvent(mouse, click.WithButton(MouseButton.Left));
            yield return null;
            yield return null;
            Expect(m.Solved.Value==1 && m.Mistakes.Value==0, "mouse valve and held input");
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
            yield return null;
            Expect(!console.Visible && pc.enabled && Camera.allCamerasCount==1, "return to PC");
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
        }
    }
}
