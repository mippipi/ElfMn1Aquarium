using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using ElfMn1Aquarium;

namespace ElfMn1Aquarium.EditorTools
{
    public static class BuildAquarium
    {
        // Set via -executeMethod arg? Keep in sync with release tag.
        public const string AppVersion = "1.1.0";

        public static void SetupAndBuild()
        {
            try
            {
                SetupProjectSettings();
                string scenePath = BuildScene();
                BuildPlayer(scenePath);
                Debug.Log("[BuildAquarium] ALL DONE");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[BuildAquarium] FAILED: " + e);
                EditorApplication.Exit(1);
            }
        }

        static void SetupProjectSettings()
        {
            var playerSettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (playerSettings.Length > 0)
            {
                var so = new SerializedObject(playerSettings[0]);
                var prop = so.FindProperty("activeInputHandler");
                if (prop != null)
                {
                    prop.intValue = 2; // Both
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            PlayerSettings.productName = "ElfMn1Aquarium";
            PlayerSettings.companyName = "ElfMn1Aquarium";
            PlayerSettings.bundleVersion = AppVersion;

            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.vSyncCount = 0;
            }
            QualitySettings.SetQualityLevel(current, false);

            var graphicsSettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (graphicsSettings.Length > 0)
            {
                var so = new SerializedObject(graphicsSettings[0]);
                var list = so.FindProperty("m_AlwaysIncludedShaders");
                if (list != null)
                {
                    string[] names =
                    {
                        "Aquarium/Fish", "Aquarium/Plant", "Aquarium/WaterSurface",
                        "Aquarium/LightShaft", "Universal Render Pipeline/Lit",
                        "Universal Render Pipeline/Particles/Unlit",
                    };
                    foreach (var name in names)
                    {
                        var shader = Shader.Find(name);
                        if (shader == null) continue;
                        bool exists = false;
                        for (int i = 0; i < list.arraySize; i++)
                            if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                                exists = true;
                        if (!exists)
                        {
                            list.InsertArrayElementAtIndex(list.arraySize);
                            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
                        }
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            AssetDatabase.SaveAssets();
        }

        static string BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/SRDisplayUnityPlugin/Runtime/Prefabs/PortraitSRDisplayManager.prefab");
            if (prefab == null)
                throw new Exception("PortraitSRDisplayManager prefab not found (SDK import failed?)");
            var manager = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            manager.transform.position = Vector3.zero;

            var go = new GameObject("Aquarium");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            var bootstrap = go.AddComponent<AquariumBootstrap>();
            bootstrap.tankSize = new Vector3(0.30f, 0.35f, 0.20f);
            bootstrap.ambientClip = AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/Audio/aquarium_ambient.wav");

            Directory.CreateDirectory("Assets/Scenes");
            string scenePath = "Assets/Scenes/Aquarium.unity";
            if (!EditorSceneManager.SaveScene(scene, scenePath))
                throw new Exception("Failed to save scene");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            return scenePath;
        }

        static void BuildPlayer(string scenePath)
        {
            string outDir = "/root/elf-aquarium/build";
            Directory.CreateDirectory(outDir);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = Path.Combine(outDir, "ElfMn1Aquarium.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"[BuildAquarium] Build result: {summary.result}, size: {summary.totalSize} bytes, errors: {summary.totalErrors}, warnings: {summary.totalWarnings}");
            if (summary.result != BuildResult.Succeeded)
                throw new Exception("Build failed: " + summary.result);
        }
    }
}
