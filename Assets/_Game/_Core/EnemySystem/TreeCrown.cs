using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // A tree's crown for flyers (156): a cylinder of leaves that hides what's under it from eyes above and that flyers keep
    // above (AirHeightMap). On a scene tree (the Creature Lab's); terrain trees are read from the terrain.
    public sealed class TreeCrown : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] float _radius = 3f;
        [SerializeField, Min(0f), Tooltip("Metres above its root where the leaves start")] float _bottom = 2.5f;
        [SerializeField, Min(0f), Tooltip("Metres above its root where they end")] float _top = 8f;

        public float Radius => _radius * transform.lossyScale.x;
        public float Bottom => transform.position.y + _bottom * transform.lossyScale.y;
        public float Top => transform.position.y + _top * transform.lossyScale.y;

#if UNITY_EDITOR
        public void Configure(float radius, float bottom, float top)
        {
            _radius = radius;
            _bottom = bottom;
            _top = top;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.8f, 0.3f, 0.6f);
            Vector3 centre = new(transform.position.x, (Bottom + Top) * 0.5f, transform.position.z);
            Gizmos.DrawWireCube(centre, new Vector3(Radius * 2f, Top - Bottom, Radius * 2f));
        }
#endif
    }
}
