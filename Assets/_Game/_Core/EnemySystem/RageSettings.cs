using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // The monster loop (big monsters and bosses; EnemyDefinition.Rage): damage fills a rage meter; full, it roars and is
    // Enraged (faster, harder hitting) for EnragedTime, then Tired (slow, easy to stagger, weak spots with OpenWhile Tired
    // open) for TiredTime, and the meter starts again. Kinds without it never rage.
    [CreateAssetMenu(fileName = "Rage", menuName = "Aipocalypse/Enemies/Rage Settings")]
    public sealed class RageSettings : ScriptableObject
    {
        [Header("Filling")]
        [Min(0f), Tooltip("Meter gained per share of its max health lost (4 = full after losing a quarter)")] public float GainPerHealthShare = 4f;
        [Min(0f), Tooltip("Meter gained per second while it hunts the player (0 = only damage fills it)")] public float GainPerSecond = 0.01f;
        [Min(0f), Tooltip("Meter gained when one of its parts breaks")] public float GainPerPartBroken = 0.3f;
        [Min(0f), Tooltip("Seconds after a tired spell before the meter fills again")] public float Cooldown = 4f;

        [Header("Enraged")]
        [Min(0f), Tooltip("Seconds it roars on going into a rage (standing, unhurt only if RoarUnhurt)")] public float RoarTime = 1.5f;
        public bool RoarUnhurt;
        [Min(0f)] public float EnragedTime = 20f;
        [Min(0.1f), Tooltip("Attack rate while enraged: shorter warnings and cooldowns above 1")] public float EnragedRate = 1.3f;
        [Min(0f)] public float EnragedDamage = 1.25f;
        [Min(0f)] public float EnragedSpeed = 1.15f;

        [Header("Tired")]
        [Min(0f)] public float TiredTime = 10f;
        [Min(0.1f)] public float TiredRate = 0.6f;
        [Min(0f)] public float TiredSpeed = 0.7f;
        [Min(0f), Tooltip("Stagger power it takes while tired (× its usual)")] public float TiredStaggerTaken = 1.6f;
    }
}
