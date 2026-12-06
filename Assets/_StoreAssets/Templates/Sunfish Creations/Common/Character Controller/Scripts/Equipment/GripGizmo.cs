using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Draws the shared grip convention used by <see cref="HandSocket"/> and <see cref="ItemGripPoint"/>: a fist-sized box,
    /// the grip axis (blue, Z) and the back-of-hand axis (green, Y). Sizes are in meters and ignore transform scale.
    /// </summary>
    internal static class GripGizmo
    {
        private const float AxisLength = 0.12f;
        private const float BackOfHandLength = 0.06f;
        private const float FistWidth = 0.035f;
        private const float FistHeight = 0.05f;
        private const float FistLength = 0.09f;
        private const float TipSphereRadius = 0.008f;

        private static readonly Color GripAxisColor = new Color(0.25f, 0.55f, 1f);
        private static readonly Color BackOfHandColor = new Color(0.35f, 0.9f, 0.35f);

        /// <summary>Draws the grip gizmo at the given transform.</summary>
        /// <param name="anchor">Transform whose position and rotation are drawn.</param>
        /// <param name="fistColor">Color of the fist box.</param>
        public static void Draw(Transform anchor, Color fistColor)
        {
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Color previousColor = Gizmos.color;

            Gizmos.matrix = Matrix4x4.TRS(anchor.position, anchor.rotation, Vector3.one);
            Gizmos.color = fistColor;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(FistWidth, FistHeight, FistLength));

            Gizmos.color = GripAxisColor;
            Gizmos.DrawLine(-Vector3.forward * AxisLength, Vector3.forward * AxisLength);
            Gizmos.DrawSphere(Vector3.forward * AxisLength, TipSphereRadius);

            Gizmos.color = BackOfHandColor;
            Gizmos.DrawLine(Vector3.zero, Vector3.up * BackOfHandLength);

            Gizmos.matrix = previousMatrix;
            Gizmos.color = previousColor;
        }
    }
}
