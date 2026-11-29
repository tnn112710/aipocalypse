using UnityEngine;

namespace MB13.Aipocalypse.Core.World
{
    // The farm herd as other systems see it (the dog herds it home and chases sheep). AnimalSystem's AnimalHerd implements
    // it; an optional scene service: callers TryResolve it.
    public interface IHerd
    {
        // Animals switched on and a pen to come home to.
        bool Enabled { get; }
        int Count { get; }
        IHerdAnimal Animal(int index);
        // The pen's position; false without a pen.
        bool TryGetHome(out Vector3 home);
        int CountHome();
        // Rings for the herd: every animal out comes home. False when nothing was out to call.
        bool CallHome();
    }

    public interface IHerdAnimal
    {
        Transform Transform { get; }
        // Metres per second it's moving at.
        float Speed { get; }
        bool IsHome { get; }
        bool Sleeping { get; }
        bool GoingHome { get; }
        // Its kind runs from the dog in play (sheep).
        bool ChasedByDog { get; }
        // Runs (or walks) `distance` m away from `from`.
        void Startle(Vector3 from, float distance, bool run);
        // Hurries on its way home (a dog barking behind it).
        void Hurry();
    }
}
