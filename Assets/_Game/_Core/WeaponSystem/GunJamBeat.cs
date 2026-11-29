using MB13.Aipocalypse.Core.EquipmentSystem;

namespace MB13.Aipocalypse.Core.WeaponSystem
{
    public enum GunJamBeatKind { Jammed, DryFire, Slap, Punch, Miss }

    // Presentation beats of a jam and its repair, for camera and screen feedback. Published and heard inside WeaponSystem.
    public readonly struct GunJamBeat
    {
        public readonly IEquipmentOwner Owner;
        public readonly GunJamBeatKind Kind;

        public GunJamBeat(IEquipmentOwner owner, GunJamBeatKind kind)
        {
            Owner = owner;
            Kind = kind;
        }
    }
}
