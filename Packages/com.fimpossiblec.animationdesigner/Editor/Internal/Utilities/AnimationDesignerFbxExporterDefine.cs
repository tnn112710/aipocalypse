using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.PackageManager;
using PackageManagerInfo = UnityEditor.PackageManager.PackageInfo;

namespace FimpossibleC.AnimationDesignerInternal
{
    /// <summary>
    /// Keeps Animation Designer's FBX integration define in sync with Unity's FBX Exporter package
    /// </summary>
    [InitializeOnLoad]
    internal static class AnimationDesignerFbxExporterDefine
    {
        internal const string DefineSymbol = "FIMSPACE_UNITY_FBX_EXPORTER";
        private const string FbxExporterPackageName = "com.unity.formats.fbx";
        private static readonly Version MinimumFbxExporterVersion = new Version(5, 0, 0);

        static AnimationDesignerFbxExporterDefine()
        {
            EditorApplication.delayCall += RefreshDefineSymbols;
            Events.registeredPackages += OnRegisteredPackagesChanged;
        }

        private static void OnRegisteredPackagesChanged(PackageRegistrationEventArgs eventArgs)
        {
            RefreshDefineSymbols();
        }

        private static void RefreshDefineSymbols()
        {
            bool shouldBeDefined = IsFbxExporterInstalled();

#pragma warning disable 618

            foreach (BuildTargetGroup buildTargetGroup in Enum.GetValues(typeof(BuildTargetGroup)))
            {
                if (buildTargetGroup == BuildTargetGroup.Unknown) continue;

                try
                {
                    string currentSymbols = GetScriptingDefineSymbols(buildTargetGroup);

                    List<string> symbols = ParseSymbols(currentSymbols);

                    bool containsSymbol = symbols.Contains(DefineSymbol);

                    if (containsSymbol == shouldBeDefined) continue;

                    if (shouldBeDefined) symbols.Add(DefineSymbol); else symbols.RemoveAll(symbol => symbol == DefineSymbol);

                    SetScriptingDefineSymbols(buildTargetGroup, string.Join(";", symbols));
                }
                catch (ArgumentException)
                {
                    //UnityEngine.Debug.Log( "[Animation Designer] Exception occured when changing FIMSPACE_UNITY_FBX_EXPORTER Scripting Define Symbol in player settings." );
                }
            }

#pragma warning restore 618

        }

        private static string GetScriptingDefineSymbols(BuildTargetGroup buildTargetGroup)
        {
#if UNITY_2021_2_OR_NEWER
            return PlayerSettings.GetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.FromBuildTargetGroup(buildTargetGroup));
#else
            return PlayerSettings.GetScriptingDefineSymbolsForGroup(buildTargetGroup);
#endif
        }

        private static void SetScriptingDefineSymbols(BuildTargetGroup buildTargetGroup, string symbols)
        {
#if UNITY_2021_2_OR_NEWER
            PlayerSettings.SetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.FromBuildTargetGroup(buildTargetGroup), symbols);
#else
            PlayerSettings.SetScriptingDefineSymbolsForGroup(buildTargetGroup, symbols);
#endif
        }

        private static bool IsFbxExporterInstalled()
        {
            PackageManagerInfo[] packages = PackageManagerInfo.GetAllRegisteredPackages();
            if (packages == null) return false;

            foreach (PackageManagerInfo packageInfo in packages)
            {
                if (packageInfo == null || packageInfo.name != FbxExporterPackageName) continue;

                string versionText = packageInfo.version.Split('-', '+')[0];
                Version installedVersion;

                bool isRight = Version.TryParse(versionText, out installedVersion);
                if ( isRight) isRight = installedVersion >= MinimumFbxExporterVersion;

                return isRight;
            }

            return false;
        }

        private static List<string> ParseSymbols(string symbols)
        {
            List<string> result = new List<string>();
            if (string.IsNullOrEmpty(symbols)) return result;
            
            string[] splitSymbols = symbols.Split(';');

            foreach (string symbol in splitSymbols)
            {
                string trimmedSymbol = symbol.Trim();
                if (trimmedSymbol.Length > 0 && result.Contains(trimmedSymbol) == false) result.Add(trimmedSymbol);
            }

            return result;
        }

    }

}
