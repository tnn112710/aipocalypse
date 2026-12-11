using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // A heavy kill throws the body's visual up on an arc and tips it away from the shot (EnemyReactionSettings Tumble*): the
    // visual only, the agent slides with the knockback below it. Advanced by EnemyBody while it lies.
    public sealed class DeathTumble
    {
        readonly Transform _visual;
        readonly Vector3 _rest;
        float _left, _air, _lift;
        Vector3 _axis;
        Quaternion _rotation;

        public DeathTumble(Transform visual, Vector3 rest)
        {
            _visual = visual;
            _rest = rest;
        }

        public bool Active => _left > 0f;

        // Power of a killing hit: its stagger power (a blast's pellets added up) times the square root of the kind's push
        // scale, so heavier kinds take more to throw (Medium 0.71, Heavy 0.39, a boss never).
        public static float KillPower(float power, float pushScale) => power * Mathf.Sqrt(Mathf.Max(0f, pushScale));

        // Upward speed (m/s) a kill of `killPower` throws the body at; 0 = no tumble.
        public static float Lift(float killPower, EnemyReactionSettings settings) =>
            settings == null || !settings.Tumble || killPower < settings.TumblePower ? 0f : Mathf.Min(killPower * settings.TumbleLift, settings.TumbleMaxLift);

        // Starts the arc when the kill was heavy enough; `pushed` is the knockback's direction in the body's local space.
        public void Start(float killPower, Vector3 pushed, EnemyReactionSettings settings)
        {
            _left = 0f;
            float lift = Lift(killPower, settings);
            if (lift <= 0f || _visual == null)
                return;
            _lift = lift;
            _air = 2f * lift / Mathf.Abs(Physics.gravity.y);
            _left = _air;
            _axis = Vector3.Cross(Vector3.up, pushed).normalized;
            _rotation = _visual.localRotation;
        }

        public void Advance(float deltaTime, float tilt, float bodyScale)
        {
            if (_left <= 0f)
                return;
            _left = Mathf.Max(0f, _left - deltaTime);
            float t = _air - _left;
            float height = Mathf.Max(0f, _lift * t - 0.5f * Mathf.Abs(Physics.gravity.y) * t * t);
            _visual.localPosition = _rest + Vector3.up * (height / Mathf.Max(bodyScale, 0.01f));
            _visual.localRotation = Quaternion.AngleAxis(Mathf.Sin(Mathf.PI * t / _air) * tilt, _axis) * _rotation;
            if (_left <= 0f)
                Stop();
        }

        // Back upright where it started (landed, or revived mid-air).
        public void Stop()
        {
            if (_visual != null && _air > 0f)
            {
                _visual.localPosition = _rest;
                _visual.localRotation = _rotation;
            }
            _left = 0f;
            _air = 0f;
        }
    }
}
