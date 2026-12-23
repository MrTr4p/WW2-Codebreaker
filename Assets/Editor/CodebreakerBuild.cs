using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Codebreaker.Editor
{
    public static class CodebreakerBuild
    {
        [MenuItem("Codebreaker/Prepare Main Scene")]
        public static void Prepare()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before preparing or building the scene.");
            CodebreakerSceneSetup.PreserveOpenScenes();
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            CodebreakerSceneSetup.EnsureSceneObjects(scene);
            if (UnityEngine.Object.FindFirstObjectByType<CodebreakerGame>() == null)
                new GameObject("Codebreaker / Game").AddComponent<CodebreakerGame>();
            if (Camera.main != null && UnityEngine.Object.FindFirstObjectByType<ModeledOffice>() == null)
            {
                Camera.main.orthographic = true;
                Camera.main.transform.position = new Vector3(0, 0, -10);
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = FieldUI.Ink;
            }
            EditorSceneManager.SaveScene(scene);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Main.unity");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
            PlayerSettings.companyName = "Codebreaker";
            PlayerSettings.productName = "WW2 Codebreaker";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            AssetDatabase.SaveAssets();
            Debug.Log("CODEBREAKER: Main scene prepared.");
        }

        [MenuItem("Codebreaker/Run Gameplay Checks")]
        public static void Check()
        {
            CodebreakerSceneSetup.Validate();
            CodebreakerChecks.Run();
        }

        [MenuItem("Codebreaker/Build Linux Prototype")]
        public static void BuildLinux()
        {
            Prepare();
            Check();
            string directory="Builds/Report";
            string[] arguments=Environment.GetCommandLineArgs();
            int output=Array.IndexOf(arguments,"--codebreaker-output");
            if(output>=0 && output+1<arguments.Length)directory=arguments[output+1];
            Directory.CreateDirectory(directory);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = Path.Combine(directory,"Codebreaker.x86_64"),
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Codebreaker build failed: " + report.summary.result);
            Debug.Log("CODEBREAKER_BUILD_OK: " + report.summary.totalSize + " bytes");
        }
    }
}
