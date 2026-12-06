using System.Collections.Generic;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Trigger volume that tells a <see cref="SpawnedRodFishingController"/> when the player may start fishing.
    /// Requires a trigger collider on the same GameObject.
    /// </summary>
    [ShowForStartMode(FishingStartMode.SpawnedRod)]
    public class FishingTriggerArea : MonoBehaviour
    {
        private const string LogPrefix = "[FishingTriggerArea]";

        [Tooltip("Fishable water this trigger area belongs to.")]
        [SerializeField] private FishableArea fishableArea;

        [Tooltip("Optional. If set, the character faces and casts toward this transform instead of raycasting for water.")]
        [SerializeField] private Transform waterTargetOverride;

        private readonly Dictionary<SpawnedRodFishingController, int> collidersInsidePerController = new Dictionary<SpawnedRodFishingController, int>();

        /// <summary>Fishable water this area belongs to.</summary>
        public FishableArea FishableArea => fishableArea;

        /// <summary>
        /// Resolves the world point the character should face before casting.
        /// </summary>
        /// <param name="from">World position of the character.</param>
        /// <param name="facePoint">Resulting world position to face.</param>
        /// <returns>True if a point was found.</returns>
        public bool TryGetFacePoint(Vector3 from, out Vector3 facePoint)
        {
            if (waterTargetOverride != null)
            {
                facePoint = waterTargetOverride.position;
                return true;
            }

            Collider waterCollider = fishableArea != null ? fishableArea.GetComponent<Collider>() : null;
            if (waterCollider != null)
            {
                // The closest bounds point is the character's own position when it stands inside the bounds, which gives no direction.
                facePoint = waterCollider.bounds.center;
                return true;
            }

            facePoint = default;
            return false;
        }

        /// <summary>
        /// Checks whether the character already faces this area's water, so it can cast without being turned.
        /// Always false when a water target override is set, because the override defines the facing.
        /// </summary>
        /// <param name="caster">Caster used to raycast for water in front of the character.</param>
        /// <param name="waterPoint">Resulting world position of the water point in front of the character.</param>
        /// <returns>True if water belonging to this area was found in front of the character.</returns>
        public bool TryGetWaterPointAhead(FishingCaster caster, out Vector3 waterPoint)
        {
            waterPoint = default;
            if (waterTargetOverride != null || caster == null || fishableArea == null)
            {
                return false;
            }

            return caster.TryCastToWater(out waterPoint, out GameObject hitWaterObject)
                && caster.TryGetFishableArea(hitWaterObject, out FishableArea hitArea)
                && hitArea == fishableArea;
        }

        /// <summary>
        /// Resolves the water point used for casting.
        /// </summary>
        /// <param name="caster">Caster used to raycast for water when there is no override.</param>
        /// <param name="waterPoint">Resulting world position of the water point.</param>
        /// <returns>True if a water point was found.</returns>
        public bool TryGetWaterPoint(FishingCaster caster, out Vector3 waterPoint)
        {
            if (waterTargetOverride != null)
            {
                waterPoint = waterTargetOverride.position;
                return true;
            }

            if (caster != null && caster.TryCastToWater(out waterPoint, out _))
            {
                return true;
            }

            waterPoint = default;
            return false;
        }

        private void OnTriggerEnter(Collider other)
        {
            SpawnedRodFishingController controller = FindController(other);
            if (controller == null)
            {
                FishingLog.Verbose($"{LogPrefix} '{other.name}' entered but no {nameof(SpawnedRodFishingController)} was found in its parents.", this);
                return;
            }

            collidersInsidePerController.TryGetValue(controller, out int count);
            collidersInsidePerController[controller] = count + 1;
            if (count == 0)
            {
                controller.NotifyEnteredArea(this);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            SpawnedRodFishingController controller = FindController(other);
            if (controller == null || !collidersInsidePerController.TryGetValue(controller, out int count))
            {
                return;
            }

            count--;
            if (count <= 0)
            {
                collidersInsidePerController.Remove(controller);
                controller.NotifyExitedArea(this);
            }
            else
            {
                collidersInsidePerController[controller] = count;
            }
        }

        private void OnDisable()
        {
            foreach (SpawnedRodFishingController controller in collidersInsidePerController.Keys)
            {
                if (controller != null)
                {
                    controller.NotifyExitedArea(this);
                }
            }

            collidersInsidePerController.Clear();
        }

        private static SpawnedRodFishingController FindController(Collider other)
        {
            Transform source = other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.transform;
            // The controller lives on a child of the character (e.g. Fishing Components), not on the collider's parents.
            return source.root.GetComponentInChildren<SpawnedRodFishingController>(true);
        }
    }
}
