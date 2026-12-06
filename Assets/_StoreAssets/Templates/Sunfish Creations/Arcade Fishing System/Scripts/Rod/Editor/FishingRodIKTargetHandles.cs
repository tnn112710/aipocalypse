using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Play Mode Move and Rotate handles for the <see cref="FishingRodIK"/> hand targets.
    /// The rod can ride on the hand a target drives (the left hand carries it while reeling), so once the IK has moved
    /// that hand the rod and its targets have moved with it, and the default Unity gizmo edits the target from that
    /// moved place. A rotation around one axis then turns the rod around several. These handles sit where the IK solver
    /// reads the target, which is exactly where the hand goes, so dragging one axis moves or turns the hand and the rod
    /// only along that axis. Edit Mode keeps the default Unity gizmo.
    /// </summary>
    [InitializeOnLoad]
    public static class FishingRodIKTargetHandles
    {
        private const string MoveUndoName = "Move IK Target";
        private const string RotateUndoName = "Rotate IK Target";

        private static bool isHidingDefaultTool;
        private static Quaternion globalHandleRotation = Quaternion.identity;

        static FishingRodIKTargetHandles()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            SceneView.duringSceneGui += OnSceneGUI;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            RestoreDefaultTool();
        }

        private static void OnSceneGUI(SceneView sceneView)
        {
            Transform target = Selection.activeTransform;
            bool isSupportedTool = Tools.current == Tool.Move || Tools.current == Tool.Rotate;
            if (!Application.isPlaying || target == null || !isSupportedTool || Selection.transforms.Length != 1)
            {
                RestoreDefaultTool();
                return;
            }

            FishingRodIK rodIK = FindOwningRod(target);
            if (rodIK == null || !rodIK.TryGetSolvePose(target, out Vector3 position, out Quaternion rotation))
            {
                RestoreDefaultTool();
                return;
            }

            HideDefaultTool();

            // A global handle has no rotation of its own, so keep the one it reports while dragging; otherwise Unity's
            // rotation handle would apply the whole drag again every frame.
            if (GUIUtility.hotControl == 0)
            {
                globalHandleRotation = Quaternion.identity;
            }

            bool isLocal = Tools.pivotRotation == PivotRotation.Local;
            Quaternion handleRotation = isLocal ? rotation : globalHandleRotation;
            Vector3 newPosition = position;
            Quaternion newRotation = rotation;

            EditorGUI.BeginChangeCheck();
            if (Tools.current == Tool.Move)
            {
                newPosition = Handles.PositionHandle(position, handleRotation);
            }
            else
            {
                Quaternion draggedRotation = Handles.RotationHandle(handleRotation, position);
                newRotation = draggedRotation * Quaternion.Inverse(handleRotation) * rotation;
                if (!isLocal)
                {
                    globalHandleRotation = draggedRotation;
                }
            }

            if (!EditorGUI.EndChangeCheck())
            {
                return;
            }

            if (!rodIK.TryGetLocalPoseFromSolvePose(target, newPosition, newRotation, out Vector3 localPosition, out Quaternion localRotation))
            {
                return;
            }

            Undo.RecordObject(target, Tools.current == Tool.Move ? MoveUndoName : RotateUndoName);
            target.localPosition = localPosition;
            target.localRotation = localRotation;
        }

        private static FishingRodIK FindOwningRod(Transform target)
        {
            foreach (FishingRodIK rodIK in Object.FindObjectsByType<FishingRodIK>(FindObjectsSortMode.None))
            {
                if (System.Array.IndexOf(rodIK.GetTargetTransforms(), target) >= 0)
                {
                    return rodIK;
                }
            }

            return null;
        }

        private static void HideDefaultTool()
        {
            if (isHidingDefaultTool)
            {
                return;
            }

            isHidingDefaultTool = true;
            Tools.hidden = true;
        }

        private static void RestoreDefaultTool()
        {
            if (!isHidingDefaultTool)
            {
                return;
            }

            isHidingDefaultTool = false;
            Tools.hidden = false;
        }
    }
}
