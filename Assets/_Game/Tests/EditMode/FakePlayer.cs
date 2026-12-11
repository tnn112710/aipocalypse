using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Entities;
using MB13.Aipocalypse.Core.EquipmentSystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Core.PlayerSystem.Needs;
using MB13.Aipocalypse.Core.Stats;
using MB13.Aipocalypse.Core.WeaponSystem;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    // An IPlayer for services that only need the respawn and sequence steps (no body, no parts).
    sealed class FakePlayer : IPlayer
    {
        public int MovedToSpawn;
        public int Teleports;
        public int SequencesStopped;
        public bool IsDead { get; set; }
        public bool InSequence { get; set; }
        public bool SequenceSettled { get; set; }
        public Transform Transform => null;
        public Health Health => null;
        public Stamina Stamina => null;
        public Equipment Equipment => null;
        public AmmoReserve Ammo => null;
        public HeldItem HeldItem => null;
        public T Part<T>() where T : class => null;
        public CarryLoad Load => default;
        public int LoadRefusals => 0;
        public float Darkness => 0f;
        public float ExtraLoad { get; set; }
        public IMeter Meter(PlayerMeterId id) => null;
        public bool IsSprinting => false;
        public bool IsCrouching => false;
        public float Cover => 0f;
        public Vector2 CrosshairPosition => default;
        public float CrosshairSpread => 0f;
        public Vector3 SpawnPosition => default;
        public Transform View => null;
        public bool Invulnerable { get; set; }
        public bool IgnoredByEnemies { get; set; }
        public IPlayerIntentSource IntentSource { get; set; }
        public bool ShowMovementReadout { get; set; }
        public TargetKind Kind => TargetKind.Player;
        public bool IsTargetable => !IsDead;
        public DamageResult TakeDamage(in DamageInfo info) => default;
        public void PlaySequence(PoseSequence sequence, Transform anchor = null) => InSequence = true;
        public void StopSequence()
        {
            InSequence = false;
            SequencesStopped++;
        }
        public void Teleport(Vector3 position, float yaw) => Teleports++;
        public void MoveToSpawn() => MovedToSpawn++;
        public void Revive() => IsDead = false;
        public void ThrowAway(ItemInstance item) { }
    }
}
