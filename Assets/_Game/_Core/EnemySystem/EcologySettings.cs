using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // A kind's place in the world (129, 147): its faction, the ground round where it spawned it calls home, how far it follows
    // the player from there, calming down (forgets, heals, walks home) once it has been out too long, and when it sleeps.
    [CreateAssetMenu(fileName = "Ecology", menuName = "Aipocalypse/Enemies/Ecology Settings")]
    public sealed class EcologySettings : ScriptableObject
    {
        public EnemyFaction Faction;
        [Min(0f), Tooltip("Metres from home it follows a hunt before it starts losing interest; 0 = no leash")] public float Leash = 45f;
        [Min(0f), Tooltip("Seconds past its leash before it gives up and goes home")] public float LeashGrace = 4f;
        [Range(0f, 0.5f), Tooltip("Share of its max health it heals per second while it calms down and walks home")]
        public float CalmHealPerSecond = 0.04f;
        [Tooltip("Hours it sleeps (from, to; wraps past midnight: 22 to 5); x = y: never")] public Vector2 SleepHours = new(0f, 0f);
        [Range(0f, 1f), Tooltip("Its spot range while asleep (× its own): a loud shot or a hit still wakes it")] public float SleepSpotShare = 0.3f;

        public bool AsleepAt(float hour)
        {
            float from = SleepHours.x, to = SleepHours.y;
            if (Mathf.Approximately(from, to))
                return false;
            return from < to ? hour >= from && hour < to : hour >= from || hour < to;
        }
    }
}
