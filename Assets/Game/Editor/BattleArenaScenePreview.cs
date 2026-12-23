using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Semicolon.Games.BattleArena.EditorTools
{
    /// <summary>Bakes the runtime arena art into the open scene for edit-mode viewing.</summary>
    public static class BattleArenaScenePreview
    {
        const string RootName = "ArenaBlockout";
        const string ArtName = "APEX / Sunset Circuit";
        const string AssetFolder = "Assets/Game/Generated/ArenaPreview";

        [MenuItem("Semicolon/Battle Arena/Bake Design Into Scene")]
        public static void Bake()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != "BattleArena" || !scene.IsValid())
            {
                EditorUtility.DisplayDialog("Battle Arena Preview", "Open Assets/Game/Scenes/BattleArena.unity first.", "OK");
                return;
            }
            var root = GameObject.Find(RootName);
            if (!root)
            {
                EditorUtility.DisplayDialog("Battle Arena Preview", "ArenaBlockout was not found in the open scene.", "OK");
                return;
            }
            if (FindArt(root.transform))
            {
                EditorUtility.DisplayDialog("Battle Arena Preview", "The design is already baked into this scene. Use Clear Design Preview before rebuilding it.", "OK");
                return;
            }
            if (scene.isDirty && !Application.isBatchMode &&
                !EditorUtility.DisplayDialog("Save Scene Preview", "This will save the open BattleArena scene, including its current unsaved changes.", "Bake and Save", "Cancel"))
                return;

            EnsureFolder();
            var stage = root.GetComponent<ArenaStage>();
            if (!stage) stage = root.AddComponent<ArenaStage>();
            stage.Build();
            var art = stage.ArtRoot ? stage.ArtRoot : FindArt(root.transform);
            if (!art)
            {
                var childNames = new System.Collections.Generic.List<string>();
                foreach (Transform child in root.transform) childNames.Add(child.name);
                string children = string.Join(", ", childNames);
                string detail = $"Arena art root is null. Stage component: {(stage ? "present" : "missing")}; direct children: {children}";
                Debug.LogError(detail, root);
                EditorUtility.DisplayDialog("Battle Arena Preview", detail, "OK");
                return;
            }

            int index = 0;
            foreach (var filter in art.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (!mesh) continue;
                string path = $"{AssetFolder}/ArenaMesh_{index++:00}.asset";
                if (AssetDatabase.LoadAssetAtPath<Mesh>(path)) AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                filter.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            }

            var renderer = art.GetComponentInChildren<MeshRenderer>(true);
            if (renderer && renderer.sharedMaterial)
            {
                const string materialPath = AssetFolder + "/ArenaFinish.mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(materialPath)) AssetDatabase.DeleteAsset(materialPath);
                AssetDatabase.CreateAsset(renderer.sharedMaterial, materialPath);
                var savedMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                foreach (var item in art.GetComponentsInChildren<MeshRenderer>(true)) item.sharedMaterial = savedMaterial;
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = root;
            SceneView.lastActiveSceneView?.FrameSelected();
            Debug.Log("Battle Arena design baked into the scene. Runtime uses these saved meshes without generating a duplicate.", root);
        }

        [MenuItem("Semicolon/Battle Arena/Clear Design Preview")]
        public static void Clear()
        {
            var scene = SceneManager.GetActiveScene();
            var root = GameObject.Find(RootName);
            if (scene.name != "BattleArena" || !root) return;
            var art = FindArt(root.transform);
            if (!art)
            {
                EditorUtility.DisplayDialog("Battle Arena Preview", "No baked design preview was found.", "OK");
                return;
            }
            if (scene.isDirty && !Application.isBatchMode &&
                !EditorUtility.DisplayDialog("Clear Scene Preview", "This will save the open BattleArena scene after removing the baked design.", "Clear and Save", "Cancel"))
                return;

            Object.DestroyImmediate(art.gameObject);
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true)) renderer.enabled = true;
            AssetDatabase.DeleteAsset(AssetFolder);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Battle Arena design preview cleared; original blockout visuals are visible again.", root);
        }

        static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Game/Generated"))
                AssetDatabase.CreateFolder("Assets/Game", "Generated");
            if (!AssetDatabase.IsValidFolder(AssetFolder))
                AssetDatabase.CreateFolder("Assets/Game/Generated", "ArenaPreview");
        }

        static Transform FindArt(Transform root)
        {
            foreach (Transform child in root)
                if (child.name == ArtName) return child;
            return null;
        }
    }
}
