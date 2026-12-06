using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunfishCreations.Controller.Editor
{
    /// <summary>
    /// Editor helpers shared by the grip tools: creating and fitting hand sockets with Undo, temporary item copies and
    /// writing a grip point into an item (scene object or prefab asset).
    /// </summary>
    public static class GripEditorUtility
    {
        /// <summary>Name given to grip points created by the tools.</summary>
        public const string GripPointName = "Grip Point";

        private const string ItemHolderProperty = "itemHolder";
        private const string ItemHolderLeftProperty = "itemHolderLeft";
        private const string TemporaryCopyPrefix = "[Grip Temp] ";
        private const string RefitSocketUndoName = "Refit Hand Socket";
        private const string CreateSocketUndoName = "Create Hand Socket";
        private const string CreateGripUndoName = "Create Grip Point";
        private const string SaveGripUndoName = "Save Grip";

        /// <summary>Holder of the given hand on the item manager.</summary>
        /// <param name="itemManager">Character item manager.</param>
        /// <param name="hand">Hand to read.</param>
        public static Transform GetHolder(ItemManager itemManager, EquipHand hand)
        {
            return hand == EquipHand.Left ? itemManager.ItemHolderLeft : itemManager.ItemHolder;
        }

        /// <summary>
        /// Makes the holder of the given hand a fitted <see cref="HandSocket"/>. An existing socket is refitted; a plain holder
        /// (or none) is replaced by a new socket under the hand bone. The old holder object is kept. Supports Undo.
        /// </summary>
        /// <param name="itemManager">Character item manager.</param>
        /// <param name="hand">Hand to set up.</param>
        /// <returns>The socket, or null if the character has no humanoid hand.</returns>
        public static HandSocket CreateOrRefitSocket(ItemManager itemManager, EquipHand hand)
        {
            Animator animator = itemManager.FindCharacterAnimator();
            Transform holder = GetHolder(itemManager, hand);
            HandSocket socket = holder != null ? holder.GetComponent<HandSocket>() : null;
            if (socket != null)
            {
                Undo.RecordObject(socket.transform, RefitSocketUndoName);
                socket.FitToHumanoid(animator);
                return socket;
            }

            socket = HandSocket.CreateOnHumanoid(animator, hand);
            if (socket == null)
            {
                return null;
            }

            Undo.RegisterCreatedObjectUndo(socket.gameObject, CreateSocketUndoName);
            var itemManagerObject = new SerializedObject(itemManager);
            itemManagerObject.FindProperty(hand == EquipHand.Left ? ItemHolderLeftProperty : ItemHolderProperty).objectReferenceValue = socket.transform;
            itemManagerObject.ApplyModifiedProperties();
            return socket;
        }

        /// <summary>Creates an editor-only copy of the item in the given scene. It is never saved with the scene.</summary>
        /// <param name="source">Item prefab asset or scene item.</param>
        /// <param name="scene">Scene to place the copy in.</param>
        /// <param name="namePrefix">Prefix added to the copy's name.</param>
        public static Item CreateTemporaryCopy(Item source, Scene scene, string namePrefix = TemporaryCopyPrefix)
        {
            GameObject copy = EditorUtility.IsPersistent(source)
                ? (GameObject)PrefabUtility.InstantiatePrefab(source.gameObject, scene)
                : Object.Instantiate(source.gameObject);
            if (copy.scene != scene)
            {
                SceneManager.MoveGameObjectToScene(copy, scene);
            }

            copy.transform.SetParent(null, false);
            copy.name = namePrefix + source.name;
            foreach (Transform child in copy.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.hideFlags = HideFlags.DontSave;
            }

            return copy.GetComponent<Item>();
        }

        /// <summary>Places an unparented item copy at the pose it would have when equipped in the given holder.</summary>
        /// <param name="item">Unparented item copy.</param>
        /// <param name="holder">Holder (hand socket) to place it in.</param>
        /// <param name="hand">Hand the holder belongs to.</param>
        public static void PlaceAsEquipped(Item item, Transform holder, EquipHand hand)
        {
            item.GetEquippedLocalPose(holder, hand, out Vector3 localPosition, out Quaternion localRotation, out Vector3 worldScale);
            item.transform.SetPositionAndRotation(holder.TransformPoint(localPosition), holder.rotation * localRotation);
            item.transform.localScale = worldScale;
        }

        /// <summary>Grip of the item that is used for exactly the given hands, or null.</summary>
        /// <param name="item">Item to search.</param>
        /// <param name="usedBy">Hands the grip must be used for.</param>
        public static ItemGripPoint FindGrip(Item item, GripHands usedBy)
        {
            foreach (ItemGripPoint grip in item.GetComponentsInChildren<ItemGripPoint>(true))
            {
                if (grip.UsedBy == usedBy)
                {
                    return grip;
                }
            }

            return null;
        }

        /// <summary>
        /// Computes the grip pose that makes the item copy, at its current world pose, be held exactly where it is by the
        /// socket. The grip used for exactly <paramref name="usedBy"/> is measured; a new one under the item root is assumed
        /// when there is none.
        /// </summary>
        /// <param name="itemCopy">Temporary item copy (it is modified).</param>
        /// <param name="usedBy">Hands the grip is saved for.</param>
        /// <param name="socket">Socket the copy should be held by.</param>
        /// <param name="localPosition">Grip local position under its parent.</param>
        /// <param name="localRotation">Grip local rotation under its parent.</param>
        public static void ComputeGripFromCopy(Item itemCopy, GripHands usedBy, Transform socket, out Vector3 localPosition, out Quaternion localRotation)
        {
            ItemGripPoint existingGrip = FindGrip(itemCopy, usedBy);
            Transform grip = existingGrip != null ? existingGrip.transform : new GameObject(GripPointName).transform;
            if (existingGrip == null)
            {
                grip.SetParent(itemCopy.transform, false);
            }

            grip.SetPositionAndRotation(socket.position, socket.rotation);
            localPosition = grip.localPosition;
            localRotation = grip.localRotation;
            if (existingGrip == null)
            {
                Object.DestroyImmediate(grip.gameObject);
            }
        }

        /// <summary>
        /// Writes the grip used for exactly <paramref name="usedBy"/> into the item, creating it under the item root when
        /// missing. Other grips are left untouched. Prefab assets are edited and saved directly; scene items use Undo.
        /// </summary>
        /// <param name="item">Item prefab asset or scene item.</param>
        /// <param name="usedBy">Hands the grip is saved for.</param>
        /// <param name="localPosition">Grip local position under its parent.</param>
        /// <param name="localRotation">Grip local rotation under its parent.</param>
        /// <param name="referenceCharacterSize">Size of the character the grip was saved on.</param>
        public static void WriteGrip(Item item, GripHands usedBy, Vector3 localPosition, Quaternion localRotation, float referenceCharacterSize)
        {
            if (EditorUtility.IsPersistent(item))
            {
                string assetPath = AssetDatabase.GetAssetPath(item);
                using (var scope = new PrefabUtility.EditPrefabContentsScope(assetPath))
                {
                    Item contentsItem = scope.prefabContentsRoot.GetComponentInChildren<Item>(true);
                    ApplyGrip(contentsItem, usedBy, localPosition, localRotation, referenceCharacterSize, false);
                }

                return;
            }

            ApplyGrip(item, usedBy, localPosition, localRotation, referenceCharacterSize, true);
            EditorSceneManager.MarkSceneDirty(item.gameObject.scene);
        }

        /// <summary>Name given to a new grip point for the given hands.</summary>
        /// <param name="usedBy">Hands the grip is used for.</param>
        public static string GetGripName(GripHands usedBy)
        {
            return usedBy == GripHands.Both ? GripPointName : $"{GripPointName} ({usedBy})";
        }

        private static void ApplyGrip(Item item, GripHands usedBy, Vector3 localPosition, Quaternion localRotation, float referenceCharacterSize, bool useUndo)
        {
            ItemGripPoint grip = FindGrip(item, usedBy);
            if (grip == null)
            {
                var gripObject = new GameObject(GetGripName(usedBy));
                if (useUndo)
                {
                    Undo.RegisterCreatedObjectUndo(gripObject, CreateGripUndoName);
                }

                gripObject.transform.SetParent(item.transform, false);
                grip = gripObject.AddComponent<ItemGripPoint>();
                grip.UsedBy = usedBy;
            }

            if (useUndo)
            {
                Undo.RecordObject(grip.transform, SaveGripUndoName);
                Undo.RecordObject(grip, SaveGripUndoName);
            }

            grip.transform.localPosition = localPosition;
            grip.transform.localRotation = localRotation;
            grip.SetReferenceCharacterSize(referenceCharacterSize);
            EditorUtility.SetDirty(grip);
            PrefabUtility.RecordPrefabInstancePropertyModifications(grip.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(grip);
        }
    }
}
