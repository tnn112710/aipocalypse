using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEditor.Animations;
#if FIMSPACE_UNITY_FBX_EXPORTER
using UnityEditor.Formats.Fbx.Exporter;
#endif

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow : EditorWindow
    {

        /// <summary>
        /// Bakes the current Animation Designer result and exports it together with a clean copy of FBXExportReference.
        /// Only the newly baked clip is written as an animation take in the resulting FBX.
        /// </summary>
        public void ExportToFBX(string path) => ExportNewFBX(path);

        bool ExportNewFBX(string path, List<AnimationClip> folderClips = null)
        {
            if( S == null || S.FBXExportReference == null )
            {
                EditorUtility.DisplayDialog( "FBX Export", "Assign an FBX Base before exporting.", "Ok" );
                return false;
            }

            string referencePath = AssetDatabase.GetAssetPath( S.FBXExportReference );
            ModelImporter referenceImporter = AssetImporter.GetAtPath( referencePath ) as ModelImporter;

            if( referenceImporter == null )
            {
                EditorUtility.DisplayDialog( "FBX Export", "FBX Base must reference an imported model (FBX) asset.", "Ok" );
                return false;
            }

            if( string.IsNullOrWhiteSpace( path ) ) return false;

            if( Path.GetExtension( path ).Equals( ".fbx", StringComparison.OrdinalIgnoreCase ) == false )
                path = Path.ChangeExtension( path, "fbx" );

            string normalizedOutputPath = path.Replace( '\\', '/' );
            string normalizedReferencePath = referencePath.Replace( '\\', '/' );

            if( string.Equals( normalizedOutputPath, normalizedReferencePath, StringComparison.OrdinalIgnoreCase ) )
            {
                EditorUtility.DisplayDialog( "FBX Export", "Choose a new FBX file. The FBX Base cannot be overwritten.", "Ok" );
                return false;
            }

            var temporaryClipPaths = new List<string>();
            var takes = new List<AnimationClip>();
            var generated = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
            string temporaryControllerPath = AssetDatabase.GenerateUniqueAssetPath( "Assets/AnimationDesigner_FBXExport_Temp.controller" );
            
            GameObject modelCopy = null;

            float preOptim = S.Export_OptimizeCurves;

            try
            {

                LatestSaved = null;
                S.Export_OptimizeCurves = 0f; // When saving in fbx we want full baked clip since unity fbx importer will again optimize the clip curves
                BakeFBXTakes(folderClips, folderClips == null ? Path.GetFileNameWithoutExtension(path) : null, takes, generated, temporaryClipPaths);
                S.Export_OptimizeCurves = preOptim;

                modelCopy = PrefabUtility.InstantiatePrefab( S.FBXExportReference ) as GameObject;
                if( modelCopy == null ) modelCopy = Instantiate( S.FBXExportReference );
                if( modelCopy == null ) throw new InvalidOperationException( "Could not create a copy of the FBX Base." );

                modelCopy.name = S.FBXExportReference.name;
                modelCopy.hideFlags = HideFlags.HideAndDontSave;

                Animation[] legacyAnimations = modelCopy.GetComponentsInChildren<Animation>( true );
                for( int i = 0; i < legacyAnimations.Length; i++ ) DestroyImmediate( legacyAnimations[i] );

                Animator[] animators = modelCopy.GetComponentsInChildren<Animator>( true );
                for( int i = 0; i < animators.Length; i++ ) animators[i].runtimeAnimatorController = null;

                Animator targetAnimator = modelCopy.GetComponent<Animator>();
                if( targetAnimator == null ) targetAnimator = modelCopy.AddComponent<Animator>();
                AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath( temporaryControllerPath );

                foreach (var take in takes)
                {
                    BakeFBXAnimationCurves(take, modelCopy.transform);
                    controller.AddMotion(take);
                }

                targetAnimator.runtimeAnimatorController = controller;

                FBXExportOperationsStart( path, modelCopy );

                AssetDatabase.Refresh();
                AssetDatabase.ImportAsset( path, ImportAssetOptions.ForceUpdate );

                ModelImporter exportedImporter = AssetImporter.GetAtPath( path ) as ModelImporter;
                if( exportedImporter == null ) throw new InvalidOperationException( "Unity could not access the exported FBX importer." );

                ModelImporterClipAnimation[] exportedClips = exportedImporter.defaultClipAnimations;
                EditorUtility.CopySerialized( referenceImporter, exportedImporter );

                foreach (var settings in exportedClips)
                {
                    if (generated.TryGetValue(settings.name, out AnimationClip take)) CopyClipImportSettings(take, settings);
                }

                exportedImporter.importAnimation = true;
                exportedImporter.clipAnimations = exportedClips;
                exportedImporter.SaveAndReimport();

                UnityEngine.Object exportedFbx = AssetDatabase.LoadMainAssetAtPath( path );
                if( exportedFbx == null ) throw new InvalidOperationException( "The FBX was written, but Unity could not import it from: " + path );

                LatestSaved = null;
                var imported = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                string lastTakeName = takes[takes.Count - 1].name;

                foreach (var asset in AssetDatabase.LoadAllAssetRepresentationsAtPath(path))
                {
                    if (!(asset is AnimationClip take) || !generated.ContainsKey(take.name)) continue;

                    imported.Add(take.name);
                    if (string.Equals(take.name, lastTakeName, StringComparison.OrdinalIgnoreCase)) LatestSaved = take;
                }

                if (imported.Count != generated.Count) throw new InvalidOperationException("Unity imported " + imported.Count + " of " + generated.Count + " exported takes.");

                if (folderClips == null)
                {
                    Selection.activeObject = exportedFbx;
                    EditorGUIUtility.PingObject(exportedFbx);
                }

                UnityEngine.Debug.Log( "[Animation Designer] Exported FBX with animation: " + path );

                return LatestSaved != null;
            }
            catch( Exception exc )
            {
                UnityEngine.Debug.LogError( "[Animation Designer] FBX export failed." );
                UnityEngine.Debug.LogException( exc );

                EditorUtility.DisplayDialog( "FBX Export Failed", exc.Message, "Ok" );

                return false;
            }
            finally
            {
                if( modelCopy != null ) DestroyImmediate( modelCopy );
                AssetDatabase.DeleteAsset( temporaryControllerPath );
                foreach (string clipPath in temporaryClipPaths) AssetDatabase.DeleteAsset(clipPath);
                EditorUtility.ClearProgressBar();
                S.Export_OptimizeCurves = preOptim;
            }
        }

        void BakeFBXTakes(List<AnimationClip> folderClips, string singleTakeName, List<AnimationClip> takes, Dictionary<string, AnimationClip> generated, List<string> temporaryClipPaths, HashSet<string> disabledRootMotionTakes = null)
        {
            AnimationClip selectedClip = TargetClip;
            int selectedVariant = SelectedSetupHash;

            foreach (var source in folderClips ?? new List<AnimationClip> { TargetClip })
            {
                if (folderClips != null)
                {
                    TargetClip = source;
                    OnClipSwitch();
                    if (source == selectedClip) SelectedSetupHash = selectedVariant;

                    OnTargetAnimationClipChange();
                }

                string baseName = singleTakeName ?? GetFBXExportClipName();
                string name = baseName;
                int suffix = 2;

                while (generated.ContainsKey(name)) name = baseName + " (" + suffix++ + ")";

                string clipPath = AssetDatabase.GenerateUniqueAssetPath("Assets/AnimationDesigner_FBX_Temp.anim");
                temporaryClipPaths.Add(clipPath);

                BakeClipForFBX(clipPath);
                var baked = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);

                if (!baked) throw new InvalidOperationException("Could not bake " + name);

                baked.name = name;
                EditorUtility.SetDirty(baked);
                if (disabledRootMotionTakes != null && _anim_MainSet.Export_DisableRootMotionExport) disabledRootMotionTakes.Add(name);

                generated.Add(name, baked);
                takes.Add(baked);
            }
        }

        public static string SaveFBXPopup()
        {
            string lastPath = "Assets";

            if( (ExportOwner ? ExportOwner : DrawingWindow) != null && (ExportOwner ? ExportOwner : DrawingWindow).S != null && (ExportOwner ? ExportOwner : DrawingWindow).S.FBXExportReference != null )
            {
                string referencePath = AssetDatabase.GetAssetPath( (ExportOwner ? ExportOwner : DrawingWindow).S.FBXExportReference );
                string referenceDirectory = Path.GetDirectoryName( referencePath );
                if( string.IsNullOrWhiteSpace( referenceDirectory ) == false ) lastPath = referenceDirectory;
            }

            string fileName = "Animation Designer Export";
            if( (ExportOwner ? ExportOwner : DrawingWindow) != null && (ExportOwner ? ExportOwner : DrawingWindow).TargetClip != null ) fileName = (ExportOwner ? ExportOwner : DrawingWindow).TargetClip.name + " - Modified";
            if( (ExportOwner ? ExportOwner : DrawingWindow) != null && (ExportOwner ? ExportOwner : DrawingWindow)._anim_MainSet != null && string.IsNullOrWhiteSpace( (ExportOwner ? ExportOwner : DrawingWindow)._anim_MainSet.AlternativeName ) == false ) fileName = ( (ExportOwner ? ExportOwner : DrawingWindow)._anim_MainSet.AlternativeUsePrefix ? "Anim - " : "" ) + (ExportOwner ? ExportOwner : DrawingWindow)._anim_MainSet.AlternativeName;

            return EditorUtility.SaveFilePanelInProject( "Choose path to save animated FBX file", fileName, "fbx", "New Animated FBX Name", lastPath );
        }

        /// <summary>
        /// Rebuilds an existing FBX with its current imported clips and the newly baked Animation Designer clip. 
        /// A take with the same name is replaced.
        /// The existing meta file is kept, preserving references and import settings.
        /// </summary>
        public void InjectClipToFBX(string path) => InjectClipsToFBX(path, null);

        bool InjectClipsToFBX(string path, List<AnimationClip> folderClips)
        {
            if( string.IsNullOrWhiteSpace( path ) ) return false;

            path = path.Replace( '\\', '/' );

            if( path.StartsWith( "Assets/", StringComparison.OrdinalIgnoreCase ) == false || Path.GetExtension( path ).Equals( ".fbx", StringComparison.OrdinalIgnoreCase ) == false )
            {
                EditorUtility.DisplayDialog( "FBX Clip Injection", "Choose an FBX file located inside this project's Assets folder.", "Ok" );
                return false;
            }

            ModelImporter targetImporter = AssetImporter.GetAtPath( path ) as ModelImporter;
            GameObject targetModel = AssetDatabase.LoadAssetAtPath<GameObject>( path );

            if( targetImporter == null || targetModel == null )
            {
                EditorUtility.DisplayDialog( "FBX Clip Injection", "The selected file is not a valid imported FBX model.", "Ok" );
                return false;
            }

            string temporaryControllerPath = AssetDatabase.GenerateUniqueAssetPath( "Assets/AnimationDesigner_FBXInject_Temp.controller" );
            string temporaryFbxPath = Path.Combine( Path.GetTempPath(), "AnimationDesigner_FBXInject_" + Guid.NewGuid().ToString( "N" ) + ".fbx" );
            string backupFbxPath = Path.Combine( Path.GetTempPath(), "AnimationDesigner_FBXInject_Backup_" + Guid.NewGuid().ToString( "N" ) + ".fbx" );
            string absoluteTargetPath = Path.GetFullPath( path );
            string absoluteMetaPath = absoluteTargetPath + ".meta";
            string backupMetaPath = backupFbxPath + ".meta";

            GameObject modelCopy = null;

            bool targetReplacementStarted = false;
            float preOptim = S.Export_OptimizeCurves;

            List<string> temporaryClipPaths = new List<string>();

            ModelImporterClipAnimation[] previousClipSettings = targetImporter.clipAnimations;

            try
            {
                var generated = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
                var takes = new List<AnimationClip>();

                LatestSaved = null;
                S.Export_OptimizeCurves = 0f;

                var disabledRootMotionTakes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                BakeFBXTakes(folderClips, null, takes, generated, temporaryClipPaths, disabledRootMotionTakes);

                S.Export_OptimizeCurves = preOptim;
                List<AnimationClip> clipsToKeep = new List<AnimationClip>();

                foreach (var asset in AssetDatabase.LoadAllAssetRepresentationsAtPath(path))
                {
                    var clip = asset as AnimationClip;

                    if (!clip || clip.name.StartsWith("__preview__", StringComparison.Ordinal)) continue;
                    if (!generated.ContainsKey(clip.name)) clipsToKeep.Add(clip);
                }

                modelCopy = PrefabUtility.InstantiatePrefab( targetModel ) as GameObject;

                if( modelCopy == null ) modelCopy = Instantiate( targetModel );
                if( modelCopy == null ) throw new InvalidOperationException( "Could not create a copy of the selected FBX model." );

                modelCopy.name = targetModel.name;
                modelCopy.hideFlags = HideFlags.HideAndDontSave;



                Animation[] legacyAnimations = modelCopy.GetComponentsInChildren<Animation>( true );
                for( int i = 0; i < legacyAnimations.Length; i++ ) DestroyImmediate( legacyAnimations[i] );

                Animator[] animators = modelCopy.GetComponentsInChildren<Animator>( true );
                for( int i = 0; i < animators.Length; i++ ) animators[i].runtimeAnimatorController = null;

                Animator targetAnimator = modelCopy.GetComponent<Animator>();
                if( targetAnimator == null ) targetAnimator = modelCopy.AddComponent<Animator>();

                AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath( temporaryControllerPath );
                
                for( int i = 0; i < clipsToKeep.Count; i++ )
                {
                    AnimationClip existingCopy = Instantiate( clipsToKeep[i] );
                    string existingCopyPath = AssetDatabase.GenerateUniqueAssetPath( "Assets/AnimationDesigner_FBXInject_Existing_Temp.anim" );
                    
                    AssetDatabase.CreateAsset( existingCopy, existingCopyPath );
                    temporaryClipPaths.Add( existingCopyPath );
                    existingCopy.name = clipsToKeep[i].name;

                    EditorUtility.SetDirty( existingCopy );
                    AssetDatabase.SaveAssets();

                    BakeFBXAnimationCurves( existingCopy, modelCopy.transform );

                    controller.AddMotion( existingCopy );
                }

                foreach (var take in takes)
                {
                    BakeFBXAnimationCurves(take, modelCopy.transform);
                    controller.AddMotion(take);
                }

                targetAnimator.runtimeAnimatorController = controller;

                FBXExportOperationsEnd( temporaryFbxPath, modelCopy );

                File.Copy( absoluteTargetPath, backupFbxPath, true );
                if( File.Exists( absoluteMetaPath ) ) File.Copy( absoluteMetaPath, backupMetaPath, true );

                targetReplacementStarted = true;

                File.Copy( temporaryFbxPath, absoluteTargetPath, true );
                AssetDatabase.ImportAsset( path, ImportAssetOptions.ForceUpdate );

                ModelImporter updatedImporter = AssetImporter.GetAtPath( path ) as ModelImporter;
                if( updatedImporter == null ) throw new InvalidOperationException( "Unity could not access the updated FBX importer." );

                ModelImporterClipAnimation[] defaultClips = updatedImporter.defaultClipAnimations;

                for( int i = 0; i < defaultClips.Length; i++ )
                {
                    ModelImporterClipAnimation defaultClip = defaultClips[i];
                    ModelImporterClipAnimation previousSettings = FindClipImportSettings( previousClipSettings, defaultClip.name );

                    if( previousSettings != null )
                    {
                        CopyClipImportSettings(previousSettings, defaultClip);

                        if (disabledRootMotionTakes.Contains(defaultClip.name))
                        {
                            defaultClip.keepOriginalOrientation = true;
                            defaultClip.rotationOffset = 0f;
                        }
                    }
                    else if( generated.TryGetValue(defaultClip.name, out AnimationClip generatedClip) )
                    {
                        CopyClipImportSettings( generatedClip, defaultClip );
                    }
                }

                updatedImporter.clipAnimations = defaultClips;
                updatedImporter.SaveAndReimport();

                UnityEngine.Object updatedFbx = AssetDatabase.LoadMainAssetAtPath( path );

                if( updatedFbx == null ) throw new InvalidOperationException( "Unity could not reimport the updated FBX." );

                LatestSaved = null;
                UnityEngine.Object[] updatedAssets = AssetDatabase.LoadAllAssetRepresentationsAtPath( path );

                var imported = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                string lastTakeName = takes[takes.Count - 1].name;

                for( int i = 0; i < updatedAssets.Length; i++ )
                {
                    AnimationClip updatedClip = updatedAssets[i] as AnimationClip;

                    if( updatedClip != null && generated.ContainsKey(updatedClip.name) )
                    {
                        if (string.Equals(updatedClip.name, lastTakeName, StringComparison.OrdinalIgnoreCase)) LatestSaved = updatedClip;
                        imported.Add(updatedClip.name);
                    }
                }

                if (imported.Count != generated.Count) throw new InvalidOperationException( "The FBX was updated, but the injected animation take was not found after import." );

                targetReplacementStarted = false;

                if (folderClips == null)
                {
                    Selection.activeObject = LatestSaved;
                    EditorGUIUtility.PingObject(LatestSaved);
                }


                UnityEngine.Debug.Log("[Animation Designer] Injected " + imported.Count + " animation takes into: " + path);

                return true;
            }
            catch( Exception exc )
            {
                if( targetReplacementStarted && File.Exists( backupFbxPath ) )
                {
                    File.Copy( backupFbxPath, absoluteTargetPath, true );
                    if ( File.Exists( backupMetaPath ) ) File.Copy( backupMetaPath, absoluteMetaPath, true );
                    AssetDatabase.ImportAsset( path, ImportAssetOptions.ForceUpdate );
                }

                UnityEngine.Debug.LogError( "[Animation Designer] FBX clip injection failed." );
                UnityEngine.Debug.LogException( exc );

                EditorUtility.DisplayDialog( "FBX Clip Injection Failed", exc.Message, "Ok" );

                return false;
            }
            finally
            {
                if( modelCopy != null ) DestroyImmediate( modelCopy );

                AssetDatabase.DeleteAsset( temporaryControllerPath );

                for( int i = 0; i < temporaryClipPaths.Count; i++ )
                    AssetDatabase.DeleteAsset( temporaryClipPaths[i] );

                if( File.Exists( temporaryFbxPath ) ) File.Delete( temporaryFbxPath );
                if( File.Exists( backupFbxPath ) ) File.Delete( backupFbxPath );
                if( File.Exists( backupMetaPath ) ) File.Delete( backupMetaPath );

                EditorUtility.ClearProgressBar();

                S.Export_OptimizeCurves = preOptim;
            }
        }

        public static string SelectExistingFBXPopup()
        {
            string initialDirectory = Application.dataPath;

            if ( Selection.activeObject != null )
            {
                string selectedPath = AssetDatabase.GetAssetPath( Selection.activeObject );
                if (string.Equals(Path.GetExtension(selectedPath), ".fbx", StringComparison.OrdinalIgnoreCase)) initialDirectory = Path.GetDirectoryName( Path.GetFullPath( selectedPath ) );
            }

            string absolutePath = EditorUtility.OpenFilePanel( "Choose existing FBX model", initialDirectory, "fbx" );
            
            if ( string.IsNullOrEmpty( absolutePath ) ) return "";

            if (!AnimationDesignerSave.TryResolveExportDirectory(Path.GetDirectoryName(absolutePath), out string directory))
            {
                EditorUtility.DisplayDialog( "FBX Clip Injection", "The FBX must be located inside this project's Assets folder.", "Ok" );
                return "";
            }

            return directory + "/" + Path.GetFileName(absolutePath);
        }

        string GetFBXExportClipName() => GetExportClipName(TargetClip ? TargetClip.name + " - Modified" : "Animation Designer Export");

        void BakeClipForFBX( string path )
        {
            bool preGeneric = ForceExportGeneric;
            bool preLegacy = ExportLegacy;
            try
            {
                // Keep Humanoid body motion and muscles exactly as in the .anim export.
                // Forcing Generic here discards the Animator's movement when root motion export is disabled.
                ForceExportGeneric = !latestAnimator.IsHuman();
                ExportLegacy = false;
                if (!ExportClipAsset(path, false, false, true)) throw new OperationCanceledException("FBX animation bake cancelled.");
            }
            finally
            {
                ForceExportGeneric = preGeneric;
                ExportLegacy = preLegacy;
            }
        }

        static void BakeFBXAnimationCurves( AnimationClip clip, Transform modelRoot )
        {
            if( !clip.humanMotion )
            {
                BakeFBXRootMotionCurves( clip, modelRoot );
                return;
            }

            Animator animator = modelRoot.GetComponent<Animator>();

            if( animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman )
                throw new InvalidOperationException( "A Humanoid animation requires a valid Humanoid Avatar on the target FBX." );

            // RootT/RootQ describe the Humanoid body, not an ordinary Transform.
            // Let Unity retarget the complete pose to the target Avatar, including root motion, then give the FBX Exporter the resulting local Transform curves.
            Transform[] transforms = modelRoot.GetComponentsInChildren<Transform>( true );
            Vector3[] positions = new Vector3[transforms.Length];
            Quaternion[] rotations = new Quaternion[transforms.Length];
            Vector3[] scales = new Vector3[transforms.Length];

            string[] properties = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z",
                "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w",
                "m_LocalScale.x", "m_LocalScale.y", "m_LocalScale.z" };

            AnimationCurve[] curves = new AnimationCurve[transforms.Length * properties.Length];

            EditorCurveBinding[] bindings = new EditorCurveBinding[curves.Length];

            for( int i = 0; i < transforms.Length; i++ )
            {
                positions[i] = transforms[i].localPosition;
                rotations[i] = transforms[i].localRotation;
                scales[i] = transforms[i].localScale;

                string bonePath = AnimationUtility.CalculateTransformPath( transforms[i], modelRoot );

                for( int p = 0; p < properties.Length; p++ )
                {
                    int index = i * properties.Length + p;
                    curves[index] = new AnimationCurve();
                    bindings[index] = EditorCurveBinding.FloatCurve( bonePath, typeof( Transform ), properties[p] );
                }
            }

            void RestorePose()
            {
                for( int i = 0; i < transforms.Length; i++ )
                {
                    transforms[i].localPosition = positions[i];
                    transforms[i].localRotation = rotations[i];
                    transforms[i].localScale = scales[i];
                }
            }

            AnimationClip sampledClip = Instantiate( clip );
            sampledClip.hideFlags = HideFlags.HideAndDontSave;

            AnimationUtility.SetAnimationEvents( sampledClip, new AnimationEvent[0] );
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings( clip );

            try
            {
                float frameRate = Mathf.Max( 1f, clip.frameRate );
                int frames = Mathf.Max( 1, Mathf.CeilToInt( clip.length * frameRate ) );

                for( int frame = 0; frame <= frames; frame++ )
                {
                    float time = Mathf.Min( clip.length, frame / frameRate );
                    RestorePose();

                    sampledClip.SampleAnimation( modelRoot.gameObject, time );

                    for( int i = 0; i < transforms.Length; i++ )
                    {
                        Vector3 position = transforms[i].localPosition;
                        Quaternion rotation = transforms[i].localRotation;
                        Vector3 scale = transforms[i].localScale;

                        int index = i * properties.Length;
                        for( int axis = 0; axis < 3; axis++ ) curves[index + axis].AddKey( time, position[axis] );
                        for( int axis = 0; axis < 4; axis++ ) curves[index + 3 + axis].AddKey( time, rotation[axis] );
                        for( int axis = 0; axis < 3; axis++ ) curves[index + 7 + axis].AddKey( time, scale[axis] );
                    }
                }

                foreach( EditorCurveBinding binding in AnimationUtility.GetCurveBindings( clip ) )
                    if( binding.type == typeof( Animator ) || binding.type == typeof( Transform ) )
                        AnimationUtility.SetEditorCurve( clip, binding, null );

                AnimationUtility.SetEditorCurves( clip, bindings, curves );
                clip.EnsureQuaternionContinuity();

                // Set linear tangents after fixing quaternion signs.
                for( int i = 0; i < bindings.Length; i++ )
                {
                    curves[i] = AnimationUtility.GetEditorCurve( clip, bindings[i] );
                    SetFBXCurveTangentsLinear( curves[i] );
                }

                AnimationUtility.SetEditorCurves( clip, bindings, curves );
                AnimationUtility.SetAnimationClipSettings( clip, settings );

                EditorUtility.SetDirty( clip );
                AssetDatabase.SaveAssets();
            }
            finally
            {
                RestorePose();
                DestroyImmediate( sampledClip );
            }
        }

        // FBX Exporter 5.x writes Transform curves, but drops Animator MotionT/MotionQ bindings.
        // Put their displacement on the exported model root instead.
        // The generated .anim is temporary, so the regular .anim export stays intact.
        static void BakeFBXRootMotionCurves( AnimationClip clip, Transform modelRoot )
        {
            AnimationCurve[] motionPosition = new AnimationCurve[3];
            AnimationCurve[] motionRotation = new AnimationCurve[4];
            AnimationCurve[] basePosition = new AnimationCurve[3];
            AnimationCurve[] baseRotation = new AnimationCurve[4];

            string[] axes = { "x", "y", "z", "w" };
            bool hasMotionCurves = false;

            for( int i = 0; i < 4; i++ )
                hasMotionCurves |= ADRootMotionBakeHelper.GetEditorCurve( clip, "MotionQ." + axes[i] ) != null ||
                    ( i < 3 && ADRootMotionBakeHelper.GetEditorCurve( clip, "MotionT." + axes[i] ) != null );
            
            string motionPrefix = hasMotionCurves ? "Motion" : "Root";
            bool hasPosition = false;
            bool hasRotation = false;

            for( int i = 0; i < 3; i++ )
            {
                motionPosition[i] = ADRootMotionBakeHelper.GetEditorCurve( clip, motionPrefix + "T." + axes[i] );
                basePosition[i] = AnimationUtility.GetEditorCurve( clip, EditorCurveBinding.FloatCurve( "", typeof( Transform ), "m_LocalPosition." + axes[i] ) );
                hasPosition |= motionPosition[i] != null;
            }

            for( int i = 0; i < 4; i++ )
            {
                motionRotation[i] = ADRootMotionBakeHelper.GetEditorCurve( clip, motionPrefix + "Q." + axes[i] );
                baseRotation[i] = AnimationUtility.GetEditorCurve( clip, EditorCurveBinding.FloatCurve( "", typeof( Transform ), "m_LocalRotation." + axes[i] ) );
                hasRotation |= motionRotation[i] != null;
            }

            if( !hasPosition && !hasRotation ) return;

            float Sample( AnimationCurve curve, float time, float fallback ) { return curve == null ? fallback : curve.Evaluate( time ); }
            
            Quaternion SampleRotation( AnimationCurve[] curves, float time, Quaternion fallback )
            {
                return new Quaternion( Sample( curves[0], time, fallback.x ), Sample( curves[1], time, fallback.y ),
                    Sample( curves[2], time, fallback.z ), Sample( curves[3], time, fallback.w ) ).normalized;
            }

            Vector3 startMotionPosition = new Vector3( Sample( motionPosition[0], 0f, 0f ), Sample( motionPosition[1], 0f, 0f ), Sample( motionPosition[2], 0f, 0f ) );
            Quaternion startMotionRotation = SampleRotation( motionRotation, 0f, Quaternion.identity );
            
            AnimationCurve[] exportedPosition = { new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
            AnimationCurve[] exportedRotation = { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
            
            int frames = Mathf.Max( 1, Mathf.CeilToInt( clip.length * Mathf.Max( 1f, clip.frameRate ) ) );

            for( int frame = 0; frame <= frames; frame++ )
            {
                float time = Mathf.Min( clip.length, frame / Mathf.Max( 1f, clip.frameRate ) );

                if( hasPosition )
                {
                    Vector3 baseValue = new Vector3( Sample( basePosition[0], time, modelRoot.localPosition.x ), Sample( basePosition[1], time, modelRoot.localPosition.y ), Sample( basePosition[2], time, modelRoot.localPosition.z ) );
                    Vector3 motionValue = new Vector3( Sample( motionPosition[0], time, 0f ), Sample( motionPosition[1], time, 0f ), Sample( motionPosition[2], time, 0f ) );
                    Vector3 position = baseValue + motionValue - startMotionPosition;
                    
                    exportedPosition[0].AddKey( time, position.x );
                    exportedPosition[1].AddKey( time, position.y );
                    exportedPosition[2].AddKey( time, position.z );
                }

                if( hasRotation )
                {
                    Quaternion baseValue = SampleRotation( baseRotation, time, modelRoot.localRotation );
                    Quaternion motionValue = SampleRotation( motionRotation, time, Quaternion.identity );
                    Quaternion rotation = baseValue * ( Quaternion.Inverse( startMotionRotation ) * motionValue );
                    
                    exportedRotation[0].AddKey( time, rotation.x );
                    exportedRotation[1].AddKey( time, rotation.y );
                    exportedRotation[2].AddKey( time, rotation.z );
                    exportedRotation[3].AddKey( time, rotation.w );
                }
            }

            for( int i = 0; i < 3; i++ )
            {
                if( hasPosition )
                {
                    SetFBXCurveTangentsLinear( exportedPosition[i] );
                    AnimationUtility.SetEditorCurve( clip, EditorCurveBinding.FloatCurve( "", typeof( Transform ), "m_LocalPosition." + axes[i] ), exportedPosition[i] );
                }

                if( motionPosition[i] != null ) AnimationUtility.SetEditorCurve( clip, EditorCurveBinding.FloatCurve( "", typeof( Animator ), motionPrefix + "T." + axes[i] ), null );
            }

            for( int i = 0; i < 4; i++ )
            {
                if( hasRotation )
                {
                    SetFBXCurveTangentsLinear( exportedRotation[i] );
                    AnimationUtility.SetEditorCurve( clip, EditorCurveBinding.FloatCurve( "", typeof( Transform ), "m_LocalRotation." + axes[i] ), exportedRotation[i] );
                }

                if( motionRotation[i] != null ) AnimationUtility.SetEditorCurve( clip, EditorCurveBinding.FloatCurve( "", typeof( Animator ), motionPrefix + "Q." + axes[i] ), null );
            }

            clip.EnsureQuaternionContinuity();
            EditorUtility.SetDirty( clip );
            AssetDatabase.SaveAssets();
        }

        static void SetFBXCurveTangentsLinear( AnimationCurve curve )
        {
            for( int i = 0; i < curve.length; i++ )
            {
                AnimationUtility.SetKeyLeftTangentMode( curve, i, AnimationUtility.TangentMode.Linear );
                AnimationUtility.SetKeyRightTangentMode( curve, i, AnimationUtility.TangentMode.Linear );
            }
        }

        void FBXExportOperationsStart( string path, UnityEngine.Object modelCopy )
        {
#if FIMSPACE_UNITY_FBX_EXPORTER
            ExportModelOptions exportOptions = new ExportModelOptions
            {
                ExportFormat = ExportFormat.Binary,
                ModelAnimIncludeOption = Include.ModelAndAnim,
                ObjectPosition = ObjectPosition.LocalCentered,
                PreserveImportSettings = true
            };

            string exportedPath = ModelExporter.ExportObject(Path.GetFullPath(path), modelCopy, exportOptions);

            if (string.IsNullOrEmpty(exportedPath)) throw new InvalidOperationException("Unity FBX Exporter did not create the FBX file.");
#endif
        }

        void FBXExportOperationsEnd( string temporaryFbxPath, UnityEngine.Object modelCopy )
        {
#if FIMSPACE_UNITY_FBX_EXPORTER
            ExportModelOptions exportOptions = new ExportModelOptions
            {
                ExportFormat = ExportFormat.Binary,
                ModelAnimIncludeOption = Include.ModelAndAnim,
                ObjectPosition = ObjectPosition.LocalCentered
            };

            string exportedPath = ModelExporter.ExportObject(temporaryFbxPath, modelCopy, exportOptions);

            if (string.IsNullOrEmpty(exportedPath) || File.Exists(temporaryFbxPath) == false) throw new InvalidOperationException("Unity FBX Exporter did not create the updated FBX file.");
#endif
        }

    }
}
