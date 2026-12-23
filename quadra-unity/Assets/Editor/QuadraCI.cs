#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using System.IO;
using UnityEditor.Build.Reporting;

namespace Quadra.EditorTools
{
    /// <summary>
    /// Headless CI entry point: generates the prototype, runs structural validation,
    /// and builds a Linux player so Unity compilation errors fail the workflow.
    /// </summary>
    public static class QuadraCI
    {
        public static void BuildLinux()
        {
            try
            {
                QuadraPrototypeBuilder.GenerateForCI();

                if (!QuadraPrototypeValidator.ValidateForCI())
                    throw new BuildFailedException("QUADRA structural validation failed. See the Unity Editor log.");

                Directory.CreateDirectory("Build");

                var options = new BuildPlayerOptions
                {
                    scenes = new[]
                    {
                        "Assets/Scenes/MainMenu.unity",
                        "Assets/Scenes/Arena_01.unity"
                    },
                    locationPathName = "Build/QUADRA.x86_64",
                    target = BuildTarget.StandaloneLinux64,
                    options = BuildOptions.StrictMode
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException(
                        "QUADRA build failed: " + report.summary.result
                        + " (" + report.summary.totalErrors + " errors).");

                UnityEngine.Debug.Log("QUADRA CI: scenes generated, structural validation passed and Linux player built.");
            }
            catch (System.Exception exception)
            {
                UnityEngine.Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
