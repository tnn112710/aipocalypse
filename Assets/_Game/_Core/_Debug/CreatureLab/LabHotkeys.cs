using System;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Input;
using VContainer;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.Debugging
{
    // The Creature Lab's keys (Prototype_Functionalities only; editor and cheat builds): K clears the fight area, L takes the player back
    // to the start. These are the Debug map's kill / revive keys: PlayerCheats leaves them to the lab while it's in the scene.
    public sealed class LabHotkeys : IStartable, ITickable, IDisposable
    {
        readonly CreatureLab _lab;
        readonly InputService _input;
        readonly ScreenLog _log;
        readonly PlayerCheats _cheats;

        public LabHotkeys(CreatureLab lab, InputService input, ScreenLog log, IObjectResolver resolver)
        {
            _lab = lab;
            _input = input;
            _log = log;
            resolver.TryResolve(out _cheats);
        }

        void IStartable.Start()
        {
            if (_cheats != null)
                _cheats.KeysTakenBy = this;
        }

        void ITickable.Tick()
        {
            if (_input.IsUIRequested)
                return;
            if (_input.DebugKillPlayerPressed)
                _log.Print(_lab.Clear().Message);
            if (_input.DebugRevivePlayerPressed)
                _log.Print(_lab.Home().Message);
        }

        public void Dispose()
        {
            if (_cheats != null && ReferenceEquals(_cheats.KeysTakenBy, this))
                _cheats.KeysTakenBy = null;
        }
    }
}
