using MB13.Aipocalypse.Core.Effects;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // A patch of ground that hurts the player standing in it for a while (a spore cloud): left by an enemy's death
    // (EnemyDefinition.DeathHazard) or by a blow (EnemyAttack.Hazard), run by HazardField.
    [CreateAssetMenu(menuName = "Aipocalypse/Enemies/Ground Hazard")]
    public sealed class GroundHazard : ScriptableObject
    {
        [Min(0.1f), Tooltip("Metres round its centre it hurts (on the ground plane)")] public float Radius = 2f;
        [Min(0.1f), Tooltip("Metres above and below its centre it reaches")] public float Height = 2f;
        [Min(0.1f), Tooltip("Seconds it lasts")] public float Duration = 4f;
        [Min(0f), Tooltip("Seconds after it appears before it hurts: the bloom you see coming and can step out of")] public float Delay = 0.5f;
        [Min(0f), Tooltip("Damage a second to the player inside it")] public float DamagePerSecond = 6f;
        [Min(0.05f), Tooltip("Seconds between two bites of damage")] public float TickInterval = 0.5f;
        [Tooltip("The cloud you see, alive for Duration (its PooledEffect lifetime is overridden)")] public PooledEffect Visual;
    }
}
