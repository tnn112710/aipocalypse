using System.Collections.Generic;
using UnityEngine;

namespace DistantLands.Cozy
{
    public enum VolumeShape { Sphere = 0, Box = 1, Texture3D = 2 }
    public enum VolumeOperation { Add = 0, Subtract = 1 }

    [ExecuteAlways]
    public class CloudVolume : MonoBehaviour
    {
        [SerializeField]
        private VolumeShape shape = VolumeShape.Sphere;
        [SerializeField]
        private VolumeOperation operation = VolumeOperation.Add;
        [Tooltip("Distance in world units used to soften the volume's effect from its surface.")]
        [Min(0)]
        [SerializeField]
        private float blend = 0f;

        [SerializeField]
        private Texture3D sdfTexture;
        [SerializeField]
        private float maxDistance = 0.5f;

        /// <summary>
        /// Lower order volumes are evaluated first.
        /// </summary>
        [Tooltip("Lower order volumes are evaluated first.")]
        public int order = 0;

        static readonly List<CloudVolume> Volumes = new List<CloudVolume>();
        void OnEnable() { Volumes.Add(this); UploadAll(); }
        void OnDisable() { Volumes.Remove(this); UploadAll(); }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = operation == VolumeOperation.Add ? Color.green : Color.red;
            if (shape == VolumeShape.Sphere) Gizmos.DrawWireSphere(Vector3.zero, 1f);
            else Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
        }

        public const int MaxVolumes = 16;
        const int MaxTextures = 4;

        static readonly Matrix4x4[] transforms = new Matrix4x4[MaxVolumes];
        static readonly Vector4[] data = new Vector4[MaxVolumes];
        static readonly Vector4[] data2 = new Vector4[MaxVolumes];
        static readonly int idCount = Shader.PropertyToID("CZY_CloudVolumeCount");
        static readonly int idTransforms = Shader.PropertyToID("CZY_CloudVolumeTransforms");
        static readonly int idData = Shader.PropertyToID("CZY_CloudVolumeData");
        static readonly int idData2 = Shader.PropertyToID("CZY_CloudVolumeData2");
        static readonly int[] idTex =
        {
            Shader.PropertyToID("CZY_SDFTexture0"), Shader.PropertyToID("CZY_SDFTexture1"),
            Shader.PropertyToID("CZY_SDFTexture2"), Shader.PropertyToID("CZY_SDFTexture3")
        };
        
        public static void UploadAll()
        {
            Volumes.Sort((a, b) => a.order.CompareTo(b.order));

            var texSlots = new List<Texture3D>();
            int count = 0;
            foreach (var v in Volumes)
            {
                if (count >= MaxVolumes) break;

                int slot = 0;
                if (v.shape == VolumeShape.Texture3D)
                {
                    if (v.sdfTexture == null) continue;
                    slot = texSlots.IndexOf(v.sdfTexture);
                    if (slot < 0)
                    {
                        if (texSlots.Count >= MaxTextures) continue;
                        texSlots.Add(v.sdfTexture);
                        slot = texSlots.Count - 1;
                    }
                }

                Transform t = v.transform;
                Vector3 s = t.lossyScale;
                float minScale = Mathf.Max(Mathf.Min(Mathf.Abs(s.x), Mathf.Min(Mathf.Abs(s.y), Mathf.Abs(s.z))), 1e-5f);

                transforms[count] = t.worldToLocalMatrix;
                data[count] = new Vector4((int)v.shape, (int)v.operation, v.blend, 0);
                data2[count] = new Vector4(minScale, slot, v.maxDistance, 0);
                count++;
            }

            Shader.SetGlobalInt(idCount, count);
            Shader.SetGlobalMatrixArray(idTransforms, transforms);
            Shader.SetGlobalVectorArray(idData, data);
            Shader.SetGlobalVectorArray(idData2, data2);
            for (int i = 0; i < MaxTextures; i++)
                if (i < texSlots.Count) Shader.SetGlobalTexture(idTex[i], texSlots[i]);
        }

        void LateUpdate()
        {
            if (Volumes.Count > 0 && Volumes[0] == this) UploadAll();
        }
    }
}