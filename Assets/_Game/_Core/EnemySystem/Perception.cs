using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // The sense math of an unaware enemy (EnemyBrain.Sense, EnemyHearing): what it can see, how fast it spots, and where it
    // guesses a noise came from. Plain functions so the rules are testable.
    public static class Perception
    {
        // Whether something at `toTarget` (from the eyes, flat) is inside the view cone round `forward` (`angle` degrees wide),
        // or within `feel` metres all round (someone right behind it is felt).
        public static bool InView(Vector3 forward, Vector3 toTarget, float angle, float feel)
        {
            forward.y = 0f;
            toTarget.y = 0f;
            float sqr = toTarget.sqrMagnitude;
            if (sqr <= feel * feel)
                return true;
            if (angle >= 360f || forward.sqrMagnitude < 0.0001f)
                return true;
            return Vector3.Angle(forward, toTarget) <= angle * 0.5f;
        }

        // Share of the spot meter gained per second at `distance`: 1 / the spot time, from `spotTime.x` up close to
        // `spotTime.y` at `range`.
        public static float SpotRate(float distance, float range, Vector2 spotTime)
        {
            float t = range > 0f ? Mathf.Clamp01(distance / range) : 0f;
            return 1f / Mathf.Max(0.05f, Mathf.Lerp(spotTime.x, spotTime.y, t));
        }

        // Spotting speed share for a player crouching (`crouchScale`) in `cover` (0..1) grass (× up to `grassScale` more); 1 standing.
        public static float Concealment(bool crouching, float cover, float crouchScale, float grassScale) =>
            crouching ? crouchScale * Mathf.Lerp(1f, grassScale, Mathf.Clamp01(cover)) : 1f;

        // Spotting speed share for something `toTarget` (flat) off `forward`: 1 straight ahead down to `sideShare` at the edge of
        // the view cone (`angle` degrees wide); 1 within `feel` metres.
        public static float SideFactor(Vector3 forward, Vector3 toTarget, float angle, float feel, float sideShare)
        {
            forward.y = 0f;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude <= feel * feel || forward.sqrMagnitude < 0.0001f || angle <= 0f)
                return 1f;
            return Mathf.Lerp(1f, sideShare, Mathf.Clamp01(Vector3.Angle(forward, toTarget) / (angle * 0.5f)));
        }

        // Where a listener at `listener` guesses a noise from `source` came from: off by up to `errorPerMetre` × the distance
        // (at most `maxError`) in a flat disc. `roll` is two 0..1 numbers (angle, radius).
        public static Vector3 Guess(Vector3 listener, Vector3 source, float errorPerMetre, float maxError, Vector2 roll)
        {
            float error = Mathf.Min(maxError, errorPerMetre * Vector3.Distance(listener, source));
            float angle = roll.x * Mathf.PI * 2f;
            float radius = Mathf.Sqrt(roll.y) * error;
            return source + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
        }
    }
}
