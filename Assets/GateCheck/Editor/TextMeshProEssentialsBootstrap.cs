#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace GateCheck.Editor
{
    [InitializeOnLoad]
    public static class TextMeshProEssentialsBootstrap
    {
        private const string SettingsAssetPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string SessionKey = "GateCheck.TMP.Essentials.ImportAttempted";
        private static double batchImportDeadline;

        static TextMeshProEssentialsBootstrap()
        {
            EditorApplication.delayCall += EnsureEssentials;
        }

        [MenuItem("GateCheck/Import TextMeshPro Essentials")]
        private static void ImportEssentialsFromMenu()
        {
            TryImportEssentials(true);
        }

        public static void ImportEssentialsForBatchmode()
        {
            if (HasEssentials())
            {
                Debug.Log("GateCheck TextMeshPro essentials are already imported.");
                EditorApplication.Exit(0);
                return;
            }

            string packagePath = FindEssentialsPackagePath();
            if (string.IsNullOrEmpty(packagePath))
            {
                Debug.LogError("GateCheck could not locate the TMP Essential Resources package.");
                throw new InvalidOperationException("TextMeshPro essentials package could not be located.");
            }

            Debug.Log("GateCheck importing TextMeshPro essentials from " + packagePath);
            AssetDatabase.importPackageCompleted += OnBatchImportCompleted;
            AssetDatabase.importPackageFailed += OnBatchImportFailed;
            batchImportDeadline = EditorApplication.timeSinceStartup + 30.0;
            AssetDatabase.ImportPackage(packagePath, false);
            EditorApplication.update += PollBatchImport;
        }

        private static void EnsureEssentials()
        {
            if (SessionState.GetBool(SessionKey, false) || HasEssentials())
            {
                return;
            }

            SessionState.SetBool(SessionKey, true);
            TryImportEssentials(false);
        }

        private static bool HasEssentials()
        {
            return AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(SettingsAssetPath) != null;
        }

        private static bool TryImportEssentials(bool interactive)
        {
            if (HasEssentials())
            {
                return true;
            }

            Type importerType = FindType("TMPro.TMP_PackageResourceImporter");
            if (importerType == null)
            {
                if (interactive)
                {
                    EditorUtility.DisplayDialog("GateCheck", "TextMeshPro importer was not found. Confirm the com.unity.textmeshpro package is installed, then use Window > TextMeshPro > Import TMP Essential Resources.", "OK");
                }

                Debug.LogWarning("GateCheck could not find the TextMeshPro resource importer.");
                return false;
            }

            MethodInfo method = FindImportResourcesMethod(importerType);
            if (method == null)
            {
                if (interactive)
                {
                    EditorUtility.DisplayDialog("GateCheck", "TextMeshPro importer API shape was not recognized. Use Window > TextMeshPro > Import TMP Essential Resources.", "OK");
                }

                Debug.LogWarning("GateCheck could not invoke the TextMeshPro essentials importer.");
                return false;
            }

            try
            {
                method.Invoke(null, BuildImportArguments(method, interactive));
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                if (HasEssentials())
                {
                    return true;
                }

                return TryImportEssentialsPackage(interactive);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("GateCheck TextMeshPro essentials importer failed: " + ex.GetType().Name);
                if (TryImportEssentialsPackage(interactive))
                {
                    return true;
                }

                if (interactive)
                {
                    EditorUtility.DisplayDialog("GateCheck", "TextMeshPro essentials import failed. Use Window > TextMeshPro > Import TMP Essential Resources.", "OK");
                }

                return false;
            }
        }

        private static bool TryImportEssentialsPackage(bool interactive)
        {
            string packagePath = FindEssentialsPackagePath();
            if (string.IsNullOrEmpty(packagePath))
            {
                Debug.LogWarning("GateCheck could not locate the TMP Essential Resources package.");
                return false;
            }

            AssetDatabase.ImportPackage(packagePath, interactive);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            return HasEssentials();
        }

        private static void PollBatchImport()
        {
            if (HasEssentials())
            {
                CompleteBatchImport(0, "GateCheck TextMeshPro essentials import completed.");
                return;
            }

            if (EditorApplication.timeSinceStartup > batchImportDeadline)
            {
                CompleteBatchImport(1, "GateCheck TextMeshPro essentials import timed out.");
            }
        }

        private static void OnBatchImportCompleted(string packageName)
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            int exitCode = HasEssentials() ? 0 : 1;
            CompleteBatchImport(exitCode, "GateCheck TMP package import completed: " + packageName);
        }

        private static void OnBatchImportFailed(string packageName, string errorMessage)
        {
            CompleteBatchImport(1, "GateCheck TMP package import failed: " + packageName + " - " + errorMessage);
        }

        private static void CompleteBatchImport(int exitCode, string message)
        {
            EditorApplication.update -= PollBatchImport;
            AssetDatabase.importPackageCompleted -= OnBatchImportCompleted;
            AssetDatabase.importPackageFailed -= OnBatchImportFailed;

            if (exitCode == 0)
            {
                AssetDatabase.SaveAssets();
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }

            EditorApplication.Exit(exitCode);
        }

        private static string FindEssentialsPackagePath()
        {
            string projectPackage = FindPackageUnder(Path.GetFullPath("Library/PackageCache"));
            if (!string.IsNullOrEmpty(projectPackage))
            {
                return projectPackage;
            }

            string builtinPackage = Path.Combine(
                EditorApplication.applicationContentsPath,
                "Resources",
                "PackageManager",
                "BuiltInPackages",
                "com.unity.ugui",
                "Package Resources",
                "TMP Essential Resources.unitypackage");
            return File.Exists(builtinPackage) ? builtinPackage : string.Empty;
        }

        private static string FindPackageUnder(string root)
        {
            if (!Directory.Exists(root))
            {
                return string.Empty;
            }

            string[] packages = Directory.GetFiles(root, "TMP Essential Resources.unitypackage", SearchOption.AllDirectories);
            return packages.Length > 0 ? packages[0] : string.Empty;
        }

        private static Type FindType(string fullName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type type = assemblies[i].GetType(fullName);
                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }

        private static MethodInfo FindImportResourcesMethod(Type importerType)
        {
            MethodInfo[] methods = importerType.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                if (methods[i].Name == "ImportResources")
                {
                    return methods[i];
                }
            }

            return null;
        }

        private static object[] BuildImportArguments(MethodInfo method, bool interactive)
        {
            ParameterInfo[] parameters = method.GetParameters();
            object[] args = new object[parameters.Length];

            for (int i = 0; i < parameters.Length; i++)
            {
                Type parameterType = parameters[i].ParameterType;
                if (parameterType == typeof(bool))
                {
                    args[i] = ResolveBoolArgument(parameters[i], i, interactive);
                }
                else if (parameterType.IsEnum)
                {
                    args[i] = FindEssentialEnumValue(parameterType);
                }
                else
                {
                    args[i] = parameterType.IsValueType ? Activator.CreateInstance(parameterType) : null;
                }
            }

            return args;
        }

        private static bool ResolveBoolArgument(ParameterInfo parameter, int index, bool interactive)
        {
            string name = parameter.Name == null ? string.Empty : parameter.Name.ToLowerInvariant();
            if (name.Contains("essential"))
            {
                return true;
            }

            if (name.Contains("example") || name.Contains("extra"))
            {
                return false;
            }

            if (name.Contains("interactive"))
            {
                return interactive;
            }

            if (index == 0)
            {
                return true;
            }

            if (index == 1)
            {
                return false;
            }

            return interactive;
        }

        private static object FindEssentialEnumValue(Type enumType)
        {
            Array values = Enum.GetValues(enumType);
            for (int i = 0; i < values.Length; i++)
            {
                string name = Enum.GetName(enumType, values.GetValue(i));
                if (!string.IsNullOrEmpty(name) && name.ToLowerInvariant().Contains("essential"))
                {
                    return values.GetValue(i);
                }
            }

            return values.Length > 0 ? values.GetValue(0) : Activator.CreateInstance(enumType);
        }
    }
}
#endif
