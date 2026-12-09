using MB13.Aipocalypse.Core.Combat;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    public enum HitReaction
    {
        // The hit animation only; it keeps coming.
        Twitch,
        Flinch,
        // A leg hit stopped it short (StaggerProfile.StumbleTime).
        Stumble,
        Stagger,
    }

    // One enemy's stagger meter (StaggerProfile): each hit adds its power scaled by where it landed, the meter drains at Recovery
    // per second (worked out when the next hit lands, no tick), and its level picks the reaction. A stagger empties it and starts
    // the cooldown; a stumble (a leg hit past StumbleAt) has its own.
    public sealed class StaggerMeter
    {
        readonly StaggerProfile _profile;
        float _value;
        float _at;
        float _canStaggerAt;
        float _canStumbleAt;

        public StaggerMeter(StaggerProfile profile) => _profile = profile;

        public float Value(float now) => Mathf.Max(0f, _value - _profile.Recovery * Mathf.Max(0f, now - _at));

        public HitReaction Add(float power, bool critical, float now) => Add(power, critical ? HitZone.Head : HitZone.Body, critical, now);

        public HitReaction Add(float power, HitZone zone, bool critical, float now)
        {
            _value = Value(now) + Mathf.Max(0f, power) * Scale(zone, critical);
            _at = now;
            if (_profile.Staggers && _value >= _profile.StaggerAt && now >= _canStaggerAt)
            {
                _value = 0f;
                _canStaggerAt = now + _profile.StaggerTime + _profile.StaggerCooldown;
                return HitReaction.Stagger;
            }
            if (zone == HitZone.Limb && _profile.Stumbles && _value >= _profile.StumbleAt && now >= _canStumbleAt && now >= _canStaggerAt - _profile.StaggerCooldown)
            {
                _canStumbleAt = now + _profile.StumbleTime + _profile.StumbleCooldown;
                return HitReaction.Stumble;
            }
            return _profile.Flinches && _value >= _profile.FlinchAt ? HitReaction.Flinch : HitReaction.Twitch;
        }

        float Scale(HitZone zone, bool critical)
        {
            float scale = critical ? _profile.CriticalMultiplier : 1f;
            return zone switch
            {
                HitZone.Limb => scale * _profile.LimbMultiplier,
                HitZone.Armor => scale * _profile.ArmorMultiplier,
                _ => scale,
            };
        }
    }
}
