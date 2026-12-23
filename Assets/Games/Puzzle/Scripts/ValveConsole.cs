using System.Collections.Generic;
using Semicolon.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using CommonUsages = UnityEngine.XR.CommonUsages;

namespace Semicolon.Games.Puzzle
{
    public sealed class ValveConsole : MonoBehaviour
    {
        const float Depth = 1.45f;
        const int PanelQueue = 4000, LabelQueue = 4030;
        const float EstimatedStandingHeight = 1.65f;
        public static Vector3 Anchor(int i, int count) => new((i-(count-1)*.5f)*.365f,-.18f,Depth);
        public bool Visible => board && board.gameObject.activeSelf;
        PuzzleManager game;
        Transform board;
        Camera eye, pcEye;
        CoopPlayer pc;
        QuestConnectionPanel lobby;
        Transform questRig;
        Vector3 previousRigPosition;
        Quaternion previousRigRotation;
        CameraClearFlags previousClearFlags;
        Color previousBackground;
        float previousNearClip;
        bool sharedCamera;
        int observedTracking = -1;
        XRInputSubsystem floorSubsystem;
        TrackingOriginModeFlags previousOriginMode;
        bool changedOriginMode, floorAligned, floorRequested;
        Vector3 boardHome;
        readonly List<XRNodeState> nodes = new();
        readonly List<Material> materials = new();
        readonly List<TextMesh> labels = new();
        readonly List<Mesh> meshes = new();
        readonly bool[] held = {true,true};
        readonly LineRenderer[] rays = new LineRenderer[2];
        PuzzleValve[] valves;
        TextMesh[] codes;
        TextMesh status;
        PuzzleResult seenResult;
        MissionFinale cinema;
        string ResultStatus()
        {
            float t=game.EndingAge;
            if(t>=MissionFinale.End)return PuzzleCopy.Score(game);
            if(seenResult==PuzzleResult.Won)return t<5?"기압 정상":t<MissionFinale.Approach?"달 궤도 진입 중":"착륙 중";
            return t<5?"기압 위험":t<MissionFinale.Approach?"자세 제어 상실":"구조 신호 송신";
        }
        readonly Transform[] caps=new Transform[4];
        readonly TextMesh[] legends=new TextMesh[4];
        Mesh grid;
        GameObject chart;
        readonly Vector2[] coords=new Vector2[36];
        readonly Transform[] arrows=new Transform[4];
        int lastCell=-1, feedbackIndex=-1, errors, solved, previousProgress, previousCell;
        float feedbackTime=-1;
        bool failed;
        LineRenderer success, cable;
        void BuildChart()
        {
            chart=new GameObject("Guidance");
            chart.transform.SetParent(board,false);
            chart.SetActive(false);
            var points=new Vector3[36];
            var indices=new int[54];
            for(int i=0;i<9;i++)
            {
                var center=new Vector3((i%3-1)*.163f,.237f-i/3*.15f,-.012f);
                for(int j=0;j<4;j++)
                    points[4*i+j]=center+new Vector3(j<2?-.0815f:.0815f,j==0||j==3?-.075f:.075f,0);
                int k=0;
                foreach(int corner in new[]{0,1,2,0,2,3})indices[6*i+k++]=4*i+corner;
            }
            grid=new Mesh{vertices=points,triangles=indices};
            grid.RecalculateNormals();
            meshes.Add(grid);
            chart.AddComponent<MeshFilter>().sharedMesh=grid;
            var map=Paint(Color.white);
            map.mainTexture=RouteSymbols.Atlas;
            chart.AddComponent<MeshRenderer>().sharedMaterial=map;
            success=new GameObject("Accepted").AddComponent<LineRenderer>();
            success.transform.SetParent(board,false);
            success.useWorldSpace=false;
            success.loop=true;
            cable=new GameObject("Patch cable").AddComponent<LineRenderer>();
            cable.transform.SetParent(board,false);
            cable.useWorldSpace=false;
            cable.positionCount=13;
            cable.startWidth=cable.endWidth=.012f;
            cable.sharedMaterial=cyan;
            cable.enabled=false;
            success.sharedMaterial=Paint(PuzzleStyle.Success);
            success.positionCount=40;
            success.startWidth=success.endWidth=.014f;
            for(int i=0;i<40;i++)
                success.SetPosition(i,Quaternion.Euler(0,0,i*9)*Vector3.up*.166f);
            success.enabled=false;
        }

