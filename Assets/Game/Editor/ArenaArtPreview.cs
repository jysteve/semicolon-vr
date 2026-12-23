using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Reflection;

namespace Semicolon.Games.BattleArena.EditorTools
{
    // Batch-only contact sheets. All staging happens in memory and is discarded on exit.
    public static class ArenaArtPreview
    {
        public static void Render()
        {
            if(!Application.isBatchMode) return;
            EditorSceneManager.OpenScene("Assets/Game/Scenes/BattleArena.unity");
            var arena=GameObject.Find("ArenaBlockout");
            var stage=arena.AddComponent<ArenaStage>();
            stage.Build();
            var pc=GameObject.Find("PCPlayer");
            var vr=GameObject.Find("VRPlayer");
            foreach(var r in vr.GetComponentsInChildren<MeshRenderer>()) r.enabled=false;
            ArenaCharacterFactory.BuildPc(pc.transform);
            ArenaCharacterFactory.BuildVr(vr.transform);
            Camera cam=Camera.main;
            cam.nearClipPlane=.065f;
            cam.allowMSAA=true;
            var target=new RenderTexture(1600,900,24) { antiAliasing=4 };
            cam.targetTexture=target;
            void Save(string id,Vector3 from,Vector3 at,float fov)
            {
                cam.transform.SetPositionAndRotation(from,Quaternion.LookRotation(at-from));
                cam.fieldOfView=fov;
                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active=target;
                var frame=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                frame.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                frame.Apply();
                File.WriteAllBytes("Documentation/Apex"+id+".png",frame.EncodeToPNG());
                RenderTexture.active=null;
                Object.DestroyImmediate(frame);
                Debug.Log("APEX rendered "+id);
            }
            Save("Court",new(-16,8,-10),new(1,1.4f,1),64);
            pc.transform.SetPositionAndRotation(new(-10.85f,1,.5f),Quaternion.Euler(0,155,0));
            vr.transform.SetPositionAndRotation(new(-9.15f,0,.5f),Quaternion.Euler(0,205,0));
            Save("Rivals",new(-10,1.27f,-3.3f),new(-10,1,.5f),35);
            pc.transform.position=new(-14,1,0);
            vr.transform.SetPositionAndRotation(new(4,0,1.7f),Quaternion.Euler(0,-90,0));
            var hud=arena.GetComponent<BattleArenaHud>();
            void Call(string method,params object[] values)=>typeof(BattleArenaHud).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(hud,values);
            Call("Awake");
            var canvas=GameObject.Find("Battle Arena HUD").GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=cam;
            canvas.planeDistance=.6f;
            var scaler=canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.enabled=false;
            canvas.scaleFactor=1;
            var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var label=(UnityEngine.UI.Text)typeof(BattleArenaHud).GetField("abilityText",flags).GetValue(hud);
            label.text="DASH   READY";
            Call("Present");
            Save("View",new(-11,1.78f,-2.4f),new(4,1.6f,1.7f),60);
            Call("EndRound",false);
            foreach(string id in new[]{"pcFill","pcLagFill"})
                ((UnityEngine.UI.Image)typeof(BattleArenaHud).GetField(id,flags).GetValue(hud)).rectTransform.anchorMax=Vector2.up;
            Call("Present");
            Save("Result",new(-11,1.78f,-2.4f),new(4,1.6f,1.7f),60);
            typeof(BattleArenaHud).GetField("endedAt",flags).SetValue(hud,Time.time-2);
            typeof(BattleArenaHud).GetField("itemChoiceDeadline",flags).SetValue(hud,Time.time+29.35f);
            Call("Present");
            Save("Gear",new(-11,1.78f,-2.4f),new(4,1.6f,1.7f),60);
            cam.targetTexture=null;
            target.Release();
        }
    }
}
