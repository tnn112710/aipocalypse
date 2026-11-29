using MB13.Aipocalypse.Core.EquipmentSystem;

namespace MB13.Aipocalypse.Core.WeaponSystem
{
    public readonly struct GunRepairCompleted
    {
        public readonly IEquipmentOwner Owner;
        public readonly bool QteSuccess;

        public GunRepairCompleted(IEquipmentOwner owner, bool qteSuccess)
        {
            Owner = owner;
            QteSuccess = qteSuccess;
        }
    }
}
