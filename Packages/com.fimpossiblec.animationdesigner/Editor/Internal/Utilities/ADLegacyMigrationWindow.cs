using FimpossibleC.AnimationDesignerInternal;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    internal sealed class ADLegacyMigrationWindow : EditorWindow
    {
        const string PackageEditor = "Packages/com.fimpossiblec.animationdesigner/Editor/";
        const string LegacyWindowGuid = "feb681f253f85aa47833941453cb633a";
        const string LegacySaveGuid = "36c36fe9a61e5ad4799033b4dd76f6ea";

        [Serializable]
        private class Module
        {
            public string legacy;
            public string replacement;
            public string legacyScript;
            public string baseline;
        }

        [Serializable]
        private class Catalog
        {
            public Module[] modules;
            public Module[] retiredModules;
        }

        const string DestinationLabel = "FImpossible Creations/Editor/ADesigner Saves Directory";
        const string Destination = "Assets/" + DestinationLabel;
        enum FindingKind { BuiltIn, RetiredModule, Character, UserCopy, RepairReferences, ScriptIcon }

        readonly List<(FindingKind Kind, string Source, string Target, UnityEngine.Object SourceAsset, UnityEngine.Object TargetAsset)> findings = new List<(FindingKind, string, string, UnityEngine.Object, UnityEngine.Object)>();
        readonly HashSet<string> targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, string> replacements = new Dictionary<string, string>();
        readonly Dictionary<string, string> retiredModuleScripts = new Dictionary<string, string>();

        bool migrationFailed;
        string scanError;
        string blockingReference;
        string result;

        GUIStyle targetPathStyle;
        Texture moduleIcon;
        Texture saveIcon;

        string legacyRoot;
        Vector2 scroll;

        [InitializeOnLoadMethod]
        static void CheckAfterReload()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || SessionState.GetBool("AD.LegacyPreviewShown", false)) return;
                if (string.IsNullOrEmpty(FindLegacyRoot())) return;

                SessionState.SetBool("AD.LegacyPreviewShown", true);
                Open();
            };
        }

        [MenuItem("Window/FImpossible Creations/Animation Designer Migration")]
        static void Open() => GetWindow<ADLegacyMigrationWindow>();

        static string FindLegacyRoot()
        {
            string path = AssetDatabase.GUIDToAssetPath(LegacyWindowGuid);

            if (path.StartsWith("Assets/", StringComparison.Ordinal) && File.Exists(path))
            {
                string root = Path.GetDirectoryName(path).Replace('\\', '/');
                if (root.StartsWith("Assets/", StringComparison.Ordinal) && Path.GetFileName(root) == "Animation Designer") return root;
            }

            string folder = AssetDatabase.GUIDToAssetPath("1bd3f615be0a02f42b61f1807b52745d");
            if (folder.StartsWith("Assets/", StringComparison.Ordinal) && Directory.Exists(folder) && Path.GetFileName(folder) == "Animation Designer") return folder;

            const string standardFolder = "Assets/FImpossible Creations/Editor/Plugins - Editor - Animating/Animation Designer";
            return Directory.Exists(standardFolder) ? standardFolder : "";
        }

        void OnEnable()
        {
            titleContent = new GUIContent("AD Migration", Resources.Load<Texture>("ADPackage/AD_Logo32"));
            moduleIcon = Resources.Load<Texture>("ADPackage/AD_CustomModuleIcon");
            saveIcon = Resources.Load<Texture>("ADPackage/AD_Logo128");

            Scan();
        }

        void AddMove(FindingKind kind, string source, string folder)
        {
            string legacyFolder = legacyRoot + "/ADesigner Saves Directory/";
            string relative = source.StartsWith(legacyFolder, StringComparison.Ordinal) ? source.Substring(legacyFolder.Length) : Path.GetFileName(source);
            string target = Destination + "/" + (kind == FindingKind.UserCopy && !relative.StartsWith("Custom Module Setups/", StringComparison.Ordinal) ? folder : "") + relative;

            if (source.Equals(target, StringComparison.OrdinalIgnoreCase)) return;

            string stem = target.Substring(0, target.Length - Path.GetExtension(target).Length);
            int suffix = 1;

            while (File.Exists(target) || !targets.Add(target)) target = stem + " " + suffix++ + Path.GetExtension(source);

            findings.Add((kind, source, target, AssetDatabase.LoadMainAssetAtPath(source), null));
        }

        void Scan()
        {
            blockingReference = null;

            try
            {
                ScanProject();
            }
            catch (Exception error)
            {
                findings.Clear();
                scanError = "Could not scan the legacy design files. " + ErrorDetails(error);
            }
        }

        static string ErrorDetails(Exception error) => error.GetType().Name + " (0x" + error.HResult.ToString("X8") + ").";

        void ScanProject()
        {
            findings.Clear();
            targets.Clear();
            replacements.Clear();
            retiredModuleScripts.Clear();
            scanError = null;
            legacyRoot = FindLegacyRoot();

            if (string.IsNullOrEmpty(legacyRoot)) return;

            TextAsset manifest = AssetDatabase.LoadAssetAtPath<TextAsset>(PackageEditor + "Internal/Utilities/ADLegacyModuleMap.json");
            Catalog catalog = manifest ? JsonUtility.FromJson<Catalog>(manifest.text) : null;

            if (catalog == null || catalog.modules == null)
            {
                scanError = "Module mapping could not be loaded.";
                return;
            }

            replacements[LegacySaveGuid] = AssetDatabase.AssetPathToGUID(PackageEditor + "Designer Setup/AnimationDesignerSave.cs");

            foreach (string guid in AssetDatabase.FindAssets("t:AnimationDesignerSave", new string[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                if (path.StartsWith(Destination + "/", StringComparison.Ordinal)) continue;

                foreach (string dependency in AssetDatabase.GetDependencies(path, false))
                {
                    if (AssetDatabase.AssetPathToGUID(dependency) == LegacySaveGuid) AddMove(FindingKind.Character, path, "");
                }
            }

            var known = new HashSet<string>();

            foreach (Module module in catalog.modules)
            {
                string target = AssetDatabase.GUIDToAssetPath(module.replacement);
                var packageModule = AssetDatabase.LoadAssetAtPath<ADCustomModuleBase>(target);
                string packageScript = "";

                if (packageModule && !string.IsNullOrEmpty(module.legacyScript))
                {
                    var script = MonoScript.FromScriptableObject(packageModule);
                    packageScript = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(script));

                    replacements[module.legacyScript] = packageScript;
                }

                string path = AssetDatabase.GUIDToAssetPath(module.legacy);

                if (!path.StartsWith("Assets/", StringComparison.Ordinal) || !File.Exists(path)) continue;

                known.Add(path);
                bool available = packageModule;
                bool matches = HasBaseline(path, module.baseline, packageScript, module.legacyScript);

                if (matches && available)
                {
                    replacements[module.legacy] = module.replacement;
                    findings.Add((FindingKind.BuiltIn, path, target, AssetDatabase.LoadMainAssetAtPath(path), AssetDatabase.LoadMainAssetAtPath(target)));
                }
                else if (!path.StartsWith(Destination + "/", StringComparison.Ordinal))
                {
                    AddMove(FindingKind.UserCopy, path, "Custom Module Setups/");
                }
            }

            if (catalog.retiredModules != null)
            {
                foreach (Module module in catalog.retiredModules)
                {
                    string script = AssetDatabase.GUIDToAssetPath(module.legacyScript);

                    if (string.IsNullOrEmpty(script)) continue;

                    string path = AssetDatabase.GUIDToAssetPath(module.legacy);

                    if (!path.StartsWith(legacyRoot + "/", StringComparison.Ordinal) && !path.StartsWith(Destination + "/", StringComparison.Ordinal)) continue;
                    if (!File.Exists(path) || !HasBaseline(path, module.baseline, "", module.legacyScript)) continue;

                    known.Add(path);
                    retiredModuleScripts.Add(path, script);
                    findings.Add((FindingKind.RetiredModule, path, "", AssetDatabase.LoadMainAssetAtPath(path), null));
                }
            }

            string directory = legacyRoot + "/ADesigner Saves Directory/Custom Module Setups";

            if (AssetDatabase.IsValidFolder(directory))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:ScriptableObject", new string[] { directory }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!known.Contains(path)) AddMove(FindingKind.UserCopy, path, "Custom Module Setups/");
                }
            }

            ScanScriptIcons();

            // Previous migrations may have moved the save without replacing wrapped YAML references
            var candidates = new HashSet<string>(AssetDatabase.FindAssets("t:AnimationDesignerSave", new[] { "Assets" }));

            if (AssetDatabase.IsValidFolder(Destination)) candidates.UnionWith(AssetDatabase.FindAssets("t:ScriptableObject", new[] { Destination }));

            var listed = new HashSet<string>();

            foreach (var finding in findings)
            {
                if (finding.Kind == FindingKind.BuiltIn && finding.Source.StartsWith(Destination + "/", StringComparison.Ordinal)) continue;

                listed.Add(finding.Source);
            }

            foreach (string guid in candidates)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (listed.Contains(path)) continue;

                foreach (string dependency in AssetDatabase.GetDependencies(path, false))
                {
                    string oldGuid = AssetDatabase.AssetPathToGUID(dependency);
                    if (!replacements.TryGetValue(oldGuid, out string targetGuid) || oldGuid == targetGuid) continue;

                    findings.Add((FindingKind.RepairReferences, path, path, AssetDatabase.LoadMainAssetAtPath(path), null));
                    break;
                }
            }
        }

        void ScanScriptIcons()
        {
            var icons = new Dictionary<Texture2D, Texture2D>();

            AddIconReplacement(icons, "8d254d2db4749c34cb4ee39e798d62b1", "AD_CustomModuleIcon");
            AddIconReplacement(icons, "2be10e157cbddff4ea64d7cee831376d", "AD_ModuleIcon");
            AddIconReplacement(icons, "11c1e2d444bbe274194a22558cb52695", "AD_Logo128");

            if (icons.Count == 0) return;

            foreach (string guid in AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as MonoImporter;

                if (!importer) continue;

                Texture2D current = importer.GetIcon();
                if (!current || !icons.TryGetValue(current, out Texture2D replacement)) continue;

                findings.Add((FindingKind.ScriptIcon, path, AssetDatabase.GetAssetPath(replacement), AssetDatabase.LoadAssetAtPath<MonoScript>(path), replacement));
            }
        }

        static void AddIconReplacement(Dictionary<Texture2D, Texture2D> icons, string legacyGuid, string packageIcon)
        {
            string path = AssetDatabase.GUIDToAssetPath(legacyGuid);
            if (!path.StartsWith("Assets/", StringComparison.Ordinal)) return;

            Texture2D original = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Texture2D replacement = AssetDatabase.LoadAssetAtPath<Texture2D>(PackageEditor + "Graphics/Resources/ADPackage/" + packageIcon + ".png");

            if (original && replacement) icons[original] = replacement;
        }

        static bool HasBaseline(string path, string expected, string packageScript, string legacyScript)
        {
            byte[] data = File.ReadAllBytes(path);
            if (data.Length < 5 || data[0] != '%') return false;

            string yaml = Encoding.UTF8.GetString(data).Replace("\r\n", "\n");
            if (!string.IsNullOrEmpty(packageScript)) yaml = yaml.Replace("m_Script: {fileID: 11500000, guid: " + packageScript, "m_Script: {fileID: 11500000, guid: " + legacyScript);

            byte[] normalized = Encoding.UTF8.GetBytes(yaml);
            using (SHA256 hash = SHA256.Create())
            {
                string actual = BitConverter.ToString(hash.ComputeHash(normalized)).Replace("-", "");
                return string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase);
            }
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);

            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, Path.GetFileName(path)))) throw new IOException("Could not create " + path);
        }

        void Migrate()
        {
            if (scanError != null) return;

            result = null;
            migrationFailed = true;
            int moved = 0;
            int updated = 0;
            string operation = "prepare the migration";
            string source = "";
            string backup = "";
            bool restoreSource = false;
            var reference = new Regex(@"(\{\s*fileID:\s*-?\d+,\s*guid:\s*)([a-f0-9]{32})(,\s*type:\s*\d+\s*\})");

            try
            {
                foreach (var finding in findings)
                {
                    if (!RequiresMigration(finding.Kind)) continue;

                    source = finding.Source;

                    if (finding.Kind == FindingKind.ScriptIcon)
                    {
                        operation = "update the script icon for " + source;
                        var importer = AssetImporter.GetAtPath(source) as MonoImporter;
                        if (!importer || !finding.TargetAsset) throw new IOException();

                        importer.SetIcon((Texture2D)finding.TargetAsset);
                        importer.SaveAndReimport();
                        updated++;
                        continue;
                    }

                    operation = "read " + source;

                    if (finding.SourceAsset) AssetDatabase.SaveAssetIfDirty(finding.SourceAsset);

                    string yaml = File.ReadAllText(source);

                    if (!yaml.StartsWith("%YAML", StringComparison.Ordinal))
                    {
                        result = "Migration stopped after moving " + moved + " assets. Save this asset in Unity text serialization format first: " + source;
                        break;
                    }

                    string migrated = reference.Replace(yaml, match => replacements.TryGetValue(match.Groups[2].Value, out string guid) ? match.Groups[1].Value + guid + match.Groups[3].Value : match.Value);
                    operation = "prepare the destination for " + finding.Target;
                    EnsureFolder(Path.GetDirectoryName(finding.Target).Replace('\\', '/'));

                    if (migrated != yaml)
                    {
                        operation = "back up " + source;
                        backup = FileUtil.GetUniqueTempPathInProject();
                        File.Copy(source, backup);

                        operation = "update references in " + source;
                        restoreSource = true;
                        File.WriteAllText(source, migrated, new UTF8Encoding(false));
                    }

                    if (finding.Kind != FindingKind.RepairReferences)
                    {
                        operation = "move " + source + " to " + finding.Target;
                        if (!string.IsNullOrEmpty(AssetDatabase.MoveAsset(source, finding.Target))) throw new IOException();

                        restoreSource = false;
                        moved++;
                    }

                    if (migrated != yaml) updated++;

                    operation = "import " + finding.Target;
                    AssetDatabase.ImportAsset(finding.Target, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                    restoreSource = false;

                    if (backup.Length > 0)
                    {
                        operation = "remove the temporary backup " + backup;
                        File.Delete(backup);
                        backup = "";
                    }
                }

                if (result == null)
                {
                    migrationFailed = false;
                    result = "Assets moved: " + moved + ". Files with updated references: " + updated + ".";
                }
            }
            catch (Exception error)
            {
                result = "Migration stopped after moving " + moved + " assets. Could not " + operation + ". " + ErrorDetails(error);

                if (restoreSource)
                {
                    try
                    {
                        if (!File.Exists(source)) throw new FileNotFoundException();

                        File.Copy(backup, source, true);
                        AssetDatabase.ImportAsset(source, ImportAssetOptions.ForceUpdate);
                        File.Delete(backup);
                        backup = "";
                    }
                    catch (Exception restoreError)
                    {
                        result += " Could not restore the original file. " + ErrorDetails(restoreError);
                    }
                }

                if (File.Exists(backup)) result += " Original backup: " + Path.GetFullPath(backup);
            }

            Scan();
        }

        bool ReadyForLegacyRemoval()
        {
            if (scanError != null || string.IsNullOrEmpty(legacyRoot)) return false;

            if (migrationFailed) return false;

            return !findings.Exists(item => RequiresMigration(item.Kind));
        }

        static bool RequiresMigration(FindingKind kind) => kind != FindingKind.BuiltIn && kind != FindingKind.RetiredModule;

        void RemoveLegacyCore(bool ignoreReferences)
        {
            result = null;
            Scan();

            if (!ReadyForLegacyRemoval()) return;

            string root = legacyRoot;
            string folderPrefix = root + "/";
            var retiredOutsideLegacy = new HashSet<string>(StringComparer.Ordinal);

            foreach (var module in retiredModuleScripts)
            {
                if (module.Key.StartsWith(folderPrefix, StringComparison.Ordinal)) continue;
                if (module.Value.StartsWith(folderPrefix, StringComparison.Ordinal)) retiredOutsideLegacy.Add(module.Key);
            }

            try
            {
                blockingReference = FindLegacyReference(root, retiredOutsideLegacy);

                if (blockingReference != null && !ignoreReferences) return;

                string message = "Move this entire folder and everything still inside it to the trash, including modified scripts and custom files?\n\n" + root;

                if (retiredOutsideLegacy.Count > 0) message += "\n\nThese unchanged legacy module setups will also be moved to the trash:\n" + string.Join("\n", retiredOutsideLegacy);

                if (blockingReference != null) message += "\n\n" + blockingReference + "\nContinuing will break any remaining references to the removed assets.";

                string confirmLabel = blockingReference == null ? "Move Folder to Trash" : "Move to Trash Anyway";

                if (!EditorUtility.DisplayDialog("Remove Legacy Animation Designer", message, confirmLabel, "Cancel")) return;

                TrashLegacyFolder(root, retiredOutsideLegacy);

                result = "Legacy Animation Designer folder moved to the trash.";
            }
            catch (Exception error)
            {
                result = "Could not remove the legacy installation. " + error.Message;
            }

            Scan();
        }

        static string FindLegacyReference(string root, HashSet<string> retiredOutsideLegacy)
        {
            string folderPrefix = root + "/";

            bool WillBeRemoved(string path) => path == root || path.StartsWith(folderPrefix, StringComparison.Ordinal) || retiredOutsideLegacy.Contains(path);

            string[] retainedAssets = AssetDatabase.GetAllAssetPaths().Where(path =>
                (path.StartsWith("Assets/", StringComparison.Ordinal) || path.StartsWith("Packages/", StringComparison.Ordinal))
                && !WillBeRemoved(path) && !AssetDatabase.IsValidFolder(path)).ToArray();

            if (!AssetDatabase.GetDependencies(retainedAssets, false).Any(WillBeRemoved)) return null;

            foreach (string asset in retainedAssets)
            {
                foreach (string dependency in AssetDatabase.GetDependencies(asset, false))
                {
                    if (WillBeRemoved(dependency)) return asset + " still references " + dependency + ".";
                }
            }

            return null;
        }

        static void TrashLegacyFolder(string root, HashSet<string> retiredOutsideLegacy)
        {
            string absoluteRoot = Path.GetFullPath(root);
            string assets = Path.GetFullPath(Application.dataPath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string destinationPath = Path.GetFullPath(Destination);

            if (!absoluteRoot.StartsWith(assets, StringComparison.OrdinalIgnoreCase)) throw new IOException("Folder is outside Assets: " + root);
            if (Path.GetFileName(root) != "Animation Designer") throw new IOException("Unexpected legacy folder: " + root);
            if (destinationPath.StartsWith(absoluteRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new IOException("The migration destination is inside " + root);

            for (var parent = new DirectoryInfo(absoluteRoot); parent != null && parent.FullName.StartsWith(assets, StringComparison.OrdinalIgnoreCase); parent = parent.Parent)
            {
                if ((parent.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("Folder is linked: " + parent.FullName);
            }

            CheckForLinkedFiles(new DirectoryInfo(absoluteRoot));

            foreach (string path in retiredOutsideLegacy)
            {
                if (!AssetDatabase.MoveAssetToTrash(path)) throw new IOException("Could not move to trash: " + path);
            }

            if (!AssetDatabase.MoveAssetToTrash(root)) throw new IOException("Could not move to trash: " + root);
        }

        static void CheckForLinkedFiles(DirectoryInfo folder)
        {
            foreach (FileSystemInfo entry in folder.EnumerateFileSystemInfos())
            {
                if ((entry.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("Folder contains a linked file or directory: " + entry.FullName);
                if (entry is DirectoryInfo directory) CheckForLinkedFiles(directory);
            }
        }

        static void DrawAssetReference(UnityEngine.Object asset, string path)
        {
            EditorGUILayout.ObjectField(asset, asset ? asset.GetType() : typeof(UnityEngine.Object), false, GUILayout.Width(225f));
            GUI.Label(GUILayoutUtility.GetLastRect(), new GUIContent("", path), GUIStyle.none);
        }

        void OnGUI()
        {
            EditorGUILayout.LabelField("Animation Designer: Migration to new directory", ADGUIResources.HeaderStyle);

            GUILayout.Space(2);
            EditorGUILayout.HelpBox("Animation Designer V2.0 is using a new directory path for design files. This window will help you move your data to the new location.", MessageType.Info);

            GUILayout.Space(3);
            if (GUILayout.Button(new GUIContent("Scan Project", ADGUIResources.Tex_Refresh), GUILayout.Height(22))) Scan();
            GUILayout.Space(3);

            Color previousColor = GUI.backgroundColor;
            bool previousEnabled = GUI.enabled;

            GUI.backgroundColor = new Color(0.55f, 1f, 0.55f);
            GUI.enabled = previousEnabled && scanError == null && (migrationFailed || findings.Exists(item => RequiresMigration(item.Kind)));
            bool migrate = GUILayout.Button("Migrate to <b>" + DestinationLabel + "</b>", ADGUIResources.ButtonStyleR, GUILayout.Height(26f));
            GUI.enabled = previousEnabled;
            GUI.backgroundColor = previousColor;

            if (migrate)
            {
                Scan();
                Migrate();
            }

            if (ReadyForLegacyRemoval())
            {
                if (GUILayout.Button("Remove Legacy Animation Designer", ADGUIResources.ButtonStyle, GUILayout.Height(26f))) RemoveLegacyCore(ignoreReferences: false);

                if (blockingReference != null)
                {
                    EditorGUILayout.HelpBox(blockingReference, MessageType.Warning);

                    if (GUILayout.Button("Remove Legacy Anyway", ADGUIResources.ButtonStyle, GUILayout.Height(26f))) RemoveLegacyCore(ignoreReferences: true);
                }
            }

            if (!string.IsNullOrEmpty(result)) EditorGUILayout.HelpBox(result, MessageType.Info);

            if (string.IsNullOrEmpty(legacyRoot)) EditorGUILayout.HelpBox("Not found any legacy animation designer files", MessageType.Info);
            
            if (scanError != null) 
                EditorGUILayout.HelpBox(scanError, MessageType.Warning);
            else
            {
                if ( findings.Count > 0)
                    EditorGUILayout.LabelField("List of detected files to move:", EditorStyles.centeredGreyMiniLabel);
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);

            GUIStyle labelStyle = EditorStyles.label;
            Color labelColor = labelStyle.normal.textColor;

            if (targetPathStyle == null || targetPathStyle.normal.textColor != labelColor)
            {
                targetPathStyle = new GUIStyle(labelStyle) { richText = true };
                targetPathStyle.hover.textColor = labelColor;
                targetPathStyle.active.textColor = labelColor;
                targetPathStyle.focused.textColor = labelColor;
            }

            bool readyToRemove = ReadyForLegacyRemoval();

            foreach (var finding in findings)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(finding.Kind == FindingKind.Character ? saveIcon : moduleIcon, GUILayout.Width(18f), GUILayout.Height(18f));

                if (finding.Kind == FindingKind.BuiltIn) GUILayout.Label(readyToRemove && finding.Source.StartsWith(legacyRoot + "/", StringComparison.Ordinal) ? "To Remove:" : "Old:", labelStyle, GUILayout.ExpandWidth(false));
                if (finding.Kind == FindingKind.RetiredModule) GUILayout.Label("Retired module setup:", labelStyle, GUILayout.ExpandWidth(false));
                if (finding.Kind == FindingKind.UserCopy) GUILayout.Label("User Copy:", labelStyle, GUILayout.ExpandWidth(false));

                DrawAssetReference(finding.SourceAsset, finding.Source);

                if (finding.Kind == FindingKind.BuiltIn)
                {
                    GUILayout.Label("New:", labelStyle, GUILayout.ExpandWidth(false));
                    DrawAssetReference(finding.TargetAsset, finding.Target);
                }
                else if (finding.Kind == FindingKind.ScriptIcon)
                {
                    GUILayout.Label("New icon:", labelStyle, GUILayout.ExpandWidth(false));
                    DrawAssetReference(finding.TargetAsset, finding.Target);
                }
                else if (finding.Kind == FindingKind.RepairReferences)
                {
                    GUILayout.Label("Replace legacy references in place", labelStyle, GUILayout.ExpandWidth(false));
                }
                else if (finding.Kind != FindingKind.RetiredModule)
                {
                    string label = "Target new path: <b>" + DestinationLabel + "</b>" + finding.Target.Substring(Destination.Length);

                    if (GUILayout.Button(new GUIContent(label, finding.Target), targetPathStyle, GUILayout.ExpandWidth(false)))
                    {
                        string directory = Path.GetDirectoryName(finding.Target).Replace('\\', '/');
                        try
                        {
                            EnsureFolder(directory);
                            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<DefaultAsset>(directory));
                        }
                        catch (Exception error)
                        {
                            result = "Could not open the destination folder " + directory + ". " + ErrorDetails(error);
                        }
                    }

                    EditorGUIUtility.AddCursorRect(GUILayoutUtility.GetLastRect(), MouseCursor.Link);
                }

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }
    }

}
