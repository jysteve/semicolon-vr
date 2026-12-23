using System;
using Semicolon.Core;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Semicolon.Games.JumpMap.Editor
{
    [InitializeOnLoad]
    public static class JumpMapSolo
    {
        private const string SessionKey = "Semicolon.JumpMap.SoloPreviousScene";
        private const string Bootstrap = "Assets/Core/Networking/Bootstrap.unity";
        private const string MapName = "JumpMap";
        private static bool sceneRequested;
        private static double deadline;

        static JumpMapSolo() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        [MenuItem("Semicolon/Play Jump Map (PC Only)")]
        public static void StartTest()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var bootstrap = AssetDatabase.LoadAssetAtPath<SceneAsset>(Bootstrap);
            if (bootstrap == null) throw new InvalidOperationException("Bootstrap scene is missing.");
            SessionState.SetString(SessionKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = bootstrap;
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("Semicolon/Play Jump Map (PC Only)", true)]
        private static bool CanStartTest() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

        [MenuItem("Semicolon/PC Test - Move to Selected Platform")]
        public static void MoveToSelectedPlatform()
        {
            var platform = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponent<Collider>() : null;
            var net = NetworkManager.Singleton;
            if (!CanMoveToSelectedPlatform() || platform == null || net == null) return;
            var pc = net.LocalClient.PlayerObject.GetComponent<CoopPlayer>();
            var motor = pc.GetComponent<CharacterController>();
            var bounds = platform.bounds;
            var ray = new Ray(new Vector3(bounds.center.x, bounds.max.y + 1f, bounds.center.z), Vector3.down);
            if (!platform.Raycast(ray, out var hit, bounds.size.y + 2f) || hit.normal.y <= .5f)
            {
                Debug.LogWarning("Select a platform with a walkable upper surface.");
                return;
            }
            motor.enabled = false;
            pc.transform.position = hit.point + Vector3.up * (motor.height * .5f - motor.center.y + motor.skinWidth);
            pc.ResetMovement();
            motor.enabled = true;
        }

        [MenuItem("Semicolon/PC Test - Move to Selected Platform", true)]
        private static bool CanMoveToSelectedPlatform()
        {
            var net = NetworkManager.Singleton;
            var selected = Selection.activeGameObject;
            return EditorApplication.isPlaying && SessionState.GetString(SessionKey, "-") != "-" &&
                SceneManager.GetActiveScene().name == MapName && net != null && net.IsHost &&
                net.ConnectedClientsIds.Count == 1 && net.LocalClient.PlayerObject != null &&
                selected != null && selected.scene == SceneManager.GetActiveScene() &&
                selected.TryGetComponent<Collider>(out var platform) && platform.enabled && !platform.isTrigger &&
                !selected.TryGetComponent<CoopPlayer>(out _);
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            string previous = SessionState.GetString(SessionKey, "-");
            if (previous == "-") return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                sceneRequested = false;
                deadline = EditorApplication.timeSinceStartup + 40;
                EditorApplication.update += StartLocalSession;
            }
            else if (state == PlayModeStateChange.ExitingPlayMode || state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.update -= StartLocalSession;
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null :
                    AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                SessionState.EraseString(SessionKey);
            }
        }

        private static void StartLocalSession()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("PC-only JumpMap did not start.");
                var session = Object.FindAnyObjectByType<SessionController>();
                if (session == null || !session.didStart) return;
                var net = session.GetComponent<NetworkManager>();
                if (!net.IsListening)
                {
                    var hud = session.GetComponent<SessionHud>();
                    if (hud != null) hud.enabled = false;
                    foreach (var camera in session.GetComponentsInChildren<Camera>())
                        camera.gameObject.SetActive(false);
                    net.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 0, "127.0.0.1");
                    if (!net.StartHost()) throw new InvalidOperationException("Could not start local JumpMap host.");
                    return;
                }
                if (!net.IsHost || !net.IsConnectedClient) return;
                if (!sceneRequested)
                {
                    var result = net.SceneManager.LoadScene(MapName, LoadSceneMode.Single);
                    if (result != SceneEventProgressStatus.Started)
                        throw new InvalidOperationException("Could not load JumpMap: " + result);
                    sceneRequested = true;
                    return;
                }
                if (SceneManager.GetActiveScene().name != MapName) return;
                var bridge = Object.FindAnyObjectByType<JumpMapBridge>();
                var player = net.LocalClient.PlayerObject;
                if (bridge == null || !bridge.IsSpawned || player == null || !player.IsSpawned) return;
                EditorApplication.update -= StartLocalSession;
                Debug.Log("[JumpMap] PC-only test ready. WASD / Space / Shift. Stop Play to resume editing.");
            }
            catch (Exception error)
            {
                EditorApplication.update -= StartLocalSession;
                Debug.LogException(error);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else EditorApplication.ExitPlaymode();
            }
        }
    }
}
