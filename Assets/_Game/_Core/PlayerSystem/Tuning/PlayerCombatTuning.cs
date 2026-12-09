using Ami.BroAudio;
using UnityEngine;

namespace MB13.Aipocalypse.Core.PlayerSystem
{
    // The player's close-quarters moves and what kills pay back (PlayerShove, PlayerKillPayout). Optional on PlayerTuning: none
    // = no shove, no finisher, no payouts, and the melee key just draws the melee weapon.
    [CreateAssetMenu(fileName = "PlayerCombatTuning", menuName = "Aipocalypse/Player/Combat Tuning")]
    public sealed class PlayerCombatTuning : ScriptableObject
    {
        [Header("Shove (tap the melee key with a gun in hand)")]
        [Min(0f), Tooltip("Seconds the melee key must be held to draw the melee weapon instead of shoving")] public float HoldToDraw = 0.3f;
        [Min(0.5f), Tooltip("Metres in front it reaches")] public float Range = 2.2f;
        [Range(10f, 180f), Tooltip("Degrees in front it covers")] public float Arc = 80f;
        [Min(0f)] public float Damage = 8f;
        [Min(0f), Tooltip("Push (N·s) on what it hits: a light enemy slides about a metre")] public float Push = 9f;
        [Min(0f), Tooltip("Stagger power (an AK round = 1): enough to stagger a light enemy")] public float Stagger = 11f;
        [Min(0f), Tooltip("Stamina it costs")] public float StaminaCost = 15f;
        [Min(0f), Tooltip("Seconds before the next shove")] public float Cooldown = 0.8f;
        [Min(0f), Tooltip("Degrees the view dips forward with it")] public float ViewPunch = 2.5f;
        [Tooltip("What can be shoved")] public LayerMask Layers = 1 << 23;
        public SoundID SwingSound;
        public SoundID HitSound;

        [Header("Finisher (the shove on a staggered, glowing enemy)")]
        [Min(0f), Tooltip("Damage of the finishing blow: it kills a weakened enemy outright")] public float FinisherDamage = 150f;
        [Min(0f)] public float FinisherPush = 14f;

        [Header("Kill payouts (PlayerKillPayout)")]
        [Min(0f), Tooltip("Health a finisher kill gives back")] public float FinisherHeal = 20f;
        [Min(0), Tooltip("Rounds of the gun in hand (or the first gun carried) a melee or shove kill gives")] public int MeleeKillAmmo = 15;
    }
}
