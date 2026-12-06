using UnityEngine;

namespace SunfishCreations.IK
{
    /// <summary>
    /// Provides world-space hand IK targets for an <see cref="IKSolver"/>.
    /// </summary>
    public interface IIKBridge
    {
        /// <summary>World-space position the left hand reaches for.</summary>
        Vector3 LeftHandPosition { get; }

        /// <summary>World-space rotation of the left hand target.</summary>
        Quaternion LeftHandRotation { get; }

        /// <summary>World-space position the right hand reaches for.</summary>
        Vector3 RightHandPosition { get; }

        /// <summary>World-space rotation of the right hand target.</summary>
        Quaternion RightHandRotation { get; }

        /// <summary>Character-local offset from the left shoulder for the elbow pole direction.</summary>
        Vector3 LeftElbowPoleLocal { get; }

        /// <summary>Character-local offset from the right shoulder for the elbow pole direction.</summary>
        Vector3 RightElbowPoleLocal { get; }

        /// <summary>Seconds to lerp IK weights on activation/deactivation. Zero means instant.</summary>
        float IKLerpDuration { get; }
    }
}
