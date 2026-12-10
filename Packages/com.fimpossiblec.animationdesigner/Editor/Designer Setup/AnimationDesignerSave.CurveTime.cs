using FimpossibleC.AnimationDesignerInternal;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerSave : ISerializationCallbackReceiver
    {
        [SerializeField] private List<ADCurveTime.Offset> curveTimeOffsets = new List<ADCurveTime.Offset>();
        [SerializeField] private List<ADInlineCurveEditor.CurveRange> curveYRanges = new List<ADInlineCurveEditor.CurveRange>();
        [NonSerialized] Dictionary<string, CurveSlot> curveTimeSlots;
        [NonSerialized] bool curveTimeNeedsRestore = true;
        [NonSerialized] internal bool CurveTimeStructureDirty = true;

        internal sealed class CurveSlot
        {
            public object Owner;
            public FieldInfo Field;
            public AnimationCurve Curve => Field.GetValue(Owner) as AnimationCurve;
        }

        sealed class ReferenceComparer : IEqualityComparer<object>
        {
            public new bool Equals(object a, object b) => ReferenceEquals(a, b);
            public int GetHashCode(object value) => RuntimeHelpers.GetHashCode(value);
        }

        static readonly ReferenceComparer curveOwnerComparer = new ReferenceComparer();
        static readonly Dictionary<Type, FieldInfo[]> curveTimeFields = new Dictionary<Type, FieldInfo[]>();

        static FieldInfo[] CurveFields(Type type)
        {
            lock (curveTimeFields)
            {
                if (curveTimeFields.TryGetValue(type, out FieldInfo[] cached)) return cached;

                var fields = new List<FieldInfo>();

                for (Type current = type; current != null && current != typeof(ScriptableObject); current = current.BaseType)
                {
                    foreach (FieldInfo field in current.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (field.IsNotSerialized) continue;
                        if (!field.IsPublic && !field.IsDefined(typeof(SerializeField), true)) continue;
                        if (field.Name == nameof(curveTimeOffsets) || field.Name == nameof(curveYRanges)) continue;
                        if (field.FieldType.IsValueType || field.FieldType == typeof(string)) continue;
                        if (typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType) && !typeof(AnimationDesignerSave).IsAssignableFrom(field.FieldType)) continue;

                        fields.Add(field);
                    }
                }

                cached = fields.ToArray();
                curveTimeFields[type] = cached;

                return cached;
            }
        }

        static void CollectCurveSlots(object value, string path, Dictionary<string, CurveSlot> result, HashSet<object> visited)
        {
            if (value == null) return;

            Type type = value.GetType();

            if (type.IsValueType || value is string) return;
            if (value is UnityEngine.Object && !(value is AnimationDesignerSave)) return;
            if (!visited.Add(value)) return;

            if (value is IList list)
            {
                for (int i = 0; i < list.Count; i++) CollectCurveSlots(list[i], path + "[" + i + "]", result, visited);

                return;
            }

            foreach (FieldInfo field in CurveFields(type))
            {
                string fieldPath = path.Length == 0 ? field.Name : path + "." + field.Name;

                if (field.FieldType == typeof(AnimationCurve)) result[fieldPath] = new CurveSlot { Owner = value, Field = field };
                else CollectCurveSlots(field.GetValue(value), fieldPath, result, visited);
            }
        }

        string ResolveCurvePath(string path, Dictionary<string, CurveSlot> slots)
        {
            if (curveTimeNeedsRestore || curveTimeSlots == null) return path;
            if (!curveTimeSlots.TryGetValue(path, out CurveSlot previous)) return path;
            if (slots.TryGetValue(path, out CurveSlot same) && ReferenceEquals(same.Owner, previous.Owner) && same.Field == previous.Field) return path;

            foreach (var pair in slots)
                if (ReferenceEquals(pair.Value.Owner, previous.Owner) && pair.Value.Field == previous.Field) return pair.Key;

            return "";
        }

        /// <summary> Rebind after edits, retaining field identity when owners are reordered or curves replaced </summary>
        internal void RefreshCurveTimeOffsets()
        {
            if (curveTimeOffsets == null) curveTimeOffsets = new List<ADCurveTime.Offset>();

            var slots = new Dictionary<string, CurveSlot>();
            CollectCurveSlots(this, "", slots, new HashSet<object>(curveOwnerComparer));

            foreach (ADCurveTime.Offset entry in curveTimeOffsets)
            {
                entry.Path = ResolveCurvePath(entry.Path, slots);
                if (slots.TryGetValue(entry.Path, out CurveSlot slot)) ADCurveTime.Bind(slot.Curve, entry);
            }

            foreach (var pair in slots)
            {
                ADCurveTime.Offset copied = ADCurveTime.Get(pair.Value.Curve);

                if (copied == null || copied.Path != null) continue;
                if (curveTimeOffsets.Exists(entry => entry.Path == pair.Key)) continue;

                copied.Path = pair.Key;
                curveTimeOffsets.Add(copied);
            }

            curveTimeOffsets.RemoveAll(entry => string.IsNullOrEmpty(entry.Path));
            if (curveYRanges == null) curveYRanges = new List<ADInlineCurveEditor.CurveRange>();

            foreach (var range in curveYRanges)
            {
                range.Path = ResolveCurvePath(range.Path, slots);
                if (slots.TryGetValue(range.Path, out CurveSlot slot)) ADInlineCurveEditor.BindCurveRange(slot.Curve, range);
            }

            curveYRanges.RemoveAll(range => string.IsNullOrEmpty(range.Path));
            curveTimeSlots = slots;
            curveTimeNeedsRestore = false;
            CurveTimeStructureDirty = false;
        }

        internal void EnsureCurveTimeOffsets()
        {
            if (!curveTimeNeedsRestore)
            {
                if (curveTimeSlots != null)
                {
                    if (curveYRanges != null)
                    {
                        foreach (var range in curveYRanges)
                            if (curveTimeSlots.TryGetValue(range.Path, out CurveSlot slot)) ADInlineCurveEditor.BindCurveRange(slot.Curve, range);
                    }

                    foreach (ADCurveTime.Offset entry in curveTimeOffsets)
                    {
                        if (!curveTimeSlots.TryGetValue(entry.Path, out CurveSlot slot)) continue;
                        if (ReferenceEquals(ADCurveTime.Get(slot.Curve), entry)) continue;

                        ADCurveTime.Bind(slot.Curve, entry);
                    }
                }

                return;
            }
            if (!HasCurveSettings) { curveTimeNeedsRestore = false; return; }

            RefreshCurveTimeOffsets();
        }

        internal string FindCurveTimePath(AnimationCurve curve)
        {
            RefreshCurveTimeOffsets();

            foreach (var pair in curveTimeSlots)
                if (ReferenceEquals(pair.Value.Curve, curve)) return pair.Key;

            return null;
        }

        bool HasCurveSettings => (curveTimeOffsets != null && curveTimeOffsets.Count > 0) || (curveYRanges != null && curveYRanges.Count > 0);

        internal CurveSlot RestoreCurveSlot(string path)
        {
            RefreshCurveTimeOffsets();
            curveTimeSlots.TryGetValue(path, out CurveSlot slot);

            return slot;
        }

        internal CurveSlot FindCurveSlot(AnimationCurve curve, out string path)
        {
            path = FindCurveTimePath(curve);
            return path == null ? null : curveTimeSlots[path];
        }

        internal void StoreCurveRange(AnimationCurve curve, ADInlineCurveEditor.CurveRange range)
        {
            string path = FindCurveTimePath(curve);

            if (path == null) return;

            UnityEditor.Undo.RecordObject(this, "Change Curve Y Range");
            range.Path = path;
            curveYRanges.RemoveAll(previous => previous.Path == path);
            curveYRanges.Add(range);
            UnityEditor.EditorUtility.SetDirty(this);
        }

        internal void ForgetCurveTimeOffset(AnimationCurve curve)
        {
            ADCurveTime.Offset offset = ADCurveTime.Get(curve);
            if (offset == null) return;

            curveTimeOffsets.Remove(offset);
            ADCurveTime.Bind(curve, null);
        }

        internal ADCurveTime.Offset GetCurveTimeOffset(string path)
        {
            return curveTimeOffsets.Find(entry => entry.Path == path);
        }

        internal void SetCurveTimeOffset(string path, float offset, bool looped, float start, float end)
        {
            EnsureCurveTimeOffsets();
            ADCurveTime.Offset entry = GetCurveTimeOffset(path);

            if (entry == null)
            {
                entry = new ADCurveTime.Offset { Path = path };
                curveTimeOffsets.Add(entry);
            }

            entry.Seconds = offset;
            entry.Looped = looped;
            entry.Start = start;
            entry.End = end;

            if (curveTimeSlots != null && curveTimeSlots.TryGetValue(path, out CurveSlot slot)) ADCurveTime.Bind(slot.Curve, entry);
        }

        public void OnBeforeSerialize()
        {
            // Keep saved paths in step with list reordering, without calling Unity APIs from serialization
            if (HasCurveSettings && !curveTimeNeedsRestore && CurveTimeStructureDirty) RefreshCurveTimeOffsets();
        }

        public void OnAfterDeserialize()
        {
            if (curveTimeSlots != null)
            {
                foreach (var pair in curveTimeSlots)
                {
                    ADCurveTime.Bind(pair.Value.Curve, null);
                    ADInlineCurveEditor.BindCurveRange(pair.Value.Curve, null);
                }
            }

            curveTimeSlots = null;
            curveTimeNeedsRestore = true;
        }
    }
}
