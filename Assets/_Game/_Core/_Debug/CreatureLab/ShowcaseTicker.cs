using System.Collections.Generic;
using MB13.Aipocalypse.Core.Effects;
using MB13.Aipocalypse.Core.PlayerSystem;
using UnityEngine;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.Debugging
{
    // Advances every Creature Lab pedestal once a frame on scaled time (with where the player stands, for their swing at one too
    // close), and hands them the lab for their spawns and the effect pool for their hit effects.
    public sealed class ShowcaseTicker : IStartable, ITickable
    {
        readonly IReadOnlyList<CreatureShowcase> _showcases;
        readonly CreatureLab _lab;
        readonly EffectPool _effects;
        readonly PlayerRegistry _players;

        public ShowcaseTicker(IReadOnlyList<CreatureShowcase> showcases, CreatureLab lab, EffectPool effects, PlayerRegistry players)
        {
            _showcases = showcases;
            _lab = lab;
            _effects = effects;
            _players = players;
        }

        public void Start()
        {
            foreach (CreatureShowcase showcase in _showcases)
                if (showcase != null)
                    showcase.Bind(_lab, _effects);
        }

        public void Tick()
        {
            float deltaTime = Time.deltaTime;
            Vector3? player = _players.Current is { IsDead: false } current ? current.Transform.position : null;
            for (int i = 0; i < _showcases.Count; i++)
                if (_showcases[i] != null)
                    _showcases[i].Advance(deltaTime, player);
        }
    }
}
