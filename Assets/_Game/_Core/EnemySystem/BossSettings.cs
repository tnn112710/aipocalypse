using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // A boss's fight in phases (F10), on top of its kind's attacks: each phase starts when its health falls below a share, with
    // a roar it can't be hurt through (the phase change reads, and burst damage can't skip a phase), may call adds, limits it
    // to some of its attacks and speeds them up. Its name and health show on the boss bar (BossBarHud).
    [CreateAssetMenu(fileName = "Boss", menuName = "Aipocalypse/Enemies/Boss Settings")]
    public sealed class BossSettings : ScriptableObject
    {
        [Serializable]
        public sealed class Phase
        {
            public string Name = "Phase";
            [Range(0f, 1f), Tooltip("It enters this phase when its health share falls below this (the first phase: 1)")]
            public float StartsBelow = 1f;
            [Tooltip("Attacks it may use in this phase, by EnemyAttack.Name; empty = all")] public List<string> Attacks = new();
            [Min(0.1f), Tooltip("Attack rate: shorter warnings and cooldowns above 1")] public float AttackRate = 1f;
            [Min(0f), Tooltip("Seconds it roars on entering the phase, unhurt and standing (0 = no roar)")] public float RoarTime = 1.8f;
            [Tooltip("Adds it calls on entering the phase; empty = none")] public EnemySpawnCard Adds;
            [Min(0)] public int AddCount;
        }

        [Tooltip("Its name on the boss bar (the Creatures table)")] public LocalizedString Title;
        [Tooltip("In order of falling health")] public List<Phase> Phases = new();
        [Min(0f), Tooltip("Metres from the player within which its bar shows once it has noticed them")] public float BarRange = 60f;
        [Min(0f), Tooltip("Metres from it the adds arrive")] public float AddsRadius = 6f;
    }
}
