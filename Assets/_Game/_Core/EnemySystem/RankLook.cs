using System;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // A ranked kind's colour per rank (the pack's colour prefabs; user, 2026-12-12: green I, blue II, red III, red always the
    // top rank): each listed renderer (body, armour, weapon) wears that rank's materials. Applied by the brain each life;
    // filled by AgentScripts/Enemies/RankLooks.cs. The top rank also shows its aura (user, 2026-12-12: item 91: a rank III's
    // drifting spores), so the dangerous one stands out in a group or the dark. No Update.
    public sealed class RankLook : MonoBehaviour
    {
        [Serializable]
        public struct Swap
        {
            public Renderer Renderer;
            [Tooltip("Materials for ranks I, II, III, one renderer's full material list each")] public Materials[] Ranks;
        }

        [Serializable]
        public struct Materials
        {
            public Material[] List;
        }

        [SerializeField] Swap[] _swaps = Array.Empty<Swap>();
        [SerializeField, Tooltip("Shown at the top rank only (EnemyRankSettings.Count): a looping effect on the body; empty = none")]
        GameObject _topRankAura;

        public int Count => _swaps.Length;
        public GameObject TopRankAura => _topRankAura;

        // 1-based rank.
        public void Apply(int rank)
        {
            if (_topRankAura != null)
                _topRankAura.SetActive(rank >= EnemyRankSettings.Count);
            int index = rank - 1;
            foreach (Swap swap in _swaps)
            {
                if (swap.Renderer == null || swap.Ranks == null || index < 0 || index >= swap.Ranks.Length)
                    continue;
                Material[] materials = swap.Ranks[index].List;
                if (materials != null && materials.Length > 0)
                    swap.Renderer.sharedMaterials = materials;
            }
        }

        // Materials of `rendererName` for `rank`, or null (the Creature Lab's pedestals colour their bare models with it).
        public Material[] For(string rendererName, int rank)
        {
            foreach (Swap swap in _swaps)
                if (swap.Renderer != null && swap.Renderer.name == rendererName && swap.Ranks != null && rank >= 1 && rank <= swap.Ranks.Length)
                    return swap.Ranks[rank - 1].List;
            return null;
        }
    }
}
