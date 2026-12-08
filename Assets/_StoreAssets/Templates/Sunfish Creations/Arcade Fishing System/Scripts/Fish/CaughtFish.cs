using System.Collections;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Runtime component on a hooked fish. Stores its data and weight, makes physics inert and plays a struggle wobble.
    /// </summary>
    public class CaughtFish : MonoBehaviour
    {
        private const float WobbleAngleDegrees = 12f;
        private const float WobbleSpeed = 9f;
        private const float WobbleBobAmplitude = 0.03f;

        /// <summary>Data asset describing this fish.</summary>
        public FishData Data { get; private set; }

        /// <summary>Weight rolled for this individual fish, in kilograms.</summary>
        public float WeightKg { get; private set; }

        /// <summary>Bends the fish's bones so it arcs while pulled and spasms while held.</summary>
        public CaughtFishFlop Flop { get; private set; }

        private Coroutine struggleRoutine;

        /// <summary>
        /// Stores the data, makes the rigidbodies kinematic so scripted movement works and prepares the flop. Colliders stay on.
        /// </summary>
        /// <param name="data">Fish data asset.</param>
        /// <param name="weightKg">Rolled weight in kilograms.</param>
        public void Initialize(FishData data, float weightKg)
        {
            Data = data;
            WeightKg = weightKg;

            foreach (Rigidbody fishBody in GetComponentsInChildren<Rigidbody>(true))
            {
                fishBody.isKinematic = true;
                fishBody.useGravity = false;
            }

            Flop = GetComponent<CaughtFishFlop>();
            if (Flop == null)
            {
                Flop = gameObject.AddComponent<CaughtFishFlop>();
            }

            Flop.Initialize(data.flopIntensity, data.caughtMotion);
        }

        /// <summary>Turns every collider of the fish on or off. Off while the fish is stored so it stops hitting the player.</summary>
        /// <param name="enabled">True to enable the colliders.</param>
        public void SetCollidersEnabled(bool enabled)
        {
            foreach (Collider fishCollider in GetComponentsInChildren<Collider>(true))
            {
                fishCollider.enabled = enabled;
            }
        }

        /// <summary>
        /// Gives every collider of the fish the character's tag, so it counts as part of the character while it is
        /// pulled and held. Third person cameras that ignore the player (such as the Starter Assets one, which ignores
        /// the "Player" tag) then stop treating the fish as an obstacle and no longer snap into it.
        /// </summary>
        /// <param name="characterRoot">Root of the character holding the fish.</param>
        public void AdoptCharacterTag(Transform characterRoot)
        {
            if (characterRoot == null)
            {
                return;
            }

            string characterTag = characterRoot.tag;
            foreach (Collider fishCollider in GetComponentsInChildren<Collider>(true))
            {
                fishCollider.gameObject.tag = characterTag;
            }
        }

        /// <summary>
        /// Makes the fish pass through every collider of the character, so a held fish never fights the character's
        /// body. Lasts until the fish is destroyed.
        /// </summary>
        /// <param name="characterRoot">Root of the character holding the fish.</param>
        public void IgnoreCollisionsWith(Transform characterRoot)
        {
            if (characterRoot == null)
            {
                return;
            }

            Collider[] characterColliders = characterRoot.GetComponentsInChildren<Collider>(true);
            foreach (Collider fishCollider in GetComponentsInChildren<Collider>(true))
            {
                foreach (Collider characterCollider in characterColliders)
                {
                    Physics.IgnoreCollision(fishCollider, characterCollider, true);
                }
            }
        }

        /// <summary>Returns the root rigidbody of the fish, adding one if the prefab has none.</summary>
        public Rigidbody EnsureRigidbody()
        {
            Rigidbody body = GetComponent<Rigidbody>();
            if (body == null)
            {
                body = gameObject.AddComponent<Rigidbody>();
            }

            return body;
        }

        /// <summary>Lets the root rigidbody swing freely (used while the fish hangs from a joint).</summary>
        /// <param name="enabled">True for dynamic physics, false to make it kinematic again.</param>
        public void SetPhysicsActive(bool enabled)
        {
            Rigidbody body = EnsureRigidbody();
            if (enabled)
            {
                body.isKinematic = false;
                body.useGravity = true;
                body.interpolation = RigidbodyInterpolation.Interpolate;
            }
            else
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.useGravity = false;
                body.isKinematic = true;
            }
        }

        /// <summary>Wobbles the fish as if it struggles on the surface.</summary>
        /// <param name="duration">Seconds to wobble. Zero or less wobbles until stopped or destroyed.</param>
        public void PlaySurfaceStruggle(float duration = 0f)
        {
            StopSurfaceStruggle();
            struggleRoutine = StartCoroutine(StruggleRoutine(duration));
        }

        /// <summary>Stops the wobble and restores the pose.</summary>
        public void StopSurfaceStruggle()
        {
            if (struggleRoutine != null)
            {
                StopCoroutine(struggleRoutine);
                struggleRoutine = null;
            }
        }

        private IEnumerator StruggleRoutine(float duration)
        {
            Vector3 basePosition = transform.position;
            Quaternion baseRotation = transform.rotation;
            float elapsed = 0f;

            while (duration <= 0f || elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float wave = Mathf.Sin(elapsed * WobbleSpeed);
                transform.rotation = baseRotation * Quaternion.Euler(0f, wave * WobbleAngleDegrees, wave * WobbleAngleDegrees * 0.5f);
                transform.position = basePosition + Vector3.up * (Mathf.Sin(elapsed * WobbleSpeed * 0.5f) * WobbleBobAmplitude);
                yield return null;
            }

            transform.SetPositionAndRotation(basePosition, baseRotation);
            struggleRoutine = null;
        }
    }
}
