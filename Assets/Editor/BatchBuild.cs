#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Сборочный вход для CI/батча: настраивает сеть в сцене и собирает Windows-плеер.
// Вызов: Unity -batchmode -quit -executeMethod BatchBuild.BuildWindows -projectPath ...
public static class BatchBuild
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string OutDir = "Build";
    const string ExeName = "CrimeBay.exe";

    public static void BuildWindows()
    {
        int code = Run();
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    // URP-шейдеры не держатся ни одним ассетом: город строится в рантайме через Shader.Find.
    // Без этого списка сборка вырезает их, и город становится невидимым.
    static void EnsureAlwaysIncludedShaders()
    {
        string[] wanted =
        {
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Unlit",
            "Universal Render Pipeline/Particles/Unlit",
            "Universal Render Pipeline/Simple Lit",
            "Skybox/Procedural"
        };

        UnityEngine.Object gsObj = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0];
        SerializedObject so = new SerializedObject(gsObj);
        SerializedProperty arr = so.FindProperty("m_AlwaysIncludedShaders");

        for (int w = 0; w < wanted.Length; w++)
        {
            Shader sh = Shader.Find(wanted[w]);
            if (sh == null)
            {
                Debug.LogWarning("[BatchBuild] шейдер не найден: " + wanted[w]);
                continue;
            }

            bool present = false;
            for (int i = 0; i < arr.arraySize; i++)
            {
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) { present = true; break; }
            }
            if (present) continue;

            arr.InsertArrayElementAtIndex(arr.arraySize);
            arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
            Debug.Log("[BatchBuild] always-included: " + wanted[w]);
        }

        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }

    // Возвращает 0 при успехе, 1 при ошибке.
    public static int Run()
    {
        Debug.Log("[BatchBuild] start");

        if (!File.Exists(ScenePath))
        {
            Debug.LogError("[BatchBuild] Нет сцены " + ScenePath);
            return 1;
        }

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // Шаг 2 плана: префаб NetPlayer + NetworkManager в сцене.
        try
        {
            NetSetup.Setup();
        }
        catch (Exception e)
        {
            Debug.LogError("[BatchBuild] NetSetup упал: " + e);
            return 1;
        }

        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();

        EnsureAlwaysIncludedShaders();

        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled && File.Exists(s.path))
            .Select(s => s.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            Debug.LogError("[BatchBuild] В Build Settings нет включённых сцен");
            return 1;
        }

        string outPath = Path.Combine(OutDir, ExeName);
        Directory.CreateDirectory(OutDir);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outPath,
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        Debug.Log("[BatchBuild] result=" + summary.result +
                  " errors=" + summary.totalErrors +
                  " size=" + summary.totalSize +
                  " time=" + summary.totalTime);

        if (summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("[BatchBuild] Сборка не удалась");
            return 1;
        }

        Debug.Log("[BatchBuild] OK -> " + Path.GetFullPath(outPath));
        return 0;
    }
}
#endif
