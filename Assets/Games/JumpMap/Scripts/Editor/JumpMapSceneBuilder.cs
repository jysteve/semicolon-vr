#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Netcode;

namespace Semicolon.Games.JumpMap.Editor
{
    public static class JumpMapSceneBuilder
    {
        private const string Root = "Assets/Games/JumpMap/";

        [MenuItem("Semicolon/Open Jump Map Test")]
        public static void OpenTest()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene("Assets/Core/Networking/Bootstrap.unity");
        }

        [MenuItem("Semicolon/Open Jump Map Preview")]
        public static void OpenPreview()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(Root + "Scenes/JumpMap.unity");
        }

        [MenuItem("Semicolon/Build Jump Map")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var map = new GameObject("JumpMapState");
            map.AddComponent<NetworkObject>();
            var mapScript = map.AddComponent<JumpMapBridge>();

            var islandMaterial = Material("Island", new Color(.18f, .42f, .55f));
            var bridgeMaterial = Material("Bridge", new Color(1f, .64f, .14f));
            var stationMaterial = Material("VRStation", new Color(.24f, .65f, .42f));
            Cube("Start", new Vector3(0f, 0f, 1.5f), new Vector3(5f, 1f, 3f), islandMaterial);
            Cube("Finish Island", new Vector3(0f, 0f, 9.5f), new Vector3(5f, 1f, 3f), islandMaterial);
            var bridge = Cube("VR Movable Bridge", new Vector3(8f, .25f, 5.5f), new Vector3(2.5f, .5f, 5.2f), bridgeMaterial);
            var handle = bridge.GetComponent<Collider>();
            Cube("VR Station", new Vector3(9.5f, -.25f, 5.5f), new Vector3(2f, .5f, 2f), stationMaterial);
            var finish = Cube("Finish Trigger", new Vector3(0f, 1f, 10.3f), new Vector3(3f, 2f, .3f), islandMaterial);
            finish.GetComponent<Renderer>().enabled = false;
            finish.GetComponent<BoxCollider>().isTrigger = true;
            var finishScript = finish.AddComponent<JumpMapFinish>();

            var mapData = new SerializedObject(mapScript);
            mapData.FindProperty("bridge").objectReferenceValue = bridge.transform;
            mapData.FindProperty("grabHandle").objectReferenceValue = handle;
            mapData.ApplyModifiedPropertiesWithoutUndo();
            var finishData = new SerializedObject(finishScript);
            finishData.FindProperty("map").objectReferenceValue = mapScript;
            finishData.ApplyModifiedPropertiesWithoutUndo();

            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.sun = light;

            EditorSceneManager.SaveScene(scene, Root + "Scenes/JumpMap.unity");
            var current = EditorBuildSettings.scenes;
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(current);
            string path = Root + "Scenes/JumpMap.unity";
            if (!scenes.Exists(item => item.path == path)) scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("JumpMap scene created and added to build settings.");
        }

        private static Material Material(string name, Color color)
        {
            string path = Root + "Art/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = name;
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.position = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj;
        }
    }
}
#endif
