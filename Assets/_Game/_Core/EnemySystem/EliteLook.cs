using System;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // An elite wears another colour of its model (the pack's colour prefabs: user, 2026-12-11), on top of its scale and eyes:
    // each listed renderer swaps to its elite materials while the brain marks it elite, and back. Filled by
    // AgentScripts/Enemies/EliteLooks.cs; no Update.
    public sealed class EliteLook : MonoBehaviour
    {
        [Serializable]
        public struct Swap
        {
            public Renderer Renderer;
            public Material[] Elite;
        }

        [SerializeField] Swap[] _swaps = Array.Empty<Swap>();

        Material[][] _normal;

        public int Count => _swaps.Length;

        public void Apply(bool elite)
        {
            if (_normal == null)
            {
                _normal = new Material[_swaps.Length][];
                for (int i = 0; i < _swaps.Length; i++)
                    _normal[i] = _swaps[i].Renderer != null ? _swaps[i].Renderer.sharedMaterials : null;
            }
            for (int i = 0; i < _swaps.Length; i++)
            {
                Renderer renderer = _swaps[i].Renderer;
                Material[] materials = elite ? _swaps[i].Elite : _normal[i];
                if (renderer != null && materials != null && materials.Length > 0)
                    renderer.sharedMaterials = materials;
            }
        }
    }
}
