using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Whether an enemy knows the player is there. Unaware, it fills a spot meter while it has the player in view (the rate
    // comes from its brain: distance, cone, suspicion) and notices at a full meter; the meter fades out of view. A raid
    // order or a cheat notices at once. Aware, it keeps them while it sees them and forgets after LoseSightTime without.
    public sealed class Awareness
    {
        // Seconds a full meter takes to drain again once the player is out of view.
        const float SpotFade = 2.5f;

        float _lastSight;

        public bool Alerted { get; private set; }
        // How far it got towards spotting the player (0..1; it notices at 1).
        public float Spotting { get; private set; }

        public void Reset()
        {
            Alerted = false;
            Spotting = 0f;
        }

        // Notices at once (a raid order, a cheat), or, already aware, keeps looking for at least LoseSightTime. True when it
        // didn't know before.
        public bool Notice(float now)
        {
            _lastSight = now;
            Spotting = 1f;
            if (Alerted)
                return false;
            Alerted = true;
            return true;
        }

        // One sense: `sees` = the player is in view with a clear line; spotting is instant. See the rate overload.
        public int Sense(bool sees, float now, float loseSightTime) => Sense(sees ? float.PositiveInfinity : 0f, 0f, now, loseSightTime);

        // One sense `deltaTime` after the last: `spotRate` = share of the meter gained per second while the player is in view
        // (0 = out of view). Returns -1 when it just lost them, 1 when it just noticed them, 0 otherwise.
        public int Sense(float spotRate, float deltaTime, float now, float loseSightTime)
        {
            if (Alerted)
            {
                if (spotRate > 0f)
                {
                    _lastSight = now;
                    return 0;
                }
                if (now - _lastSight < loseSightTime)
                    return 0;
                Reset();
                return -1;
            }
            if (spotRate <= 0f)
            {
                Spotting = Mathf.Max(0f, Spotting - deltaTime / SpotFade);
                return 0;
            }
            Spotting += float.IsPositiveInfinity(spotRate) ? 1f : spotRate * deltaTime;
            if (Spotting < 1f)
                return 0;
            return Notice(now) ? 1 : 0;
        }
    }
}
