using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // What a marked spot offers (EnemySpot).
    public enum EnemySpotKind
    {
        // High ground an archer shoots from.
        Perch,
        // Behind something solid: hiding, waiting its turn.
        Cover,
        // Where an ambusher lies in wait.
        Ambush,
        // A flyer's landing ground (FlightSettings).
        Landing,
        // Its home: where it sleeps and goes back to (EcologySettings).
        Lair,
    }

    // A marked spot in the level enemies may use (123, Smart Objects / F.E.A.R.'s): SpotQuery scores it with a bonus for the
    // purposes its kind fits, and one enemy at a time holds it (Claim). Placed by hand or by a setup script; EnemyInstaller
    // collects them on save.
    public sealed class EnemySpot : MonoBehaviour
    {
        [SerializeField] EnemySpotKind _kind = EnemySpotKind.Perch;
        [SerializeField, Min(0.5f), Tooltip("Metres round it that count as on the spot")] float _radius = 1.5f;

        EnemyBrain _holder;

        public EnemySpotKind Kind => _kind;
        public float Radius => _radius;
        public EnemyBrain Holder => _holder != null && !_holder.IsDead && _holder.isActiveAndEnabled ? _holder : null;

        public bool Fits(SpotPurpose purpose) => _kind switch
        {
            EnemySpotKind.Perch => purpose == SpotPurpose.Shoot,
            EnemySpotKind.Cover => purpose == SpotPurpose.Hide || purpose == SpotPurpose.Hold,
            EnemySpotKind.Ambush => purpose == SpotPurpose.Hide || purpose == SpotPurpose.Flank,
            _ => false,
        };

        public bool FreeFor(EnemyBrain brain) => Holder == null || Holder == brain;

        // Holds it for `brain` (others skip it) until Release or the holder dies.
        public bool Claim(EnemyBrain brain)
        {
            if (!FreeFor(brain))
                return false;
            _holder = brain;
            return true;
        }

        public void Release(EnemyBrain brain)
        {
            if (_holder == brain)
                _holder = null;
        }

#if UNITY_EDITOR
        public void Configure(EnemySpotKind kind, float radius)
        {
            _kind = kind;
            _radius = radius;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = _kind switch
            {
                EnemySpotKind.Perch => new Color(1f, 0.6f, 0.1f),
                EnemySpotKind.Cover => new Color(0.3f, 0.7f, 1f),
                EnemySpotKind.Ambush => new Color(0.8f, 0.2f, 0.9f),
                EnemySpotKind.Landing => new Color(0.2f, 1f, 0.4f),
                _ => Color.white,
            };
            Gizmos.DrawWireSphere(transform.position, _radius);
        }
#endif
    }
}
