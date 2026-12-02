using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEditor.Animations;
#if FIMSPACE_UNITY_FBX_EXPORTER
using UnityEditor.Formats.Fbx.Exporter;
#endif

namespace FIMSpace.AnimationTools
{
    public partial class AnimationDesignerWindow : EditorWindow
    {

        /// <summary>
        /// Bakes the current Animation Designer result and exports it together with a clean copy of FBXExportReference.
        /// Only the newly baked clip is written as an animation take in the resulting FBX.
        /// </summary>
        public void ExportToFBX( string path )
        {
            if( S == null || S.FBXExportReference == null )
            {
                EditorUtility.DisplayDialog( "FBX Export", "Assign an FBX Base before exporting.", "Ok" );
                return;
            }

            string referencePath = AssetDatabase.GetAssetPath( S.FBXExportReference );
            ModelImporter referenceImporter = AssetImporter.GetAtPath( referencePath ) as ModelImporter;

            if( referenceImporter == null )
            {
                EditorUtility.DisplayDialog( "FBX Export", "FBX Base must reference an imported model (FBX) asset.", "Ok" );
                return;
            }

            if( string.IsNullOrWhiteSpace( path ) ) return;

            if( Path.GetExtension( path ).Equals( ".fbx", StringComparison.OrdinalIgnoreCase ) == false )
                path = Path.ChangeExtension( path, "fbx" );

            string normalizedOutputPath = path.Replace( '\\', '/' );
            string normalizedReferencePath = referencePath.Replace( '\\', '/' );

            if( string.Equals( normalizedOutputPath, normalizedReferencePath, StringComparison.OrdinalIgnoreCase ) )
            {
                EditorUtility.DisplayDialog( "FBX Export", "Choose a new FBX file. The FBX Base cannot be overwritten.", "Ok" );
                return;
            }

            string takeName = Path.GetFileNameWithoutExtension( path );
            string temporaryClipPath = AssetDatabase.GenerateUniqueAssetPath( "Assets/AnimationDesigner_FBXExport_Temp.anim" );
            string temporaryControllerPath = AssetDatabase.GenerateUniqueAssetPath( "Assets/AnimationDesigner_FBXExport_Temp.controller" );
            
            GameObject modelCopy = null;

            float preOptim = S.Export_OptimizeCurves;

            try
            {

                LatestSaved = null;
                S.Export_OptimizeCurves = 0f; // When saving in fbx we want full baked clip since unity fbx importer will again optimize the clip curves
                BakeClipForFBX( temporaryClipPath );
                S.Export_OptimizeCurves = preOptim;

                AnimationClip generatedClip = AssetDatabase.LoadAssetAtPath<AnimationClip>( temporaryClipPath );
                if( generatedClip == null ) throw new InvalidOperationException( "Animation Designer did not generate the temporary animation clip." );

                generatedClip.name = takeName;
                EditorUtility.SetDirty( generatedClip );
                AssetDatabase.SaveAssets();

                modelCopy = PrefabUtility.InstantiatePrefab( S.FBXExportReference ) as GameObject;
                if( modelCopy == null ) modelCopy = Instantiate( S.FBXExportReference );
                if( modelCopy == null ) throw new InvalidOperationException( "Could not create a copy of the FBX Base." );

                modelCopy.name = S.FBXExportReference.name;
                modelCopy.hideFlags = HideFlags.HideAndDontSave;

                BakeFBXAnimationCurves( generatedClip, modelCopy.transform );

                Animation[] legacyAnimations = modelCopy.GetComponentsInChildren<Animation>( true );
                for( int i = 0; i < legacyAnimations.Length; i++ ) DestroyImmediate( legacyAnimations[i] );

                Animator[] animators = modelCopy.GetComponentsInChildren<Animator>( true );
                for( int i = 0; i < animators.Length; i++ ) animators[i].runtimeAnimatorController = null;

                Animator targetAnimator = modelCopy.GetComponent<Animator>();
                if( targetAnimator == null ) targetAnimator = modelCopy.AddComponent<Animator>();
                AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath( temporaryControllerPath );
                controller.AddMotion( generatedClip );
                targetAnimator.runtimeAnimatorController = controller;

                FBXExportOperationsStart( path, modelCopy );

                AssetDatabase.Refresh();
                AssetDatabase.ImportAsset( path, ImportAssetOptions.ForceUpdate );

                ModelImporter exportedImporter = AssetImporter.GetAtPath( path ) as ModelImporter;
                if( exportedImporter == null ) throw new InvalidOperationException( "Unity could not access the exported FBX importer." );

                ModelImporterClipAnimation[] exportedClips = exportedImporter.defaultClipAnimations;
                EditorUtility.CopySerialized( referenceImporter, exportedImporter );

                for( int i = 0; i < exportedClips.Length; i++ )
                    if( string.Equals( exportedClips[i].name, takeName, StringComparison.OrdinalIgnoreCase ) )
                        CopyClipImportSettings( generatedClip, exportedClips[i] );

                exportedImporter.clipAnimations = exportedClips;
                exportedImporter.SaveAndReimport();

                UnityEngine.Object exportedFbx = AssetDatabase.LoadMainAssetAtPath( path );
                if( exportedFbx == null ) throw new InvalidOperationException( "The FBX was written, but Unity could not import it from: " + path );

                LatestSaved = null;
                UnityEngine.Object[] exportedAssets = AssetDatabase.LoadAllAssetsAtPath( path );

                for( int i = 0; i < exportedAssets.Length; i++ )
                {
                    AnimationClip exportedClip = exportedAssets[i] as AnimationClip;

                    if( exportedClip != null && exportedClip.name == takeName )
                    {
                        LatestSaved = exportedClip;
                        break;
                    }
                }

                Selection.activeObject = exportedFbx;
                EditorGUIUtility.PingObject( exportedFbx );

                UnityEngine.Debug.Log( "[Animation Designer] Exported FBX with animation: " + path );
            }
            catch( Exception exc )
            {
                UnityEngine.Debug.LogError( "[Animation Designer] FBX export failed." );
                UnityEngine.Debug.LogException( exc );

                EditorUtility.DisplayDialog( "FBX Export Failed", exc.Message, "Ok" );
            }
            finally
            {
                if( modelCopy != null ) DestroyImmediate( modelCopy );
                AssetDatabase.DeleteAsset( temporaryControllerPath );
                AssetDatabase.DeleteAsset( temporaryClipPath );
                EditorUtility.ClearProgressBar();
                S.Export_OptimizeCurves = preOptim;
            }
        }