        void UpdateChart()
        {
            bool preview=mode==2 && game.SoloTest && !game.Briefing;
            chart.SetActive(preview);
            if(!preview || lastCell==game.Cell.Value)return;
            lastCell=game.Cell.Value;
            for(int i=0;i<9;i++)
            {
                var r=RouteSymbols.UV(RouteSymbols.Kind(game,i,game.SoloTest));
                coords[4*i]=r.min;
                coords[4*i+1]=new(r.xMin,r.yMax);
                coords[4*i+2]=r.max;
                coords[4*i+3]=new(r.xMax,r.yMin);
            }
            grid.uv=coords;
        }

        static readonly Vector3[] Directions = { Vector3.left, Vector3.up, Vector3.down, Vector3.right };

        void DirectionsOnly()
        {
            // Show the input itself, never whether the host accepted or rejected the move.
            status.text=footer.text=relay.text="";
            success.enabled=false;
            feedbackIndex=-1;
            errors=game.Mistakes.Value;
            solved=game.Solved.Value;
            previousProgress=game.Progress.Value;
            previousCell=game.Cell.Value;
            for(int i=0;i<4;i++)
            {
                codes[i].text=legends[i].text="";
                Vector3 home=Directions[i]*.34f;
                if(i==selected && Time.unscaledTime-lastPress<.12f) home.z=.013f;
                valves[i].transform.localPosition=home;
            }
            if(Time.unscaledTime-lastPress>.12f) selected=-1;
        }

        void Feedback()
        {
            if(selected>=0 && (game.Mistakes.Value>errors || game.Solved.Value>solved ||
                game.Progress.Value>previousProgress || game.Cell.Value!=previousCell))
            {
                failed=game.Mistakes.Value>errors;
                valves[selected].transform.localRotation=Quaternion.identity;
                feedbackIndex=selected;
                feedbackTime=Time.unscaledTime;
                selected=-1;
            }
            errors=game.Mistakes.Value;
            solved=game.Solved.Value;
            previousProgress=game.Progress.Value;
            previousCell=game.Cell.Value;
            float elapsed=Time.unscaledTime-feedbackTime;
            success.enabled=!game.Briefing && !failed && feedbackIndex>=0 && elapsed<.32f;
            for(int i=0;i<4;i++)
            {
                Vector3 home=Anchor(i,4)-Vector3.forward*Depth;
                if(mode==2)home.y=-.329f;
                if(i==feedbackIndex)
                {
                    success.transform.localPosition=home+Vector3.back*.103f;
                    if(failed && elapsed<.19f)home.x+=.012f*Mathf.Sin(elapsed*82)*(1-elapsed/.19f);
                }
                if(i==selected && Time.unscaledTime-lastPress<.12f)home.z+=.013f;
                valves[i].transform.localPosition=home;
                legends[i].transform.localPosition=home+Vector3.back*.09f;
            }
        }
        TextMesh footer, relay;
        int mode=-1, seed, selected = -1;
        float lastPress = -1;
        PuzzleHands hands;
        int previewStep;
        bool aligned, aimed;
        float lastPointerTime;
        Quaternion originRotation;
        Vector3 origin;
        Material dark, rim, light, cyan;
        CursorLockMode previousLock;
        bool previousCursor;

        Material Paint(Color c)
        {
            var mat = new Material(Resources.Load<Material>("QuestPanelBase"));
            mat.SetColor("_BaseColor",c);
            mat.SetFloat("_AlphaMask",0f);
            mat.renderQueue=PanelQueue;
            materials.Add(mat);
            return mat;
        }

