using System;
using System.Collections.Generic;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    /// <summary> Timed, open centripetal Catmull-Rom spline adapted from FiSpline for Animation Designer </summary>
    [Serializable]
    public sealed class ADSpline
    {
        public enum ETraversalMode { FollowPath, DestinationOnly }

        [Serializable]
        public sealed class Point
        {
            public Vector3 Position;
            public float Time;
            public ETraversalMode Mode;

            public Point(Vector3 position, float time)
            {
                Position = position;
                Time = time;
            }
        }

        public List<Point> Points = new List<Point>();

        /// <summary> Samples normalized clip time, holding the endpoints outside the authored interval </summary>
        public Vector3 Evaluate(float time)
        {
            if (Points.Count == 0) return Vector3.zero;
            if (Points.Count == 1) return Points[0].Position;
            if (time <= Points[0].Time) return Points[0].Position;
            if (time >= Points[Points.Count - 1].Time) return Points[Points.Count - 1].Position;

            int segment = 0;

            while (segment < Points.Count - 2 && time > Points[segment + 1].Time) segment++;

            float t = Mathf.InverseLerp(Points[segment].Time, Points[segment + 1].Time, time);

            return EvaluateSegment(segment, t);
        }

        internal Vector3 EvaluateSegment(int segment, float t)
        {
            Vector3 p1 = Points[segment].Position;
            Vector3 p2 = Points[segment + 1].Position;
            Vector3 p0 = segment > 0 ? Points[segment - 1].Position : p1 * 2f - p2;
            Vector3 p3 = segment + 2 < Points.Count ? Points[segment + 2].Position : p2 * 2f - p1;

            return CatmullRom(p0, p1, p2, p3, t);
        }

        /// <summary> FiSpline's distance-based Catmull-Rom with extrapolated open ends and no Bezier handles </summary>
        public static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            if ((p2 - p1).sqrMagnitude < 0.00000001f) return p1;

            float dt0 = KnotInterval(p0, p1);
            float dt1 = KnotInterval(p1, p2);
            float dt2 = KnotInterval(p2, p3);
            Vector3 t1 = ((p1 - p0) / dt0 - (p2 - p0) / (dt0 + dt1) + (p2 - p1) / dt1) * dt1;
            Vector3 t2 = ((p2 - p1) / dt1 - (p3 - p1) / (dt1 + dt2) + (p3 - p2) / dt2) * dt1;
            Vector3 c2 = 3f * (p2 - p1) - 2f * t1 - t2;
            Vector3 c3 = 2f * (p1 - p2) + t1 + t2;

            return p1 + t1 * t + c2 * t * t + c3 * t * t * t;
        }

        private static float KnotInterval(Vector3 a, Vector3 b)
        {
            if ((b - a).sqrMagnitude < 0.00000001f) return 1f;

            return Mathf.Pow((b - a).sqrMagnitude, 0.25f);
        }

        public void DistributeTimes()
        {
            if (Points.Count == 0) return;

            float length = 0f;
            Points[0].Time = 0f;

            for (int i = 1; i < Points.Count; i++)
            {
                length += Mathf.Max(0.0001f, Vector3.Distance(Points[i - 1].Position, Points[i].Position));
                Points[i].Time = length;
            }

            if (length <= 0f) return;

            for (int i = 1; i < Points.Count; i++) Points[i].Time /= length;
        }
    }

}
