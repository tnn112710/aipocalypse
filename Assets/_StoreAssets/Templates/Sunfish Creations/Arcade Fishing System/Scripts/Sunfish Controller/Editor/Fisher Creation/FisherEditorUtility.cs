using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using ComponentUtility = UnityEditorInternal.ComponentUtility;
using Object = UnityEngine.Object;

namespace SunfishCreations.Fishing.SunfishController
{
    /// <summary>
    /// Editor helpers shared by the fisher builders: copying components, remapping serialized references and moving
    /// scene references from one character to another.
    /// </summary>
    public static class FisherEditorUtility
    {
        private const string PrefabInstanceProperty = "m_PrefabInstance";
        private const string PathSeparator = "/";

        /// <summary>A serialized reference on a scene object that points into a character.</summary>
        public struct IncomingReference
        {
            /// <summary>Component holding the reference.</summary>
            public Object Owner;
            /// <summary>Serialized path of the reference.</summary>
            public string PropertyPath;
            /// <summary>Type of the referenced object.</summary>
            public Type ReferencedType;
            /// <summary>Hierarchy path of the referenced object relative to the character root. Empty for the root itself.</summary>
            public string RelativePath;
        }

        /// <summary>A serialized reference on a character that points at a scene object outside it.</summary>
        public struct OutgoingReference
        {
            /// <summary>Type of the component holding the reference.</summary>
            public Type OwnerType;
            /// <summary>Serialized path of the reference.</summary>
            public string PropertyPath;
            /// <summary>Referenced scene object.</summary>
            public Object Target;
        }

        /// <summary>Pastes a copy of a component as a new component on the target.</summary>
        /// <param name="source">Component to copy. Null returns null.</param>
        /// <param name="target">GameObject that receives the copy.</param>
        /// <returns>The new component, or null.</returns>
        public static Component CopyComponent(Component source, GameObject target)
        {
            if (source == null)
            {
                return null;
            }

            ComponentUtility.CopyComponent(source);
            ComponentUtility.PasteComponentAsNew(target);
            Component[] matches = target.GetComponents(source.GetType());
            return matches.Length > 0 ? matches[matches.Length - 1] : null;
        }

        /// <summary>Instantiates a copy of a GameObject under a parent, keeping its name.</summary>
        /// <param name="source">GameObject to copy.</param>
        /// <param name="parent">Parent of the copy.</param>
        /// <returns>Every component of the copy and its children, except Transforms.</returns>
        public static IEnumerable<Component> CopyGameObject(GameObject source, Transform parent)
        {
            GameObject copy = Object.Instantiate(source, parent, false);
            copy.name = source.name;
            return copy.GetComponentsInChildren<Component>(true).Where(component => component != null && !(component is Transform));
        }

        /// <summary>
        /// Moves references that point outside the target root to the same component type on it, or clears them.
        /// Asset references are kept.
        /// </summary>
        /// <param name="component">Component whose references are remapped.</param>
        /// <param name="targetRoot">Root the references must stay inside.</param>
        public static void RemapReferences(Component component, Transform targetRoot)
        {
            var serializedObject = new SerializedObject(component);
            SerializedProperty property = serializedObject.GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference)
                {
                    continue;
                }

                Object reference = property.objectReferenceValue;
                if (reference == null || EditorUtility.IsPersistent(reference) || IsInside(reference, targetRoot))
                {
                    continue;
                }

                property.objectReferenceValue = reference is Component referencedComponent && !(reference is Transform)
                    ? targetRoot.GetComponentInChildren(referencedComponent.GetType(), true)
                    : null;
            }

            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Replaces every serialized reference to a key of the map with its value.
        /// </summary>
        /// <param name="component">Component whose references are replaced.</param>
        /// <param name="replacements">Old object to new object. A null value clears the reference.</param>
        /// <returns>The number of references replaced.</returns>
        public static int ReplaceReferences(Component component, IReadOnlyDictionary<Object, Object> replacements)
        {
            // A Transform's references are its hierarchy links (parent and children), which must never be remapped.
            if (component is Transform)
            {
                return 0;
            }

            var serializedObject = new SerializedObject(component);
            SerializedProperty property = serializedObject.GetIterator();
            int replaced = 0;
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference || property.name == PrefabInstanceProperty)
                {
                    continue;
                }