        Transform Part(Transform parent, Vector3 position, Vector3 size, Material mat, bool round=false)
        {
            var go = GameObject.CreatePrimitive(round ? PrimitiveType.Cylinder : PrimitiveType.Cube);
            go.transform.SetParent(parent,false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            if (round) go.transform.localRotation = Quaternion.Euler(90,0,0);
            go.GetComponent<Collider>().enabled = false;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        TextMesh Label(Vector3 p, float height, Color color)
        {
            var t = new GameObject("Readout").AddComponent<TextMesh>();
            t.transform.SetParent(board,false);
            t.transform.localPosition = p;
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
            t.font=PuzzleStyle.Face;
            var material = Paint(color);
            material.SetFloat("_AlphaMask",1f);
            material.renderQueue=LabelQueue;
            material.mainTexture=t.font.material.mainTexture;
            t.GetComponent<MeshRenderer>().sharedMaterial=material;
            labels.Add(t);
            t.fontSize = 80;
            t.characterSize = height * .18f;
            t.color = color;
            return t;
        }

        void SetLabelFont(TextMesh label, Font font)
        {
            label.font=font;
            label.GetComponent<MeshRenderer>().sharedMaterial.mainTexture=font.material.mainTexture;
        }

        void RefreshFontAtlas(Font font)
        {
            foreach(var label in labels)
                if(label && label.font==font)
                    label.GetComponent<MeshRenderer>().sharedMaterial.mainTexture=font.material.mainTexture;
        }

        void Icon(Transform wheel,int index)
        {
            int n = index switch {0=>3, 1=>32, 2=>4, _=>10};
            var v = new Vector3[n+1];
            var triangles = new int[3*n];
            for (int j=0;j<n;j++)
            {
                float angle = j*2*Mathf.PI/n + (index==2 ? Mathf.PI/4 : 0);
                float radius = index==3 && j%2==1 ? .031f : .067f;
                v[j+1] = new Vector3(Mathf.Sin(angle),Mathf.Cos(angle),0)*radius;
                triangles[j*3+1]=j+1;
                triangles[j*3+2]=(j+1)%n+1;
            }
            var mesh = new Mesh {vertices=v,triangles=triangles};
            mesh.RecalculateNormals();
            meshes.Add(mesh);
            var symbol = new GameObject("Shape");
            symbol.transform.SetParent(wheel,false);
            symbol.transform.localPosition = Vector3.back*.065f;
            symbol.AddComponent<MeshFilter>().sharedMesh=mesh;
            symbol.AddComponent<MeshRenderer>().sharedMaterial=light;
        }

        void Awake()
        {
            game = GetComponent<PuzzleManager>();
            Font.textureRebuilt += RefreshFontAtlas;
            board = new GameObject("Oxygen manifold").transform;
            board.SetParent(transform,false);
            board.localPosition = Vector3.forward*Depth;
            dark = Paint(PuzzleStyle.Panel);
            rim = Paint(PuzzleStyle.Ink);
            light = Paint(Color.white);
            cyan = Paint(PuzzleStyle.Cyan);
            var glass=new Material(Resources.Load<Shader>("PuzzleGlass"));
            // The backing must draw before every transparent text mesh, even at an angle.
            glass.renderQueue=PanelQueue-10;
            glass.SetColor("_BaseColor",PuzzleStyle.Glass);
            glass.SetColor("_Edge",PuzzleStyle.Edge);
            materials.Add(glass);
            Part(board,new(0,0,.04f),new(1.65f,1.24f,.035f),glass);
            Part(board,new(0,.33f,0),new(1.46f,.005f,.01f),cyan);
            status = Label(new(0,.447f,-.01f),.046f,new Color(.55f,1,.95f));
            footer=Label(new(0,-.555f,-.01f),.038f,Color.white);
            relay=Label(new(0,.14f,-.01f),.066f,Color.cyan);
            BuildChart();
            foreach(int side in new[]{-1,1})
            {
                Part(board,new(side*.855f,-.32f,.15f),new(.085f,1.94f,.2f),rim);
                Part(board,new(side*.855f,0,.03f),new(.032f,.69f,.025f),cyan);
                Part(board,new(side*.855f,-.59f,.14f),new(.21f,.12f,.35f),dark);
            }
            valves = new PuzzleValve[game.SectorCount];
            codes = new TextMesh[valves.Length];
            for (int i=0;i<valves.Length;i++)
            {
                var pos = Anchor(i,valves.Length)-Vector3.forward*Depth;
                codes[i]=Label(new(pos.x,.155f,-.01f),.092f,Color.white);
                SetLabelFont(codes[i],PuzzleStyle.Display);
                codes[i].text="--";
                var wheel = new GameObject("Valve "+(i+1)).transform;
                wheel.SetParent(board,false);
                wheel.localPosition=pos;
                valves[i]=wheel.gameObject.AddComponent<PuzzleValve>();
                valves[i].Bind(game,i);
                var hit=wheel.gameObject.AddComponent<BoxCollider>();
                hit.size=new(.31f,.31f,.14f);
                var paint=Paint(PuzzleStyle.Valves[i]);
                Part(wheel,Vector3.zero,new(.302f,.022f,.302f),paint,true);
                Part(wheel,Vector3.back*.028f,new(.245f,.012f,.245f),dark,true);
                for (int j=0;j<3;j++)
                    Part(wheel,Vector3.back*.043f,new(.26f,.018f,.01f),paint).localRotation=Quaternion.Euler(0,0,j*60);
                Part(wheel,Vector3.back*.053f,new(.16f,.008f,.16f),rim,true);
                Icon(wheel,i);
                var cap=caps[i]=new GameObject("Key").transform;
                cap.SetParent(wheel,false);
                Part(cap,new(0,0,-.023f),new(.322f,.022f,.322f),rim,true);
                Part(cap,new(0,0,-.048f),new(.277f,.01f,.277f),dark,true);
                var arrow=arrows[i]=new GameObject("Direction").transform;
                arrow.SetParent(cap,false);
                arrow.localPosition=Vector3.back*.068f;
                arrow.localRotation=Quaternion.Euler(0,0,i==0?90:i==1?0:i==2?180:-90);
                Part(arrow,new(0,-.015f,0),new(.035f,.15f,.007f),light);
                foreach(int s in new[]{-1,1})
                    Part(arrow,new(s*.035f,.042f,0),new(.035f,.127f,.007f),light).localRotation=Quaternion.Euler(0,0,s*45);
                legends[i]=Label(new(pos.x,pos.y,-.09f),.074f,Color.white);
            }
            board.gameObject.SetActive(false);
        }

        Transform intro;
        TextMesh message,skip;
        Font introFont;
        readonly LineRenderer[] arcs=new LineRenderer[2];
        void InstructionScreen()
        {
            if(!intro)
            {
                intro=new GameObject("Instructions").transform;
                intro.SetParent(board,false);
                Part(intro,new(0,.02f,.06f),new(1.66f,1.12f,.025f),rim);
                Part(intro,new(0,.02f,.04f),new(1.62f,1.08f,.025f),dark);
                message=Label(new(0,.09f,0),.023f,Color.white);
                message.transform.SetParent(intro,false);
                introFont=PuzzleStyle.Face;
                if(introFont)
                {
                    SetLabelFont(message,introFont);
                }
                skip=Label(new(0,-.43f,0),.017f,Color.white);
                skip.transform.SetParent(intro,false);
                SetLabelFont(skip,message.font);
                for(int i=0;i<2;i++)
                {
                    var l=new GameObject("Ready arc").AddComponent<LineRenderer>();
                    l.transform.SetParent(intro,false);
                    l.useWorldSpace=false;
                    l.sharedMaterial=i==0?cyan:light;
                    l.startWidth=l.endWidth=.013f;
                    arcs[i]=l;
                }
            }
            foreach(Transform child in board) child.gameObject.SetActive(child==intro?game.Briefing:!game.Briefing);
            if(!game.Briefing)
            {
                if(!game.SoloTest) board.SetPositionAndRotation(boardHome,Quaternion.identity);
                mode=-2;
                return;
            }
            if(!game.SoloTest && eye)
            {
                board.gameObject.SetActive(true);
                board.SetPositionAndRotation(eye.transform.position+eye.transform.forward*Depth,eye.transform.rotation);
            }
            skip.text=game.VrReady.Value>=1?"VR 준비 완료":game.Instructions?PuzzleCopy.Skip:"";
            if (!game.Instructions)
            {
                message.characterSize=.027f*.18f;
                message.text="달 기지 / 긴급 교신\n"+StationDeck.Transmission(game.BriefingTime);
            }
            else
            {
                message.characterSize=.021f*.18f;
                string pcStatus=game.PcReady.Value>=1?"준비 완료":"준비 중";
                string vrStatus=game.VrReady.Value>=1?"준비 완료":"준비 중";
                message.text="두 사람이 함께 비상 착륙을 준비한다\n\n"+
                    $"PC · 현장 탐색  [{pcStatus}]\n이동 WASD · 시점 마우스 · 문 열기 E · 달리기 Shift\n코드, 순서, 배선, 항로를 VR 팀원에게 알려 주세요.\n\n"+
                    $"VR · 장치 조작  [{vrStatus}]\n"+PuzzleCopy.Quest+"\nPC 팀원의 안내를 기다려 주세요.\n\n"+
                    PuzzleCopy.Rules+"\n"+PuzzleCopy.Ready;
            }
            for(int i=0;i<2;i++)
            {
                int count=game.Instructions?(int)((i==0?game.PcReady.Value:game.VrReady.Value)*60):0;
                arcs[i].positionCount=count>0?count+1:0;
                for(int j=0;j<=count && count>0;j++)
                {
                    float a=j*Mathf.PI/60;
                    arcs[i].SetPosition(j,new((i==0?-1:1)*.119f*Mathf.Sin(a),-.43f+.099f*Mathf.Cos(a),0));
                }
            }
        }

        void Start()
        {
            foreach (var cam in FindObjectsByType<Camera>(FindObjectsInactive.Include))
                if (cam.gameObject.scene == gameObject.scene && cam.CompareTag("MainCamera")) eye=cam;
            if (!game.SoloTest)
            {
                lobby = QuestConnectionPanel.Instance;
                if (lobby && lobby.ViewCamera)
                {
                    if (eye && eye != lobby.ViewCamera) eye.gameObject.SetActive(false);
                    eye = lobby.ViewCamera;
                    sharedCamera = true;
                    questRig = eye.transform.parent;
                    previousRigPosition = questRig.position;
                    previousRigRotation = questRig.rotation;
                    previousClearFlags = eye.clearFlags;
                    previousBackground = eye.backgroundColor;
                    previousNearClip = eye.nearClipPlane;
                }
            }
            if (!eye) { Debug.LogError("[Puzzle] No station camera"); enabled=false; return; }
            eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=new Color(.01f,.023f,.05f);
            if (game.SoloTest) return;
            cinema=gameObject.AddComponent<MissionFinale>();
            if (!sharedCamera) hands=gameObject.AddComponent<PuzzleHands>();
            eye.nearClipPlane=.045f;
            for (int i=0;i<2;i++)
            {
                var ray = new GameObject("Aim").AddComponent<LineRenderer>();
                ray.transform.SetParent(board,false);
                ray.sharedMaterial=cyan;
                ray.positionCount=2;
                ray.startWidth=.006f;
                ray.endWidth=.003f;
                rays[i]=ray;
            }
        }

        void Preview(bool open)
        {
            if (open)
            {
                pc = Unity.Netcode.NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<CoopPlayer>();
                pcEye=pc.GetComponentInChildren<Camera>();
                if (!pcEye) return;
                previewStep=game.Solved.Value;
                previousLock=Cursor.lockState;
                previousCursor=Cursor.visible;
                pc.enabled=false;
                pcEye.gameObject.SetActive(false);
                eye.transform.SetPositionAndRotation(new Vector3(0,1,-10),Quaternion.identity);
                board.position=eye.transform.position+Vector3.forward*Depth;
                Cursor.lockState=CursorLockMode.None;
                Cursor.visible=true;
            }
            if (eye) eye.gameObject.SetActive(open);
            board.gameObject.SetActive(open);
            if (!open)
            {
                if (pcEye) pcEye.gameObject.SetActive(true);
                if (pc) pc.enabled=true;
                Cursor.lockState=previousLock;
                Cursor.visible=previousCursor;
            }
        }

        void LateUpdate()
        {
            if (!game.IsSpawned) return;
            if (game.SoloTest)
            {
                if (game.Briefing || game.PracticeComplete || game.Result.Value!=PuzzleResult.None ||
                    (Visible && previewStep!=game.Solved.Value) || (game.Running.Value && !game.Unlocked.Value))
                {
                    if(Visible) Preview(false);
                    return;
                }
                if (Keyboard.current?.tabKey.wasPressedThisFrame==true) Preview(!Visible);
                if (!Visible) return;
                var mouse=Mouse.current;
                aimed=false;
                if (mouse!=null)
                    Aim(eye.ScreenPointToRay(mouse.position.ReadValue()),mouse.leftButton.wasPressedThisFrame,null);
            }
            else
            {
                bool tracked=false;
                if (sharedCamera)
                {
                    tracked = lobby.IsHeadTracked;
                    bool floor = EnsureFloorTracking();
                    if (tracked && (!aligned || observedTracking != lobby.TrackingRevision || floorAligned != floor))
                    {
                        observedTracking = lobby.TrackingRevision;
                        Align(eye.transform.localPosition, eye.transform.localRotation, floor);
                        questRig.SetPositionAndRotation(originRotation * -origin, originRotation);
                    }
                    if (!tracked) aligned = false;
                }
                else
                {
                    InputTracking.GetNodeStates(nodes);
                    foreach (var node in nodes)
                    {
                        if (node.nodeType!=XRNode.Head || !node.TryGetPosition(out var p) || !node.TryGetRotation(out var q)) continue;
                        if (!aligned) Align(p, q, false);
                        eye.transform.SetPositionAndRotation(originRotation*(p-origin),originRotation*q);
                        tracked=true;
                        break;
                    }
                }
                cinema.Tick(game.Result.Value,eye,game.EndingAge,true);
                if (cinema.ScreenVisible)
                {
                    foreach(var ray in rays) ray.enabled=false;
                    cinema.Caption(game, lobby && lobby.IsGameMenuOpen);
                    return;
                }
                if(hands)hands.Draw(tracked,origin,originRotation);
                if(game.Briefing || (intro && intro.gameObject.activeSelf)) InstructionScreen();
                bool pinching=false;
                aimed=false;
                bool menuOpen = lobby && lobby.IsGameMenuOpen;
                for (int i=0;i<2;i++)
                {
                    if (menuOpen || !tracked || !Pointer(i,out var ray,out bool pressed))
                    {
                        rays[i].enabled=false;
                        held[i]=true;
                        continue;
                    }
                    lastPointerTime=Time.unscaledTime;
                    pinching|=pressed;
                    if(!game.Briefing) Aim(ray,pressed && !held[i],rays[i]);
                    held[i]=pressed;
                }
                game.SetQuestHold(pinching);
                if(game.Instructions && Time.unscaledTime-lastPointerTime>.8f)
                    skip.text="손을 시야 안에 두고 손가락을 펴세요";
                if(game.Briefing) return;
            }
            // Valve identity is shared information; the host still decides when an input is allowed.
            int task=game.Running.Value?(game.Unlocked.Value || game.Mission==0 ? game.Mission : -1):0;
            if(mode!=task || seed!=game.Seed.Value)
            {
                mode=task;
                if(seed!=game.Seed.Value){selected=-1;feedbackIndex=-1;}
                seed=game.Seed.Value;
                var map=game.Running.Value?game.BuildPermutation():null;
                for(int i=0;i<4;i++)
                {
                    var wheel=valves[i].transform;
                    wheel.gameObject.SetActive(mode>=0);
                    legends[i].gameObject.SetActive(mode>=0);
                    wheel.localRotation=Quaternion.identity;
                    foreach(Transform child in wheel)
                        child.gameObject.SetActive((child==caps[i])==(mode!=0));
                    legends[i].text=mode==1?game.KeyLabel(i):mode==3?(i+1).ToString():"";
                    arrows[i].gameObject.SetActive(mode==2);
                    codes[i].text="";
                }
                lastCell=-1;
                if(mode==0 && game.Running.Value)
                    for(int j=0;j<map.Length;j++) codes[map[j]].text=game.SectorCode(j);
            }
            cable.enabled=mode==3 && game.WiredMask.Value!=0;
            if(mode==3)
            {
                int first=-1;
                for(int i=0;i<4;i++)
                {
                    bool wired=(game.WiredMask.Value & (1<<i))!=0;
                    codes[i].text=wired?"OK":game.Plug.Value==i?"[+]":"";
                    if(!wired)continue;
                    if(first<0){first=i;continue;}
                    for(int j=0;j<=12;j++)
                    {
                        float u=j/12f;
                        var p=Vector3.Lerp(valves[first].transform.localPosition,valves[i].transform.localPosition,u);
                        cable.SetPosition(j,p+new Vector3(0,-.1f-.08f*Mathf.Sin(u*Mathf.PI),-.11f));
                    }
                }
            }
            relay.text=mode==1?$"전력 복구    {game.Progress.Value} / {game.Required}":"";
            UpdateChart();
            if(mode==2 && !game.SoloTest && !game.FinalSync)
            {
                DirectionsOnly();
                return;
            }
            Feedback();
            footer.text=(!game.Unlocked.Value?PuzzleCopy.Wait:mode==0?"코드에 맞는 밸브를 누르세요.":mode==1?"문자를 순서대로 누르세요.":"도착점까지 이동하세요.")+
                (game.SoloTest?"":"   ·   조준 후 핀치");
            if(game.Running.Value && game.Unlocked.Value && game.Solved.Value>=2)
                footer.text=mode==3?$"배선 {game.Progress.Value}/2  ·  "+(game.Plug.Value<0?"연결할 단자를 하나 선택하세요":"짝을 누르세요 · 같은 번호로 취소"):
                    mode==1?"팀원이 부르는 순서대로 누르세요":game.ReturnLeg?"복귀  2/2 · 원을 깃발로 이동하세요":"접근  1/2 · 원을 깃발로 이동하세요";
            if(mode==3 && !game.CanWire)footer.text="PC가 E로 차단기를 잡을 때까지 기다리세요";
            if(seenResult!=game.Result.Value){seenResult=game.Result.Value;}
            status.text=game.Briefing ? "준비 중" : game.Running.Value
                ? $"남은 시간  {Mathf.CeilToInt(game.TimeLeft):00}초    ·    복구  {game.Solved.Value}/{game.Target}    ·    실수  {game.Mistakes.Value}/{game.MistakeLimit}"
                : seenResult==PuzzleResult.None?PuzzleCopy.Standby:ResultStatus();
            if(game.Practice.Value)
            {
                status.characterSize=.033f*.18f;
                status.text=game.PracticeComplete?PuzzleCopy.PracticeDone:
                    !game.Unlocked.Value?PuzzleCopy.Wait:!aimed?PuzzleCopy.Aim:game.SoloTest?"클릭하세요":PuzzleCopy.Pinch;
                footer.characterSize=.028f*.18f;
                footer.text=game.SoloTest?"":(game.PracticeComplete?"다시 엄지와 검지를 맞대고 유지하세요":"핀치 · "+PuzzleCopy.Skip)+
                    $"  ·   PC {game.PcReady.Value:P0}  VR {game.VrReady.Value:P0}";
            }
            else
            {
                status.characterSize=.042f*.18f;
                footer.characterSize=.035f*.18f;
            }
            if(game.FinalSync)
            {
                status.text=$"비상 복구  {game.PcReady.Value:P0}   ·   {Mathf.CeilToInt(game.TimeLeft)}초";
                footer.text=game.VrReady.Value>0?"손가락을 맞댄 채 유지하세요":"손가락을 벌렸다가 PC와 동시에 핀치를 유지하세요";
            }
            if(!game.SoloTest && game.Running.Value && game.Unlocked.Value && Time.unscaledTime-lastPointerTime>.8f)
                footer.text="손을 시야 안에 두고 손가락을 펴세요";
            if (!game.Running.Value) { footer.text=seenResult!=PuzzleResult.None && game.EndingAge>=MissionFinale.End?PuzzleCopy.Retry:""; foreach (var code in codes) code.text="--"; }
            if(selected>=0 && Time.unscaledTime-lastPress>.85f)selected=-1;
            if (selected>=0 && mode==0)
            {
                float t=Mathf.Clamp01((Time.unscaledTime-lastPress)/.22f);
                valves[selected].transform.localRotation=Quaternion.Euler(0,0,32*Mathf.Sin(t*Mathf.PI));
                if (t>=1) { valves[selected].transform.localRotation=Quaternion.identity; }
            }
        }

        bool EnsureFloorTracking()
        {
            var subsystem = lobby != null ? lobby.TrackingInputSubsystem : null;
            if (subsystem == null || !subsystem.running) return false;
            if (floorSubsystem != subsystem)
            {
                floorSubsystem=subsystem;
                previousOriginMode=subsystem.GetTrackingOriginMode();
                changedOriginMode=false;
                floorRequested=false;
            }
            if ((subsystem.GetTrackingOriginMode() & TrackingOriginModeFlags.Floor) != 0)
            {
                floorRequested=false;
                return true;
            }
            if (!floorRequested && (subsystem.GetSupportedTrackingOriginModes() & TrackingOriginModeFlags.Floor) != 0)
            {
                floorRequested=true;
                if (subsystem.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor)) changedOriginMode=true;
            }
            return false;
        }

        void Align(Vector3 position, Quaternion rotation, bool floorTracking)
        {
            originRotation = Quaternion.Euler(0, -rotation.eulerAngles.y, 0);
            origin = position;
            // A floor-based OpenXR pose has y=0 on the real floor. Keep that plane at the ship deck.
            origin.y = floorTracking ? -TransitHull.DeckSurfaceY : position.y-(TransitHull.DeckSurfaceY+EstimatedStandingHeight);
            floorAligned=floorTracking;
            boardHome=originRotation*(position-origin)+Vector3.forward*Depth;
            board.SetPositionAndRotation(boardHome,Quaternion.identity);
            aligned = true;
            board.gameObject.SetActive(true);
        }

        bool Pointer(int side,out Ray ray,out bool pressed)
        {
            Vector3 p;
            Quaternion q;
            if (QuestHandInput.TryGetAim(side == 0, out Pose aim, out pressed))
            {
                p=aim.position;
                q=aim.rotation;
            }
            else
            {
                var device=InputDevices.GetDeviceAtXRNode(side==0 ? XRNode.LeftHand : XRNode.RightHand);
                pressed=false;
                ray=default;
                if (!device.isValid || (device.characteristics & InputDeviceCharacteristics.HandTracking)!=0 ||
                    !device.TryGetFeatureValue(CommonUsages.devicePosition,out p) ||
                    !device.TryGetFeatureValue(CommonUsages.deviceRotation,out q) ||
                    !device.TryGetFeatureValue(CommonUsages.triggerButton,out pressed)) return false;
            }
            ray=new Ray(originRotation*(p-origin),originRotation*q*Vector3.forward);
            return true;
        }

        void Aim(Ray ray,bool activate,LineRenderer line)
        {
            PuzzleValve target=null;
            float distance=2f;
            foreach (var valve in valves)
                if (valve.gameObject.activeInHierarchy && valve.GetComponent<BoxCollider>().Raycast(ray,out var hit,distance))
                {
                    target=valve;
                    distance=hit.distance;
                }
            if (line)
            {
                line.enabled=true;
                line.SetPosition(0,ray.origin);
                line.SetPosition(1,ray.GetPoint(distance));
                line.sharedMaterial=target ? light : cyan;
            }
            if(target)aimed=true;
            if (game.Mission==3 && !game.CanWire)return;
            if (!game.Unlocked.Value || !target || !activate || !game.Running.Value || Time.unscaledTime-lastPress<.28f) return;
            selected=System.Array.IndexOf(valves,target);
            lastPress=Time.unscaledTime;
            target.Press();
        }

        void OnDestroy()
        {
            Font.textureRebuilt -= RefreshFontAtlas;
            if (changedOriginMode && floorSubsystem != null && floorSubsystem.running && previousOriginMode != TrackingOriginModeFlags.Unknown)
                floorSubsystem.TrySetTrackingOriginMode(previousOriginMode);
            if (pc && Visible) Preview(false);
            if(hands)Destroy(hands);
            if (sharedCamera)
            {
                if (questRig) questRig.SetPositionAndRotation(previousRigPosition, previousRigRotation);
                if (eye)
                {
                    eye.clearFlags = previousClearFlags;
                    eye.backgroundColor = previousBackground;
                    eye.nearClipPlane = previousNearClip;
                }
                QuestHandInput.Refresh();
            }
            if (board) Destroy(board.gameObject);
            foreach (var m in materials) Destroy(m);
            foreach (var m in meshes) Destroy(m);
        }
    }
}
