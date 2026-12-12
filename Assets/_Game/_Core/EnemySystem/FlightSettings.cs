using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // A kind that flies (EnemyDefinition.Flight; the prefab needs AirLegs). A pure flyer (CanLand off) stays up; a hybrid
    // takes off and lands by the rules below (a Drake, a dragon boss). Heights are metres above the ground under it, trees
    // and rocks included (AirHeightMap).
    [CreateAssetMenu(fileName = "Flight", menuName = "Aipocalypse/Enemies/Flight Settings")]
    public sealed class FlightSettings : ScriptableObject
    {
        [Header("Flying")]
        [Tooltip("Metres above the ground it cruises at (min, max: picked per life)")] public Vector2 CruiseHeight = new(4f, 7f);
        [Min(0.5f), Tooltip("Metres it keeps above trees and rocks under it")] public float Clearance = 2f;
        [Min(0.1f), Tooltip("Its flying speed × its MoveSpeed stat")] public float SpeedMultiplier = 1.4f;
        [Min(0.1f), Tooltip("m/s² it speeds up, slows down and turns its velocity: low = heavy and swooping, high = darting")]
        public float Acceleration = 9f;
        [Min(10f), Tooltip("Degrees per second it turns its body")] public float TurnSpeed = 220f;
        [Range(0f, 60f), Tooltip("Degrees it banks into a turn")] public float BankAngle = 25f;
        [Min(0f), Tooltip("Metres it bobs up and down while hovering")] public float HoverBob = 0.15f;
        [Min(0.1f)] public float HoverBobRate = 1.3f;
        [Min(0.1f), Tooltip("Its body's radius (gaps, obstacles, crowding)")] public float Radius = 0.6f;
        [Min(0.1f), Tooltip("Seconds ahead it looks for trees and rocks in its way")] public float LookAhead = 0.8f;
        [Tooltip("What it steers round and looks down onto")] public LayerMask Obstacles = 1;

        [Header("Hybrid: taking off and landing")]
        [Tooltip("Off: a pure flyer, never lands (bats, wasps)")] public bool CanLand;
        [Tooltip("It starts its life in the air")] public bool StartsFlying = true;
        [Min(0.1f), Tooltip("Seconds its take-off takes (its Transition_ToFly clip)")] public float TakeOffTime = 1.6f;
        [Min(0.1f), Tooltip("Seconds its landing takes (Transition_ToGround)")] public float LandTime = 1.7f;
        [Min(0f), Tooltip("Seconds it can stay up before it must land; 0 = as long as it likes")] public float Stamina = 25f;
        [Tooltip("Seconds it stays on the ground before it may take off again (min, max)")] public Vector2 GroundTime = new(8f, 14f);
        [Range(0f, 1f), Tooltip("Takes off once its health share falls below this (0 = never for that reason)")] public float TakeOffBelowHealth = 0.6f;
        [Min(0f), Tooltip("Takes off when its target stands this many metres above it and out of reach (on a rock); 0 = never")]
        public float TakeOffWhenTargetAbove = 2.5f;
        [Tooltip("Takes off when it goes into a rage (RageSettings)")] public bool TakeOffWhenEnraged = true;
        [Tooltip("Lands when tired (RageSettings) — the window to punish it")] public bool LandWhenTired = true;
        [Min(0f), Tooltip("Metres from its target it lands")] public float LandDistance = 7f;

        [Header("Falling")]
        [Min(1f), Tooltip("m/s² it falls when it dies or its wing breaks in the air")] public float FallGravity = 22f;
        [Min(0f), Tooltip("Seconds it lies stunned after a crash (its wing broke in the air): a big damage window")] public float CrashStun = 4f;
    }
}
