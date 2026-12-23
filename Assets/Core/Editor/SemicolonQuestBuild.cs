#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Semicolon.Core.Editor
{
    public static class SemicolonQuestBuild
    {
        public static void CreatePanelMaterial()
        {
            const string path = "Assets/Core/UI/Resources/QuestPanelBase.mat";
            Directory.CreateDirectory("Assets/Core/UI/Resources");
            AssetDatabase.Refresh();
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) throw new Exception("URP Unlit shader is unavailable in the Editor");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = "QuestPanelBase" };
                AssetDatabase.CreateAsset(material, path);
            }
            else material.shader = shader;
            material.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            Debug.Log("Quest panel material ready: " + path);
        }

        [MenuItem("Semicolon/Battle Arena/Build Quest APK")]
        public static void BuildBattleArena()
        {
            var scenes = new[] { "Assets/Core/Networking/Bootstrap.unity", "Assets/Game/Scenes/BattleArena.unity" };
            foreach (var scene in scenes)
                if (!File.Exists(scene)) throw new Exception("Missing battle scene: " + scene);
            string output = Path.GetFullPath("Builds/BattleArenaQuest.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Battle Arena Quest build failed: " + report.summary.result);
            Debug.Log("Battle Arena APK ready. Install this APK on Quest: " + output);
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(output);
        }
        public static void Build()
        {
            string output = Path.GetFullPath("Builds/QuestTest.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var scenes = Array.ConvertAll(EditorBuildSettings.scenes, scene => scene.path);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            });
            Debug.Log("Quest APK build result: " + report.summary.result + ", output: " + output);
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Quest APK build failed");
        }
    }
}
#endif