                Object reference = property.objectReferenceValue;
                if (reference != null && replacements.TryGetValue(reference, out Object replacement))
                {
                    property.objectReferenceValue = replacement;
                    replaced++;
                }
            }

            if (replaced > 0)
            {
                serializedObject.ApplyModifiedPropertiesWithoutUndo();
            }

            return replaced;
        }

        /// <summary>Whether a component or GameObject sits under the given root.</summary>
        /// <param name="reference">Referenced object.</param>
        /// <param name="root">Root to test.</param>
        /// <returns>True if the object is the root or one of its children.</returns>
        public static bool IsInside(Object reference, Transform root)
        {
            Transform referenceTransform = reference is Component component ? component.transform : reference is GameObject gameObject ? gameObject.transform : null;
            return referenceTransform != null && referenceTransform.IsChildOf(root);
        }

        /// <summary>Finds a child with the given name anywhere under the parent, including inactive ones.</summary>
        /// <param name="parent">Root of the search.</param>
        /// <param name="childName">Exact name to find.</param>
        /// <returns>The first match, or null.</returns>
        public static Transform FindDeepChild(Transform parent, string childName)
        {
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == childName)
                {
                    return child;
                }
            }

            return null;
        }

        /// <summary>Creates an asset folder and its missing parents.</summary>
        /// <param name="folderPath">Project-relative folder path, such as "Assets/Characters".</param>
        public static void EnsureFolder(string folderPath)
        {
            folderPath = folderPath.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folderPath).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folderPath));
        }

        /// <summary>Joins an asset folder and a file name with the asset path separator.</summary>
        /// <param name="folder">Project-relative folder.</param>
        /// <param name="fileName">File name with extension.</param>
        /// <returns>The combined asset path.</returns>
        public static string CombineAssetPath(string folder, string fileName)
        {
            return folder.Replace('\\', '/').TrimEnd('/') + PathSeparator + fileName;
        }

        /// <summary>Collects the references that scene objects outside the character hold to objects inside it.</summary>
        /// <param name="scene">Scene to search.</param>
        /// <param name="characterRoot">Root of the character.</param>
        /// <returns>The references found.</returns>
        public static List<IncomingReference> CollectReferencesInto(Scene scene, Transform characterRoot)
        {
            var incoming = new List<IncomingReference>();
            foreach (GameObject sceneRoot in scene.GetRootGameObjects())
            {
                if (sceneRoot.transform == characterRoot)
                {
                    continue;
                }

                foreach (Component component in sceneRoot.GetComponentsInChildren<Component>(true))
                {
                    if (component == null)
                    {
                        continue;
                    }

                    SerializedProperty property = new SerializedObject(component).GetIterator();
                    while (property.Next(true))
                    {
                        if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue != null
                            && property.name != PrefabInstanceProperty && IsInside(property.objectReferenceValue, characterRoot))
                        {
                            Object referenced = property.objectReferenceValue;
                            Transform referencedTransform = referenced is Component referencedComponent ? referencedComponent.transform : ((GameObject)referenced).transform;
                            incoming.Add(new IncomingReference
                            {
                                Owner = component,
                                PropertyPath = property.propertyPath,
                                ReferencedType = referenced.GetType(),
                                RelativePath = AnimationUtility.CalculateTransformPath(referencedTransform, characterRoot)
                            });
                        }
                    }
                }
            }

            return incoming;
        }

        /// <summary>
        /// Collects the references a character holds to scene objects outside it (prompt UI, cameras, ...), which are
        /// stored as overrides on its scene instance.
        /// </summary>
        /// <param name="characterRoot">Root of the character.</param>
        /// <returns>The references found.</returns>
        public static List<OutgoingReference> CollectReferencesOutOf(Transform characterRoot)
        {
            var outgoing = new List<OutgoingReference>();
            foreach (Component component in characterRoot.GetComponentsInChildren<Component>(true))
            {
                if (component == null)
                {
                    continue;
                }

                SerializedProperty property = new SerializedObject(component).GetIterator();
                while (property.Next(true))
                {
                    Object reference = property.propertyType == SerializedPropertyType.ObjectReference ? property.objectReferenceValue : null;
                    if (reference != null && property.name != PrefabInstanceProperty && !EditorUtility.IsPersistent(reference) && !IsInside(reference, characterRoot))
                    {
                        outgoing.Add(new OutgoingReference { OwnerType = component.GetType(), PropertyPath = property.propertyPath, Target = reference });
                    }
                }
            }

            return outgoing;
        }

        /// <summary>
        /// Sets the collected outgoing references on the first component of the same type under the new character.
        /// </summary>
        /// <param name="outgoingReferences">References collected from the old character.</param>
        /// <param name="newRoot">Root of the new character.</param>
        /// <param name="mapOwnerType">Optional mapping when a component type was replaced by another one.</param>
        /// <param name="recordUndo">Records the changes in the Undo history.</param>
        /// <param name="skipped">Receives one line per reference that could not be set.</param>
        /// <returns>The number of references set.</returns>
        public static int ApplyOutgoingReferences(List<OutgoingReference> outgoingReferences, Transform newRoot, Func<Type, Type> mapOwnerType,
            bool recordUndo, StringBuilder skipped)
        {
            int applied = 0;
            foreach (OutgoingReference outgoing in outgoingReferences)
            {
                Type ownerType = mapOwnerType != null ? mapOwnerType(outgoing.OwnerType) : outgoing.OwnerType;
                Component owner = outgoing.Target != null ? newRoot.GetComponentInChildren(ownerType, true) : null;
                SerializedObject serializedObject = owner != null ? new SerializedObject(owner) : null;
                SerializedProperty property = serializedObject?.FindProperty(outgoing.PropertyPath);
                if (property == null || property.propertyType != SerializedPropertyType.ObjectReference)
                {
                    skipped?.AppendLine($"{ownerType.Name}.{outgoing.PropertyPath} -> {(outgoing.Target != null ? outgoing.Target.name : "deleted")}");
                    continue;
                }

                property.objectReferenceValue = outgoing.Target;
                Apply(serializedObject, recordUndo);
                applied++;
            }

            return applied;
        }

        /// <summary>
        /// Points the collected incoming references at the same object on the new character, matched by hierarchy path
        /// and then by name (so a camera following a child such as the camera root keeps following that child). When no
        /// match exists, GameObjects and Transforms fall back to the root and components to the first of their type.
        /// </summary>
        /// <param name="incomingReferences">References collected for the old character.</param>
        /// <param name="newRoot">Root of the new character.</param>
        /// <param name="recordUndo">Records the changes in the Undo history.</param>
        /// <param name="unresolved">Receives one line per reference that could not be remapped.</param>
        /// <returns>The number of references remapped.</returns>
        public static int RemapIncomingReferences(List<IncomingReference> incomingReferences, Transform newRoot, bool recordUndo, StringBuilder unresolved)
        {
            int remapped = 0;
            foreach (IncomingReference incoming in incomingReferences)
            {
                if (incoming.Owner == null)
                {
                    continue;
                }

                Transform match = FindMatchingTransform(newRoot, incoming.RelativePath);
                Object replacement = FindReplacement(newRoot, match, incoming.ReferencedType);
                if (replacement == null)
                {
                    unresolved?.AppendLine($"{incoming.Owner.name} ({incoming.Owner.GetType().Name}).{incoming.PropertyPath} -> {incoming.ReferencedType.Name}");
                    continue;
                }

                var serializedObject = new SerializedObject(incoming.Owner);
                serializedObject.FindProperty(incoming.PropertyPath).objectReferenceValue = replacement;
                Apply(serializedObject, recordUndo);
                remapped++;
            }

            return remapped;
        }

        // Same path first; then the same name anywhere (the character model may be nested differently); else null.
        private static Transform FindMatchingTransform(Transform newRoot, string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
            {
                return newRoot;
            }

            Transform byPath = newRoot.Find(relativePath);
            if (byPath != null)
            {
                return byPath;
            }

            int lastSeparator = relativePath.LastIndexOf(PathSeparator, StringComparison.Ordinal);
            return FindDeepChild(newRoot, lastSeparator >= 0 ? relativePath.Substring(lastSeparator + 1) : relativePath);
        }

        private static Object FindReplacement(Transform newRoot, Transform match, Type referencedType)
        {
            if (referencedType == typeof(GameObject))
            {
                return (match != null ? match : newRoot).gameObject;
            }

            if (referencedType == typeof(Transform))
            {
                return match != null ? match : newRoot;
            }

            if (!typeof(Component).IsAssignableFrom(referencedType))
            {
                return null;
            }

            Component onMatch = match != null ? match.GetComponent(referencedType) : null;
            return onMatch != null ? onMatch : newRoot.GetComponentInChildren(referencedType, true);
        }

        private static void Apply(SerializedObject serializedObject, bool recordUndo)
        {
            if (recordUndo)
            {
                serializedObject.ApplyModifiedProperties();
            }
            else
            {
                serializedObject.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
