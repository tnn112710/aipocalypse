using System.Collections.Generic;
using UnityEngine;

namespace DistantLands.Cozy
{
    [ExecuteAlways]
    public class CozyCloudLight : MonoBehaviour
    {
        [SerializeField]
        private Color color = Color.white;
        public Color Color => color;
        [SerializeField]
        private float range = 10;
        public float Range => range;
        [SerializeField]
        private float intensity = 1;
        public float Intensity => intensity;

        public static List<CozyCloudLight> ActiveLights => activeLights ?? new();
        private static List<CozyCloudLight> activeLights;

        void OnEnable()
        {
            activeLights ??= new();
            activeLights.Add(this);
        }

        void OnDisable()
        {
            activeLights.Remove(this);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = color;
            Gizmos.DrawWireSphere(transform.position, range * 100);
        }
    }
}