        public static string SaveFBXPopup()
        {
            string lastPath = "Assets";

            if( Get != null && Get.S != null && Get.S.FBXExportReference != null )
            {
                string referencePath = AssetDatabase.GetAssetPath( Get.S.FBXExportReference );
                string referenceDirectory = Path.GetDirectoryName( referencePath );
                if( string.IsNullOrWhiteSpace( referenceDirectory ) == false ) lastPath = referenceDirectory;
            }

            string fileName = "Animation Designer Export";
            if( Get != null && Get.TargetClip != null ) fileName = Get.TargetClip.name + " - Modified";
            if( Get != null && Get._anim_MainSet != null && string.IsNullOrWhiteSpace( Get._anim_MainSet.AlternativeName ) == false ) fileName = ( Get._anim_MainSet.AlternativeUsePrefix ? "Anim - " : "" ) + Get._anim_MainSet.AlternativeName;

            return EditorUtility.SaveFilePanelInProject( "Choose path to save animated FBX file", fileName, "fbx", "New Animated FBX Name", lastPath );
        }

        /// <summary>
        /// Rebuilds an existing FBX with its current imported clips and the newly baked Animation Designer clip. 
        /// A take with the same name is replaced.
        /// The existing meta file is kept, preserving references and import settings.
        /// </summary>
        public void InjectClipToFBX( string path )
        {
            if( string.IsNullOrWhiteSpace( path ) ) return;

            path = path.Replace( '\\', '/' );

            if( path.StartsWith( "Assets/", StringComparison.OrdinalIgnoreCase ) == false || Path.GetExtension( path ).Equals( ".fbx", StringComparison.OrdinalIgnoreCase ) == false )
            {
                EditorUtility.DisplayDialog( "FBX Clip Injection", "Choose an FBX file located inside this project's Assets folder.", "Ok" );
                return;
            }

            ModelImporter targetImporter = AssetImporter.GetAtPath( path ) as ModelImporter;
            GameObject targetModel = AssetDatabase.LoadAssetAtPath<GameObject>( path );

            if( targetImporter == null || targetModel == null )
            {
                EditorUtility.DisplayDialog( "FBX Clip Injection", "The selected file is not a valid imported FBX model.", "Ok" );
                return;
            }

            string takeName = GetFBXExportClipName();
            string temporaryClipPath = AssetDatabase.GenerateUniqueAssetPath( "Assets/AnimationDesigner_FBXInject_Temp.anim" );
            string temporaryControllerPath = AssetDatabase.GenerateUniqueAssetPath( "Assets/AnimationDesigner_FBXInject_Temp.controller" );
            string temporaryFbxPath = Path.Combine( Path.GetTempPath(), "AnimationDesigner_FBXInject_" + Guid.NewGuid().ToString( "N" ) + ".fbx" );
            string backupFbxPath = Path.Combine( Path.GetTempPath(), "AnimationDesigner_FBXInject_Backup_" + Guid.NewGuid().ToString( "N" ) + ".fbx" );
            string absoluteTargetPath = Path.GetFullPath( path );
            string absoluteMetaPath = absoluteTargetPath + ".meta";
            string backupMetaPath = backupFbxPath + ".meta";

            GameObject modelCopy = null;

            bool targetReplacementStarted = false;
            float preOptim = S.Export_OptimizeCurves;

            List<string> temporaryExistingClipPaths = new List<string>();

            ModelImporterClipAnimation[] previousClipSettings = targetImporter.clipAnimations;

            try
            {
                List<AnimationClip> clipsToKeep = new List<AnimationClip>();

                UnityEngine.Object[] existingAssets = AssetDatabase.LoadAllAssetRepresentationsAtPath( path );

                for( int i = 0; i < existingAssets.Length; i++ )
                {
                    AnimationClip existingClip = existingAssets[i] as AnimationClip;

                    if( existingClip == null || existingClip.name.StartsWith( "__preview__", StringComparison.Ordinal ) ) continue;

                    if( string.Equals( existingClip.name, takeName, StringComparison.OrdinalIgnoreCase ) ) continue;

                    clipsToKeep.Add( existingClip );
                }

                LatestSaved = null;
                S.Export_OptimizeCurves = 0f;
                BakeClipForFBX( temporaryClipPath );
                S.Export_OptimizeCurves = preOptim;

                AnimationClip generatedClip = AssetDatabase.LoadAssetAtPath<AnimationClip>( temporaryClipPath );

                if( generatedClip == null ) throw new InvalidOperationException( "Animation Designer did not generate the temporary animation clip." );

                generatedClip.name = takeName;

                EditorUtility.SetDirty( generatedClip );
                AssetDatabase.SaveAssets();

                modelCopy = PrefabUtility.InstantiatePrefab( targetModel ) as GameObject;

                if( modelCopy == null ) modelCopy = Instantiate( targetModel );
                if( modelCopy == null ) throw new InvalidOperationException( "Could not create a copy of the selected FBX model." );

                modelCopy.name = targetModel.name;
                modelCopy.hideFlags = HideFlags.HideAndDontSave;

                BakeFBXAnimationCurves( generatedClip, modelCopy.transform );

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
                    temporaryExistingClipPaths.Add( existingCopyPath );
                    existingCopy.name = clipsToKeep[i].name;

                    EditorUtility.SetDirty( existingCopy );
                    AssetDatabase.SaveAssets();

                    BakeFBXAnimationCurves( existingCopy, modelCopy.transform );

                    controller.AddMotion( existingCopy );
                }

                controller.AddMotion( generatedClip );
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
                        CopyClipImportSettings( previousSettings, defaultClip );
                    }
                    else if( string.Equals( defaultClip.name, takeName, StringComparison.OrdinalIgnoreCase ) )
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

