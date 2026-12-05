using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace FimpossibleC.AnimationDesignerInternal
{
    /// <summary> Optional time mapping, without modifying source keys or tangents </summary>
#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class ADCurveTime
    {
        [Serializable]
        public class Offset
        {
            public string Path;
            public float Seconds;
            public bool Looped;
            public float Start;
            public float End = 1f;

            public float Map(float time)
            {
                if (Seconds == 0f) return time;

                time += Seconds;

                if (Looped && End > Start) time = Start + Mathf.Repeat(time - Start, End - Start);

                return time;
            }
        }

        static readonly ConditionalWeakTable<AnimationCurve, Offset> offsets = new ConditionalWeakTable<AnimationCurve, Offset>();

        public static Offset Get(AnimationCurve curve)
        {
            if (curve == null) return null;

            offsets.TryGetValue(curve, out Offset value);

            return value;
        }

        public static void Bind(AnimationCurve curve, Offset value)
        {
            if (curve == null) return;

            offsets.Remove(curve);

            if (value != null) offsets.Add(curve, value);
        }

        public static void Copy(AnimationCurve source, AnimationCurve target)
        {
            Offset value = Get(source);

            if (value == null) return;

            Bind(target, new Offset { Seconds = value.Seconds, Looped = value.Looped, Start = value.Start, End = value.End });
        }

        public static float EvaluateWithTimeOffset(this AnimationCurve curve, float time)
        {
            Offset value = Get(curve);

            return curve.Evaluate(value == null ? time : value.Map(time));
        }
    }

}
