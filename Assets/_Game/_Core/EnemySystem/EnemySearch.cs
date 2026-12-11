using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Where an enemy looks for the player and for how long (EnemyBrain): the spot, the search's end and hurry, the stare
    // towards a fresh noise, and the one later recheck of a spot a search gave up on. Plain state on the caller's clock.
    public sealed class EnemySearch
    {
        float _end;
        // A search that ran out brings it back once, later, to check the spot; 0 = none planned.
        float _recheckAt;
        Vector3 _recheckPoint;

        // Where it last saw the player, or heard their shot, or felt their hit: where a search goes.
        public Vector3 LastKnown { get; set; }
        // Searching hurriedly (shot at, hit, a neighbour's call): it runs to the spot instead of walking.
        public bool Urgent { get; private set; }
        // Bumped each time the spot moves during a search (a new noise), so SearchLastKnown sets off again.
        public int Version { get; private set; }
        // Time.time until which it stands and stares towards a fresh noise before going to search it.
        public float StareUntil { get; private set; }
        // The search under way is the recheck: giving it up plans no other.
        public bool Rechecking { get; private set; }

        public bool IsActive(float now) => _end > 0f && now < _end;

        // Searches `point` until now + `time`. A fresh search first stares that way until now + `stare`; a running one only
        // moves the spot (and stays urgent once it was).
        public void Begin(Vector3 point, bool urgent, float now, float time, float stare)
        {
            bool fresh = !IsActive(now);
            LastKnown = point;
            _end = now + time;
            Urgent = urgent || (!fresh && Urgent);
            Version++;
            if (fresh)
                StareUntil = now + stare;
        }

        // Lost sight of the player: searches round LastKnown until now + `time`, without staring first.
        public void Extend(float now, float time) => _end = now + time;

        public void End()
        {
            _end = 0f;
            Urgent = false;
        }

        // Ran out without finding the player: ends, and with `comeBack` plans to check the spot again at now + `delay` (never
        // after the recheck itself).
        public void GiveUp(float now, bool comeBack, float delay)
        {
            End();
            if (Rechecking || !comeBack)
            {
                Rechecking = false;
                return;
            }
            _recheckAt = now + delay;
            _recheckPoint = LastKnown;
        }

        // The planned recheck is due: hands its spot over once. With `canSearch` false (it is busy) the recheck is dropped.
        public bool TakeRecheck(float now, bool canSearch, out Vector3 point)
        {
            point = _recheckPoint;
            if (_recheckAt <= 0f || now < _recheckAt)
                return false;
            _recheckAt = 0f;
            if (!canSearch)
                return false;
            Rechecking = true;
            return true;
        }

        // Spotted the player: no search, no stare, no recheck.
        public void Found()
        {
            End();
            StareUntil = 0f;
            _recheckAt = 0f;
            Rechecking = false;
        }

        // A new life.
        public void Reset()
        {
            Found();
            Version = 0;
        }
    }
}
