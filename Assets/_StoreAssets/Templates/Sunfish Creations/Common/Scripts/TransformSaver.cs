using UnityEngine;

namespace SunfishCreations.Common
{
    /// <summary>
    /// Optional editor helper: add it to any object whose Transform you tweak in Play Mode, press Save Current Transform
    /// in its Inspector, and the local position, rotation and scale are applied back to the object when Play Mode exits.
    /// Rod hand IK targets do not need it: the Fishing Rod IK Inspector saves them.
    /// </summary>
    public class TransformSaver : MonoBehaviour
    {
        [Tooltip("Auto-generated identity snapshot used to match saved transforms across Play Mode, even if this object gets reparented at runtime. Refreshed from this object in Edit Mode before every Play Mode; prefab assets keep none.")]
        [HideInInspector]
        [SerializeField] private string stableKey = "";

        /// <summary>The frozen identity key used for SessionState lookups.</summary>
        public string StableKey => stableKey;
    }
}
