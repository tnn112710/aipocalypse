using UnityEngine;

namespace MB13.Aipocalypse.Core.WeaponSystem
{
    // Whoever holds a gun: where its ammo comes from and how it aims.
    public interface IGunUser : IWeaponUser
    {
        AmmoReserve Ammo { get; }
        AimOrigin AimFrom { get; }
        // Scales the spread while airborne: 1 = normal, lower = steadier.
        float AirSpreadScale { get; }
        // Recoil multiplier from fatigue: 1 = fresh, higher = shakier.
        float FatigueRecoilScale { get; }
        // Scales the hip wobble: 1 = normal, lower = steadier hands (skills; a sanity effect can plug in here).
        float SteadinessScale { get; }
        // Raising the sights while the trigger is held: default = can't.
        AimWhileFiring AimWhileFiring { get; }
        // Where the crosshair is, as a turn from the eye's forward (aim sway). Camera and muzzle-to-crosshair shots follow it.
        Quaternion AimOffset { get; }
        // How dark it is where the holder stands: 0 by day (or with no time of day) to 1 at night. Tracers glow brighter.
        float Darkness { get; }
    }
}
