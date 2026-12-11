using System;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Events;
using MB13.Aipocalypse.Core.WeaponSystem;
using MessagePipe;
using Unity.Profiling;

namespace MB13.Aipocalypse.Core.PlayerSystem
{
    // Kills pay out by how they were made (J7): a finisher gives health back, a melee or shove kill gives rounds for the gun in
    // hand (or the first gun carried). Only this player's kills.
    public sealed class PlayerKillPayout : IDisposable
    {
        readonly Player _player;
        readonly PlayerCombatTuning _tuning;
        readonly IDisposable _subscription;

        public PlayerKillPayout(Player player, PlayerCombatTuning tuning, ISubscriber<DamageDealt> dealt)
        {
            _player = player;
            _tuning = tuning;
            _subscription = dealt.Subscribe(OnDealt, e => e.Result.Killed && e.Info.Source == player.gameObject && !ReferenceEquals(e.Target, player));
        }

        static readonly ProfilerMarker KillMarker = new("Aipocalypse.PlayerKillPayout.OnKill");

        void OnDealt(DamageDealt hit)
        {
            using var _ = KillMarker.Auto();
            if (hit.Info.Type == DamageType.Finisher)
                _player.Health?.Heal(_tuning.FinisherHeal);
            else if (hit.Info.Type is DamageType.Melee or DamageType.Shove && _tuning.MeleeKillAmmo > 0 && AmmoFor() is { } ammo)
                _player.Ammo?.Add(ammo, _tuning.MeleeKillAmmo);
        }

        AmmoType AmmoFor()
        {
            if (_player.HeldItem is HeldGun held && held.Gun != null)
                return held.Gun.Item.Gun.Magazine.AmmoType;
            var hotbar = _player.Equipment?.Inventory.Hotbar;
            if (hotbar != null)
                for (int i = 0; i < hotbar.Count; i++)
                    if (hotbar[i] is GunInstance gun)
                        return gun.Gun.Magazine.AmmoType;
            return null;
        }

        public void Dispose() => _subscription.Dispose();
    }
}