                for( int i = 0; i < updatedAssets.Length; i++ )
                {
                    AnimationClip updatedClip = updatedAssets[i] as AnimationClip;

                    if( updatedClip != null && string.Equals( updatedClip.name, takeName, StringComparison.OrdinalIgnoreCase ) )
                    {
                        LatestSaved = updatedClip;
                        break;
                    }
                }

                if( LatestSaved == null ) throw new InvalidOperationException( "The FBX was updated, but the injected animation take was not found after import." );

                targetReplacementStarted = false;

                Selection.activeObject = LatestSaved;
                EditorGUIUtility.PingObject( LatestSaved );
                UnityEngine.Debug.Log( "[Animation Designer] Injected animation take '" + takeName + "' into: " + path );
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
            }
            finally
            {
                if( modelCopy != null ) DestroyImmediate( modelCopy );

                AssetDatabase.DeleteAsset( temporaryControllerPath );
                AssetDatabase.DeleteAsset( temporaryClipPath );

                for( int i = 0; i < temporaryExistingClipPaths.Count; i++ )
                    AssetDatabase.DeleteAsset( temporaryExistingClipPaths[i] );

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
                if( Path.GetExtension( selectedPath ).Equals( ".fbx", StringComparison.OrdinalIgnoreCase ) ) initialDirectory = Path.GetDirectoryName( Path.GetFullPath( selectedPath ) );
            }

            string absolutePath = EditorUtility.OpenFilePanel( "Choose existing FBX model", initialDirectory, "fbx" );
            
            if ( string.IsNullOrEmpty( absolutePath ) ) return "";

            string assetPath = FileUtil.GetProjectRelativePath( absolutePath ).Replace( '\\', '/' );

            if ( assetPath.StartsWith( "Assets/", StringComparison.OrdinalIgnoreCase ) == false )
            {
                EditorUtility.DisplayDialog( "FBX Clip Injection", "The FBX must be located inside this project's Assets folder.", "Ok" );
                return "";
            }

            return assetPath;
        }

        static string GetFBXExportClipName()
        {
            string clipName = "Animation Designer Export";

            if( Get != null && Get.TargetClip != null ) clipName = Get.TargetClip.name + " - Modified";

            if( Get != null && Get._anim_MainSet != null && string.IsNullOrWhiteSpace( Get._anim_MainSet.AlternativeName ) == false )
            {
                clipName = ( Get._anim_MainSet.AlternativeUsePrefix ? "Anim - " : "" ) + Get._anim_MainSet.AlternativeName;
            }

            return clipName;
        }

        void BakeClipForFBX( string path )
        {
            bool preGeneric = _forceExportGeneric;
            bool preLegacy = _exportLegacy;
            try
            {
                // Keep Humanoid body motion and muscles exactly as in the .anim export.
                // Forcing Generic here discards the Animator's movement when root motion export is disabled.
                _forceExportGeneric = !latestAnimator.IsHuman();
                _exportLegacy = false;
                ExportToFile( path );
            }
            finally
            {
                _forceExportGeneric = preGeneric;
                _exportLegacy = preLegacy;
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
