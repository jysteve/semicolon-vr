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
            var shader = Shader.Find("Semicolon/QuestOverlay");
            if (shader == null) throw new Exception("Quest overlay shader is unavailable in the Editor");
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

        public static void Build()
        {
            BuildTo("Builds/QuestTest.apk");
        }

        [MenuItem("Semicolon/Build Quest JumpMap APK")]
        public static void BuildJumpMap()
        {
            BuildTo("Builds/QuestJumpMap.apk");
        }

        private static void BuildTo(string outputPath)
        {
            // Refresh the Quest hand/controller features before packaging; switching
            // branches or profiles must not silently disable them in a later APK.
            TemplateBuilder.ConfigureAndroidOpenXR();
            string output = Path.GetFullPath(outputPath);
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
