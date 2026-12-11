using MB13.Aipocalypse.Core.Combat;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // One body's gunshot power this frame (every pellet of a shotgun blast adds up): the hit stop it earns and whether it's a
    // point-blank blast (once a frame). The rules are static so tests can check them.
    public sealed class ShotFrame
    {
        int _frame = -1;
        bool _pointBlankDone;

        // Stagger power of this frame's gunshots so far.
        public float Power { get; private set; }

        // Counts a hit landing on frame `frame`.
        public void Add(in DamageInfo info, int frame)
        {
            if (frame != _frame)
            {
                _frame = frame;
                Power = 0f;
                _pointBlankDone = false;
            }
            if (info.Type == DamageType.Gunshot)
                Power += info.StaggerPower;
        }

        // A blast from up close staggers it outright, once a frame (EnemyBody; never a boss: the caller checks).
        public bool TryPointBlank(in DamageInfo info, Vector3 body, EnemyReactionSettings settings)
        {
            if (_pointBlankDone || info.Type != DamageType.Gunshot || info.Source == null)
                return false;
            if (!IsPointBlank(Power, FlatMath.SqrDistance(body, info.Source.transform.position), settings))
                return false;
            _pointBlankDone = true;
            return true;
        }

        // This frame's gunshots past PointBlankPower from within PointBlankRange of the shooter.
        public static bool IsPointBlank(float power, float sqrDistance, EnemyReactionSettings settings) =>
            settings != null && settings.PointBlank && power >= settings.PointBlankPower
            && sqrDistance <= settings.PointBlankRange * settings.PointBlankRange;

        // Seconds a gunshot freezes the pose: longer the heavier the frame's hits (WeaponHitStop), on top of the hit's own.
        public static float HitStop(float power, EnemyReactionSettings settings) =>
            settings != null && settings.WeaponHitStop
                ? Mathf.Clamp((power - settings.HitStopPowerFloor) * settings.HitStopPerPower, 0f, settings.HitStopPowerMax)
                : 0f;
    }
}
