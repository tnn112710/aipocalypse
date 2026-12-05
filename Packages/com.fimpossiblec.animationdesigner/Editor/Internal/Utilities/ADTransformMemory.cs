using FimpossibleC.AnimationDesignerInternal;
using System;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    /// <summary>
    /// Class containing information about assigned transform for a modifier to restore
    ///  it when starting work back on the animation design after closing the editor
    /// </summary>
    [System.Serializable]
    public class ADTransformMemory
    {
        public string ID = "";
        public string DisplayName = "";
        public string Tooltip = "";
        [SerializeField] private int nameHash;
        public int NameHash { get { return nameHash; } }

        public void Allocate(AnimationDesignerSave save, string nameID, string displayName, string tooltip)
        {
            ParentSave = save;
            ID = nameID;
            nameHash = ID.GetHashCode();
            DisplayName = displayName;
            Tooltip = tooltip;
        }

        [SerializeField] private AnimationDesignerSave ParentSave;

        public bool _S_IsArmatureElement = false;
        public string _S_ArmatureBoneName = "";
        public string _S_ArmatureParentName = "";
        public string _S_ParentBonePath;
        public int _S_ParentDepth = -1;

        public Vector3 _S_LastLocalPosition = Vector3.zero;
        public Quaternion _S_LastLocalRotation = Quaternion.identity;


        private enum EReferenceRoot
        {
            Legacy = 0,
            Animator = 1,
            Skeleton = 2,
            External = 3
        }

        [SerializeField] private EReferenceRoot ReferenceRoot;
        [SerializeField] private string TargetPath = "";
        [SerializeField] private bool HasParentPath;
        [SerializeField] private string TargetGlobalId = "";
        [SerializeField] private string ParentGlobalId = "";

        [SerializeField] private EReferenceRoot CharacterSpaceRoot;
        [SerializeField] private Vector3 LastCharacterPosition;
        [SerializeField] private Quaternion LastCharacterRotation = Quaternion.identity;

        [SerializeField] private bool HasLastPose;
        [SerializeField] private Vector3 LastWorldPosition;
        [SerializeField] private Quaternion LastWorldRotation = Quaternion.identity;

        [NonSerialized] private Transform ResolvedRoot;
        [NonSerialized] private Transform SourceParent;

        /// <summary> Initialized transform, gathered from the character hierarchy or an external object </summary>
        public Transform Transform { get; private set; }
        public Transform Parent { get; private set; }

        public bool HasRememberedReference { get { return HasLastPose || ReferenceRoot != EReferenceRoot.Legacy || !string.IsNullOrEmpty(_S_ArmatureBoneName); } }

        /// <summary> Resolve saved references without discarding the remembered pose when the source is missing </summary>
        public void InitializeReference(AnimationDesignerSave save)
        {
            if (save == null) return;

            ParentSave = save;
            RefreshBoneReferenceBasingOnArmatureRelation();
        }

        /// <summary> A live source, surviving parent or remembered pose can supply a target </summary>
        public bool IsSet { get { return Transform || Parent || HasLastPose; } }

        public Vector3 Position
        {
            get
            {
                UpdateMemory();

                return HasLastPose ? LastWorldPosition : Vector3.zero;
            }
        }

        public Quaternion Rotation
        {
            get
            {
                UpdateMemory();

                return HasLastPose ? LastWorldRotation : Quaternion.identity;
            }
        }

        /// <summary> Rotate an offset using the same live or reconstructed rotation as the target </summary>
        public Vector3 TransformDirection(Vector3 direction) => Rotation * direction;

        public void DefineNewBoneArmatureRelation(Transform t)
        {
            Transform = t;
            Parent = null;
            ResolvedRoot = null;
            SourceParent = null;
            ReferenceRoot = EReferenceRoot.Legacy;
            TargetPath = "";
            HasParentPath = false;
            TargetGlobalId = "";
            ParentGlobalId = "";
            _S_ArmatureBoneName = "";
            _S_ArmatureParentName = "";
            _S_ParentBonePath = "";
            _S_IsArmatureElement = false;
            _S_ParentDepth = -1;
            _S_LastLocalPosition = Vector3.zero;
            _S_LastLocalRotation = Quaternion.identity;
            CharacterSpaceRoot = EReferenceRoot.Legacy;
            LastCharacterPosition = Vector3.zero;
            LastCharacterRotation = Quaternion.identity;
            HasLastPose = false;
            LastWorldPosition = Vector3.zero;
            LastWorldRotation = Quaternion.identity;

            if (t == null) return;

            _S_ArmatureBoneName = t.name;

            Transform animator = GetRoot(EReferenceRoot.Animator);
            Transform skeleton = GetRoot(EReferenceRoot.Skeleton);

            if (animator && t.IsChildOf(animator)) ReferenceRoot = EReferenceRoot.Animator;
            else if (skeleton && t.IsChildOf(skeleton)) ReferenceRoot = EReferenceRoot.Skeleton;
            else ReferenceRoot = EReferenceRoot.External;

            _S_IsArmatureElement = ReferenceRoot != EReferenceRoot.External;
            ResolvedRoot = GetRoot(ReferenceRoot);

            if (ResolvedRoot) TargetPath = AnimationUtility.CalculateTransformPath(t, ResolvedRoot);
            else TargetGlobalId = GetGlobalId(t);

            SourceParent = t.parent;
            RememberParent(FindArmatureParent(t));
            UpdateMemory();
        }

        private Transform GetRoot(EReferenceRoot root)
        {
            if (ParentSave == null) return null;
            if (root == EReferenceRoot.Animator) return ParentSave.LatestAnimator;
            if (root == EReferenceRoot.Skeleton) return ParentSave.SkelRootBone;

            return null;
        }

        private static string GetGlobalId(Transform target)
        {
            if (target == null) return "";

#if UNITY_2019_2_OR_NEWER
            GlobalObjectId id = GlobalObjectId.GetGlobalObjectIdSlow(target);

            if (id.identifierType != 0) return id.ToString();
#endif

            return "";
        }

        private static Transform ResolveGlobalId(string value)
        {
#if UNITY_2019_2_OR_NEWER
            if (string.IsNullOrEmpty(value)) return null;
            if (!GlobalObjectId.TryParse(value, out GlobalObjectId id)) return null;

            return GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) as Transform;
#else
            return null;
#endif
        }

        /// <summary> Skip helper objects and anchor the fallback to the nearest ancestor present in the armature </summary>
        private Transform FindArmatureParent(Transform target)
        {
            Transform ancestor = target.parent;

            while (ancestor)
            {
                if (ParentSave && ParentSave.Armature != null)
                {
                    var bones = ParentSave.Armature.BonesSetup;

                    for (int i = 0; i < bones.Count; i++)
                    {
                        if (bones[i].TempTransform == ancestor) return ancestor;
                    }

                    if (ancestor == ParentSave.SkelRootBone) return ancestor;
                }

                ancestor = ancestor.parent;
            }

            Transform root = GetRoot(EReferenceRoot.Animator);

            if (root && target != root && target.IsChildOf(root)) return root;

            return null;
        }

        private void RememberParent(Transform parent)
        {
            Parent = parent;
            _S_ArmatureParentName = parent ? parent.name : "";
            _S_ParentBonePath = "";

            HasParentPath = false;
            _S_ParentDepth = -1;
            ParentGlobalId = "";

            if (parent == null) return;

            Transform root = GetRoot(ReferenceRoot);

            if (root && parent.IsChildOf(root))
            {
                _S_ParentBonePath = AnimationUtility.CalculateTransformPath(parent, root);
                HasParentPath = true;
                _S_ParentDepth = ADBoneReference.GetDepth(parent, root);
            }
            else
            {
                ParentGlobalId = GetGlobalId(parent);
            }
        }

        /// <summary> Clear scene references while retaining the saved relation and character-space pose </summary>
        public void DampReferences()
        {
            UpdateMemory();

            Transform = null;
            Parent = null;
            ResolvedRoot = null;
        }

        /// <summary> Remember the sampled pose relative to the parent and character, with a final world-space fallback </summary>
        public void UpdateMemory()
        {
            Vector3 position;
            Quaternion rotation;

            bool changed = !HasLastPose;

            if (Transform)
            {
                if (SourceParent != Transform.parent || (Parent && !Transform.IsChildOf(Parent)) || Transform.name != _S_ArmatureBoneName)
                {
                    DefineNewBoneArmatureRelation(Transform);

                    return;
                }

                if (!Parent && !string.IsNullOrEmpty(_S_ArmatureParentName)) RememberParent(FindArmatureParent(Transform));

                position = Transform.position;
                rotation = Transform.rotation;
                Vector3 localPosition = Parent ? Parent.InverseTransformPoint(position) : Transform.localPosition;
                Quaternion localRotation = Parent ? Quaternion.Inverse(Parent.rotation) * rotation : Transform.localRotation;
                changed |= _S_LastLocalPosition != localPosition || _S_LastLocalRotation != localRotation;

                _S_LastLocalPosition = localPosition;
                _S_LastLocalRotation = localRotation;
            }
            else if (Parent)
            {
                position = Parent.TransformPoint(_S_LastLocalPosition);
                rotation = Parent.rotation * _S_LastLocalRotation;
            }
            else
            {
                Transform root = GetRoot(CharacterSpaceRoot);

                if (root == null) return;

                position = root.TransformPoint(LastCharacterPosition);
                rotation = root.rotation * LastCharacterRotation;
            }

            changed |= LastWorldPosition != position || LastWorldRotation != rotation;

            LastWorldPosition = position;
            LastWorldRotation = rotation;
            HasLastPose = true;

            if (Transform || Parent) changed |= RememberCharacterPose();

            if (changed && ParentSave) EditorUtility.SetDirty(ParentSave);
        }

        private bool RememberCharacterPose()
        {
            Transform root = GetRoot(EReferenceRoot.Animator);
            EReferenceRoot space = EReferenceRoot.Animator;

            if (root == null)
            {
                root = GetRoot(EReferenceRoot.Skeleton);
                space = EReferenceRoot.Skeleton;
            }

            if (root == null) return false;

            Vector3 position = root.InverseTransformPoint(LastWorldPosition);
            Quaternion rotation = Quaternion.Inverse(root.rotation) * LastWorldRotation;
            bool changed = CharacterSpaceRoot != space || LastCharacterPosition != position || LastCharacterRotation != rotation;

            CharacterSpaceRoot = space;
            LastCharacterPosition = position;
            LastCharacterRotation = rotation;

            return changed;
        }

        private void RefreshBoneReferenceBasingOnArmatureRelation()
        {
            if (ReferenceRoot == EReferenceRoot.External)
            {
                if (Transform == null) Transform = ResolveGlobalId(TargetGlobalId);
                if (Parent == null) Parent = ResolveGlobalId(ParentGlobalId);
            }
            else if (ReferenceRoot != EReferenceRoot.Legacy)
            {
                Transform root = GetRoot(ReferenceRoot);

                if (root && ResolvedRoot == root && Transform && Transform.IsChildOf(root))
                {
                    TargetPath = AnimationUtility.CalculateTransformPath(Transform, root);
                }
                else
                {
                    Transform = null;
                    Parent = null;

                    if (root)
                    {
                        Transform = string.IsNullOrEmpty(TargetPath) ? root : root.Find(TargetPath);

                        if (HasParentPath) Parent = string.IsNullOrEmpty(_S_ParentBonePath) ? root : root.Find(_S_ParentBonePath);
                        else Parent = ResolveGlobalId(ParentGlobalId);
                    }
                }

                ResolvedRoot = root;
            }
            else
            {
                Transform root = GetRoot(EReferenceRoot.Animator);

                if (root == null) root = GetRoot(EReferenceRoot.Skeleton);

                Transform = null;
                Parent = null;

                if (root == null) return;

                if (!string.IsNullOrEmpty(_S_ParentBonePath)) Parent = ADBoneReference.GetTransformUsingPath(ParentSave, _S_ParentBonePath);
                if (Parent == null) Parent = FindUniqueTransform(root, _S_ArmatureParentName);

                if (!string.IsNullOrEmpty(_S_ArmatureBoneName))
                {
                    if (Parent) Transform = Parent.Find(_S_ArmatureBoneName);
                    else Transform = FindUniqueTransform(root, _S_ArmatureBoneName);
                }

                if (Transform)
                {
                    DefineNewBoneArmatureRelation(Transform);

                    if (ParentSave) EditorUtility.SetDirty(ParentSave);

                    return;
                }
            }

            if (Transform)
            {
                SourceParent = Transform.parent;
                RememberParent(FindArmatureParent(Transform));
            }

            UpdateMemory();
        }

        /// <summary> Legacy saves can recover by name only when the match is unambiguous </summary>
        private static Transform FindUniqueTransform(Transform root, string name)
        {
            if (string.IsNullOrEmpty(name)) return null;

            Transform found = null;
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);

            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i].name != name) continue;
                if (found) return null;

                found = transforms[i];
            }

            return found;
        }


        string selectorHelperId = "";
        static GUIContent _gc = null;

        /// <summary> Returns true when the target or its reconstructed pose is changed </summary>
        public bool DrawGUI(bool updateMemory = true, bool foldoutForAllBones = true)
        {
            bool changed = false;

            if (_gc == null) _gc = new GUIContent(ID);

            _gc.text = String.IsNullOrWhiteSpace(DisplayName) ? ID : DisplayName;
            _gc.tooltip = Tooltip;

            EditorGUILayout.BeginHorizontal();

            float previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 140;
            Transform selected = (Transform)EditorGUILayout.ObjectField(_gc, Transform, typeof(Transform), true);
            EditorGUIUtility.labelWidth = previousLabelWidth;

            if (!Transform && IsSet) EditorGUILayout.LabelField(new GUIContent(ADGUIResources.Tex_Info, "Source missing: using its remembered pose relative to the nearest armature ancestor or character root, then its last world pose if neither exists"), GUILayout.Width(18), GUILayout.Height(16));

            if (ParentSave != null)
            {
                if (ADSearchable.IsSetted && selectorHelperId == "mem" + ID)
                {
                    object result = ADSearchable.Get();

                    if (result is Transform) selected = result as Transform;

                    selectorHelperId = "";
                }

                GUILayout.Space(6);

                if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_DownFold), EditorStyles.label, GUILayout.Width(20), GUILayout.Height(18)))
                {
                    selectorHelperId = "mem" + ID;

                    AnimationDesignerWindow.ShowBonesSelector("Choose Your Character Model Bone", foldoutForAllBones ? ParentSave.GetAllAnimatorTransforms : ParentSave.GetAllArmatureBonesList, AnimationDesignerWindow.GetMenuDropdownRect(), true);
                }
            }

            bool clear = false;

            if (!Transform && HasRememberedReference) clear = GUILayout.Button("Clear", GUILayout.Width(42));

            EditorGUILayout.EndHorizontal();

            if (clear || selected != Transform)
            {
                if (ParentSave) Undo.RecordObject(ParentSave, "Change remembered transform");

                DefineNewBoneArmatureRelation(clear ? null : selected);
                changed = true;
            }

            if (!Transform && IsSet)
            {
                Transform parent = (Transform)EditorGUILayout.ObjectField("Fallback Parent:", Parent, typeof(Transform), true);
                Vector3 position = Parent ? _S_LastLocalPosition : LastCharacterPosition;
                Quaternion rotation = Parent ? _S_LastLocalRotation : LastCharacterRotation;
                bool characterSpace = GetRoot(CharacterSpaceRoot) != null;

                if (!Parent && !characterSpace)
                {
                    position = LastWorldPosition;
                    rotation = LastWorldRotation;
                }

                EditorGUI.BeginChangeCheck();
                position = ADFields.Vector3Field(Parent ? "Local Offset:" : characterSpace ? "Character Position:" : "World Position:", position);
                Vector3 euler = ADFields.Vector3Field(Parent ? "Local Rotation:" : characterSpace ? "Character Rotation:" : "World Rotation:", rotation.eulerAngles);
                bool poseChanged = EditorGUI.EndChangeCheck();

                if (parent != Parent || poseChanged)
                {
                    if (ParentSave) Undo.RecordObject(ParentSave, "Change reconstructed transform pose");

                    if (poseChanged)
                    {
                        if (Parent)
                        {
                            _S_LastLocalPosition = position;
                            _S_LastLocalRotation = Quaternion.Euler(euler);
                        }
                        else if (characterSpace)
                        {
                            LastCharacterPosition = position;
                            LastCharacterRotation = Quaternion.Euler(euler);
                        }
                        else
                        {
                            LastWorldPosition = position;
                            LastWorldRotation = Quaternion.Euler(euler);
                        }
                    }

                    RememberParent(parent);
                    changed = true;
                }
            }

            if (updateMemory) UpdateMemory();

            if (changed && ParentSave) ParentSave._SetDirty();

            return changed;
        }

        public ADTransformMemory Copy()
        {
            ADTransformMemory copied = MemberwiseClone() as ADTransformMemory;
            copied.selectorHelperId = "";

            return copied;
        }
    }

}