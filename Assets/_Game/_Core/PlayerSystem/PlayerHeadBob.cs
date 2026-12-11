using System;
using UnityEngine;

namespace MB13.Aipocalypse.Core.PlayerSystem
{
    // Procedural head motion (through the camera rig): footstep bob driven by distance travelled, a spring dip on landing and
    // a flinch when hurt. Stepped fires at the bottom of each bob, when a foot plants.
    public sealed class PlayerHeadBob
    {
        const float MaxSpringStep = 0.05f;

        readonly PlayerCameraRig _rig;
        readonly PlayerCameraTuning _tuning;

        float _phase;
        float _intensity;
        float _sprintBlend;
        float _dip;
        float _dipVelocity;
        // Degrees, negative = up.
        float _flinch;
        float _flinchVelocity;
        // Sideways jerk away from where a hit came from: roll and yaw degrees, one spring.
        float _flinchSide;
        float _flinchSideVelocity;
        float _trauma;
        float _shakeTime;

        public event Action Stepped;

        // Read by the held item's bob so it moves in step: phase advances π per step, intensity is 0 standing .. 1 walking.
        public float Phase => _phase;
        public float Intensity => _intensity;
        public float SprintBlend => _sprintBlend;

        public PlayerHeadBob(PlayerCameraRig rig, PlayerCameraTuning tuning)
        {
            _rig = rig;
            _tuning = tuning;
        }

        public void OnLanded(float impactSpeed)
        {
            if (impactSpeed >= _tuning.LandingDipMinSpeed)
                _dipVelocity -= impactSpeed * _tuning.LandingDipPerSpeed;
        }

        // The view jerks up at once and springs back; hits close together add up to HurtKickMax.
        // A forward dip of `degrees` that springs back like the hurt kick (a shove).
        public void Punch(float degrees) => _flinch = Mathf.Min(_flinch + degrees, _tuning.HurtKickMax);

        // Knocked down by a heavy blow: the head drops (a hard landing's dip) and shakes.
        public void KnockedDown()
        {
            _dipVelocity -= _tuning.KnockdownDipSpeed * _tuning.LandingDipPerSpeed;
            AddTrauma(_tuning.KnockdownTrauma);
        }

        // A dodge: the head dips a little and rolls the way it goes (`side` -1 left to 1 right).
        public void Dodged(float side)
        {
            _dipVelocity -= _tuning.DodgeDipSpeed * _tuning.LandingDipPerSpeed;
            _flinchSide = Mathf.Clamp(_flinchSide + side * _tuning.DodgeRoll, -_tuning.HurtSideMax, _tuning.HurtSideMax);
        }

        // Shaken by the ground (a giant's step): `trauma` 0..1 added to the shake.
        public void AddTrauma(float trauma) => _trauma = Mathf.Min(1f, _trauma + Mathf.Max(0f, trauma));

        // `side`: where the hit came from, -1 left to 1 right (0 = ahead or behind).
        public void OnHurt(float damage, float side = 0f)
        {
            _flinchSide = Mathf.Clamp(_flinchSide - side * damage * _tuning.HurtSidePerDamage, -_tuning.HurtSideMax, _tuning.HurtSideMax);
            _flinch = Mathf.Max(_flinch - damage * _tuning.HurtKickPerDamage, -_tuning.HurtKickMax);
            _trauma = Mathf.Min(1f, _trauma + damage * _tuning.TraumaPerDamage);
        }

        // Strides shorten as the player slows (a careful aimed walk takes short steps, not slow long ones).
        public static float StepLength(float speed, float sprintSpeed, float slowStepLength, float sprintStepLength) =>
            Mathf.Lerp(slowStepLength, sprintStepLength, speed / Mathf.Max(sprintSpeed, 0.01f));

