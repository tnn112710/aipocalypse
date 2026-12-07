using System.Collections.Generic;
using UnityEngine;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.Debugging
{
    // Advances every Creature Lab pedestal once a frame on scaled time, and hands them the lab for their spawns.
    public sealed class ShowcaseTicker : IStartable, ITickable
    {
        readonly IReadOnlyList<CreatureShowcase> _showcases;
        readonly CreatureLab _lab;

        public ShowcaseTicker(IReadOnlyList<CreatureShowcase> showcases, CreatureLab lab)
        {
            _showcases = showcases;
            _lab = lab;
        }

        public void Start()
        {
            foreach (CreatureShowcase showcase in _showcases)
                if (showcase != null)
                    showcase.Bind(_lab);
        }

        public void Tick()
        {
            float deltaTime = Time.deltaTime;
            for (int i = 0; i < _showcases.Count; i++)
                if (_showcases[i] != null)
                    _showcases[i].Advance(deltaTime);
        }
    }
}
