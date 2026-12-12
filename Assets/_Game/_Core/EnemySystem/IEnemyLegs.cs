using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // How an enemy gets about (EnemyBrain.Legs), so tasks work for any body: EnemyMover walks the A* navmesh; AirLegs flies at
    // a height above the ground. A hybrid has both and its brain switches between them (FlightSettings). Like RobotSystem's
    // IRobotLegs.
    public interface IEnemyLegs
    {
        // Off the ground right now: dropping off a ledge, or flying.
        bool Airborne { get; }
        // Where it started (wander circles round it), or where Rehome last put it.
        Vector3 Home { get; }
        void Rehome();
        bool Arrived { get; }
        bool TimedOut { get; }
        // The last MoveTo is over: arrived or timed out.
        bool Settled { get; }
        // World velocity (m/s), for animation.
        Vector3 Velocity { get; }
        // How fast it carries itself (its legs or wings), not a push.
        float OwnSpeed { get; }
        // Its body's radius: whether it fits through a gap.
        float Radius { get; }
        // The ground it may roam (SpawnOrders.Territory); null = anywhere.
        Bounds? Territory { get; set; }
        void Teleport(Vector3 position);
        void SetSpeed(float speed);
        // Shoves it by `delta` on top of its own moving (a lunge, a knockback).
        void Push(Vector3 delta);
        // A point it can reach within `radius` of `center`, at least `minDistance` from where it is.
        bool TryFindDestination(Vector3 center, float radius, float minDistance, int attempts, out Vector3 destination);
        // Sets off; TimedOut turns true after `timeout` seconds.
        void MoveTo(Vector3 destination, float timeout);
        // Goes to `destination` and ends up facing `facing`.
        void MoveTo(Vector3 destination, Vector3 facing, float timeout);
        // Whether it could get to `point` (within `tolerance` across) from where it is.
        bool CanReach(Vector3 point, float tolerance, out Vector3 onMesh);
        // The ground under `point` when there is some within `tolerance` of it.
        bool OnGround(Vector3 point, float tolerance, out Vector3 onMesh);
        // Keeps its body turned to `point` while it moves (backing off, circling).
        void KeepFacing(Vector3 point);
        void StopFacing();
        bool KeepsFacing { get; }
        // Stays where it is and turns towards `point`.
        void Face(Vector3 point);
        // Dead: others go through the body.
        void StopAvoiding();
        void Halt();
    }
}