        public void Tick(PlayerMotor motor, float deltaTime)
        {
            // Sliding down a steep slope isn't walking: no bob, no footsteps.
            bool onFoot = motor.IsGrounded && !motor.IsOnSteepSlope;
            float speed = motor.HorizontalVelocity.magnitude;
            float fade = Damping.ByRate(_tuning.BobFadeSpeed, deltaTime);
            float targetIntensity = onFoot ? Mathf.Clamp01(speed / Mathf.Max(motor.WalkSpeed, 0.01f)) : 0f;
            _intensity = Mathf.Lerp(_intensity, targetIntensity, fade);
            _sprintBlend = Mathf.Lerp(_sprintBlend, motor.IsSprinting ? 1f : 0f, fade);

            // Half a cycle per step: vertical bob once per step, sideways sway once per two steps.
            if (onFoot)
            {
                float previous = _phase;
                float stepLength = StepLength(speed, motor.SprintSpeed, _tuning.SlowStepLength, _tuning.StepLength);
                _phase = (_phase + speed * deltaTime / stepLength * Mathf.PI) % (2f * Mathf.PI);
                // The bob (sin 2·phase) bottoms out at 3π/4 and 7π/4.
                if (StepIndex(_phase) != StepIndex(previous) && _intensity > _tuning.StepMinIntensity)
                    Stepped?.Invoke();
            }

            float amplitude = Mathf.Lerp(_tuning.WalkBobAmplitude, _tuning.SprintBobAmplitude, _sprintBlend) * _intensity;
            Vector3 bob = new(
                Mathf.Cos(_phase) * amplitude * _tuning.BobSideRatio,
                Mathf.Sin(_phase * 2f) * amplitude,
                0f);

            float springStep = Mathf.Min(deltaTime, MaxSpringStep);
            UpdateDip(springStep);
            Spring.Step(ref _flinch, ref _flinchVelocity, 0f, _tuning.HurtKickStiffness, 1f, springStep);
            Spring.Step(ref _flinchSide, ref _flinchSideVelocity, 0f, _tuning.HurtKickStiffness, 1f, springStep);

            // Hit from the right: the head turns and rolls left, away from it.
            _rig.SetHeadMotion(bob + Vector3.up * _dip, -_dip * _tuning.LandingDipPitch + _flinch,
                Shake(deltaTime) + new Vector3(0f, _flinchSide * 0.6f, -_flinchSide));
        }

        // Trauma shake (pitch, yaw, roll degrees): trauma squared on slow noise, so small hits barely move it and big ones rattle.
        Vector3 Shake(float deltaTime)
        {
            if (_trauma <= 0f)
                return Vector3.zero;
            _trauma = Mathf.Max(0f, _trauma - _tuning.TraumaDecay * deltaTime);
            _shakeTime += deltaTime * _tuning.ShakeFrequency;
            float strength = _trauma * _trauma * _tuning.ShakeScale;
            Vector3 max = _tuning.ShakeDegrees;
            return new Vector3(
                max.x * strength * (Mathf.PerlinNoise(_shakeTime, 0.1f) * 2f - 1f),
                max.y * strength * (Mathf.PerlinNoise(0.3f, _shakeTime) * 2f - 1f),
                max.z * strength * (Mathf.PerlinNoise(_shakeTime, 7.7f) * 2f - 1f));
        }

        // Which half of the cycle; flips at each bob bottom, not at the 2π wrap.
        static int StepIndex(float phase) => Mathf.FloorToInt((phase + Mathf.PI * 0.25f) / Mathf.PI) % 2;

        // Critically damped spring back to rest.
        void UpdateDip(float deltaTime)
        {
            Spring.Step(ref _dip, ref _dipVelocity, 0f, _tuning.LandingDipStiffness, 1f, deltaTime);

            if (_dip < -_tuning.LandingDipMax)
            {
                _dip = -_tuning.LandingDipMax;
                _dipVelocity = Mathf.Max(0f, _dipVelocity);
            }
        }
    }
}
