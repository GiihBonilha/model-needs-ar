using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Entradas para uso via linha de comando (Unity -batchmode -executeMethod).
/// Use pelo build.ps1 na raiz do projeto.
///
///   BuildScript.CheckCompile  -> só abre o projeto e confirma que os scripts compilam
///   BuildScript.BuildAndroid  -> gera o APK em Builds/Android/
///
/// Argumentos opcionais (depois de -executeMethod):
///   -buildOutput "caminho/arquivo.apk"
///   -development               (build de desenvolvimento)
///   -scenes "A.unity;B.unity"  (usa só estas cenas, em vez das do Build Settings)
/// </summary>
public static class BuildScript
{
    const string Tag = "[BuildScript]";

    public static void CheckCompile()
    {
        // Se chegamos aqui, a Unity já compilou os assemblies do projeto.
        // Com erro de compilação, a Unity nem consegue chamar este método
        // e encerra com código != 0 ("executeMethod class 'BuildScript' could not be found").
        if (EditorUtility.scriptCompilationFailed)
        {
            Debug.LogError($"{Tag} COMPILE_FAILED: há erros de compilação nos scripts.");
            EditorApplication.Exit(2);
            return;
        }

        Debug.Log($"{Tag} COMPILE_OK: scripts compilaram sem erros.");
        EditorApplication.Exit(0);
    }

    public static void BuildAndroid()
    {
        try
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.Log($"{Tag} Trocando build target para Android...");
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                {
                    Debug.LogError($"{Tag} BUILD_FAILED: não foi possível trocar para Android (módulo instalado?).");
                    EditorApplication.Exit(3);
                    return;
                }
            }

            // -scenes "Assets/Scenes/A.unity;Assets/Scenes/B.unity" substitui a lista do Build Settings
            // (útil para um APK de teste só com a cena de RA do Data Needs)
            string scenesArg = GetArg("-scenes");
            string[] scenes = !string.IsNullOrEmpty(scenesArg)
                ? scenesArg.Split(';').Select(s => s.Trim()).Where(s => s.Length > 0).ToArray()
                : EditorBuildSettings.scenes
                    .Where(s => s.enabled)
                    .Select(s => s.path)
                    .ToArray();

            foreach (var s in scenes.Where(s => !File.Exists(s)))
            {
                Debug.LogError($"{Tag} BUILD_FAILED: cena não encontrada: {s}");
                EditorApplication.Exit(5);
                return;
            }

            if (scenes.Length == 0)
            {
                Debug.LogError($"{Tag} BUILD_FAILED: nenhuma cena habilitada em File > Build Settings.");
                EditorApplication.Exit(4);
                return;
            }

            string output = GetArg("-buildOutput") ?? Path.Combine("Builds", "Android", $"{PlayerSettings.productName}.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));

            EditorUserBuildSettings.buildAppBundle = false; // APK, não AAB

            var options = BuildOptions.None;
            if (HasArg("-development"))
                options |= BuildOptions.Development;

            Debug.Log($"{Tag} Cenas: {string.Join(", ", scenes)}");
            Debug.Log($"{Tag} Saída: {Path.GetFullPath(output)}");

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = options,
            });

            var summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"{Tag} BUILD_OK: {summary.outputPath} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalTime:mm\\:ss})");
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"{Tag} BUILD_FAILED: resultado {summary.result}, {summary.totalErrors} erro(s).");
                EditorApplication.Exit(1);
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"{Tag} BUILD_FAILED: exceção {e}");
            EditorApplication.Exit(1);
        }
    }

    static bool HasArg(string name) =>
        Environment.GetCommandLineArgs().Any(a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));

    static string GetArg(string name)
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                return args[i + 1];
        return null;
    }
}
