using UnityEngine;

namespace MB13.Aipocalypse.Core.Interaction
{
    // Something at home that greets a visitor coming close (the robots wave at the dog). An optional scene service: callers
    // TryResolve it.
    public interface IVisitorGreeter
    {
        // The greeter within `range` of `at` that greeted the visitor, or null when none was free.
        Transform TryGreet(Vector3 at, float range, float now);
    }
}
