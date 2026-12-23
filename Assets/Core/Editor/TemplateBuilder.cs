#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;
using UnityEngine.XR.Hands.OpenXR;

namespace Semicolon.Core.Editor
{
    public static class TemplateBuilder
    {
        [MenuItem("Semicolon/Build Test Room")]
        public static void Build()
        {
            ConfigureAndroidOpenXR();
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "CoopPlayer";
            Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            player.AddComponent<NetworkObject>();
            var script = player.AddComponent<CoopPlayer>();
            var cameraObject = new GameObject("LocalCamera");
            cameraObject.transform.SetParent(player.transform);
            cameraObject.transform.localPosition = new Vector3(0, .6f, 0);
            var camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            var serialized = new SerializedObject(script);
            serialized.FindProperty("playerCamera").objectReferenceValue = camera;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var prefab = PrefabUtility.SaveAsPrefabAsset(player, "Assets/Core/Players/CoopPlayer.prefab");
            Object.DestroyImmediate(player);

            var bootstrap = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var managerObject = new GameObject("NetworkManager");
            var manager = managerObject.AddComponent<NetworkManager>();
            var transport = managerObject.AddComponent<UnityTransport>();
            manager.NetworkConfig.NetworkTransport = transport;
            manager.NetworkConfig.ConnectionApproval = true;
            manager.NetworkConfig.PlayerPrefab = prefab;
            managerObject.AddComponent<SessionController>();
            managerObject.AddComponent<QuestConnectionPanel>();
            var hud = managerObject.AddComponent<SessionHud>();
            var hudData = new SerializedObject(hud);
            hudData.FindProperty("session").objectReferenceValue = managerObject.GetComponent<SessionController>();
            hudData.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(bootstrap, "Assets/Core/Networking/Bootstrap.unity");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var state = new GameObject("GameState");
            state.AddComponent<NetworkObject>();
            state.AddComponent<CoopGameState>();
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor"; floor.transform.position = new Vector3(0, -.5f, 0); floor.transform.localScale = new Vector3(20, 1, 20);
            var button = GameObject.CreatePrimitive(PrimitiveType.Cube);
            button.name = "Button"; button.transform.position = new Vector3(0, .5f, 3);
            button.AddComponent<NetworkObject>();
            var buttonComponent = button.AddComponent<NetworkButton>();
            var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = "Door"; door.transform.position = new Vector3(0, 1, 5); door.transform.localScale = new Vector3(2, 2, .3f);
            door.AddComponent<NetworkObject>();
            var doorComponent = door.AddComponent<NetworkDoor>();
            var buttonSerialized = new SerializedObject(buttonComponent);
            var onPressed = buttonSerialized.FindProperty("onPressed");
            onPressed.FindPropertyRelative("m_PersistentCalls.m_Calls").ClearArray();
            buttonSerialized.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(buttonComponent.GetType().GetField("onPressed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(buttonComponent) as UnityEngine.Events.UnityEvent, doorComponent.Toggle);
            EditorSceneManager.SaveScene(scene, "Assets/Game/Scenes/TestRoom.unity");
            EditorBuildSettings.scenes = new[] {
                new EditorBuildSettingsScene("Assets/Core/Networking/Bootstrap.unity", true),
                new EditorBuildSettingsScene("Assets/Game/Scenes/TestRoom.unity", true)
            };
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Semicolon/Configure Quest OpenXR")]
        public static void ConfigureAndroidOpenXR()
        {
            const string path = "Assets/Core/AndroidXRSettings.asset";
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget settings);
            if (settings == null)
            {
                settings = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(path);
                if (settings == null)
                {
                    settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    AssetDatabase.CreateAsset(settings, path);
                }
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, settings, true);
            }
            if (!settings.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android))
                settings.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);
            var manager = settings.ManagerSettingsForBuildTarget(BuildTargetGroup.Android);
            if (!XRPackageMetadataStore.AssignLoader(manager, typeof(OpenXRLoader).FullName, BuildTargetGroup.Android))
                Debug.LogError("Could not enable Android OpenXR loader");
            manager.automaticLoading = true;
            manager.automaticRunning = true;
            FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
            var openXR = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            if (openXR != null)
            {
                var quest = openXR.GetFeature<MetaQuestFeature>();
                var touch = openXR.GetFeature<OculusTouchControllerProfile>();
                var touchPlus = openXR.GetFeature<MetaQuestTouchPlusControllerProfile>();
                var touchPro = openXR.GetFeature<MetaQuestTouchProControllerProfile>();
                var handTracking = openXR.GetFeature<HandTracking>();
                var handAim = openXR.GetFeature<MetaHandTrackingAim>();
                if (quest != null) quest.enabled = true;
                if (touch != null) touch.enabled = true;
                if (touchPlus != null) touchPlus.enabled = true;
                if (touchPro != null) touchPro.enabled = true;
                if (handTracking != null) handTracking.enabled = true;
                else Debug.LogError("OpenXR Hand Tracking feature is unavailable.");
                if (handAim != null) handAim.enabled = true;
                else Debug.LogError("OpenXR Meta Hand Tracking Aim feature is unavailable.");
                EditorUtility.SetDirty(openXR);
            }
            else Debug.LogError("Android OpenXR settings are unavailable. Check Android Build Support in Unity Hub.");
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
