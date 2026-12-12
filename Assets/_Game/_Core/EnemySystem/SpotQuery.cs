using System.Collections.Generic;
using MB13.Aipocalypse.Core.Entities;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // What a spot is for (SpotQuery): each purpose reads its own weights.
    public enum SpotPurpose
    {
        // Wait its turn round the target.
        Hold,
        // Shoot or throw from (sight of the target, its range band, height).
        Shoot,
        // Come in from the target's side or back.
        Flank,
        // Out of the target's sight.
        Hide,
    }

    // Finds a good spot round a target for one enemy (122): candidates on rings round the target, snapped to ground it can
    // reach (its legs), scored by its SpotWeights, plus the marked world spots (EnemySpot, 123) that fit. A frame budget
    // (MaxQueriesPerFrame) spreads the cost: over it, TryFind says no and the caller asks again next think.
    public sealed class SpotQuery
    {
        const int MaxQueriesPerFrame = 6;
        readonly EnemyRegistry _registry;
        readonly EnemySpots _spots;
        int _frame = -1;
        int _queries;

        public SpotQuery(EnemyRegistry registry, EnemySpots spots)
        {
            _registry = registry;
            _spots = spots;
        }

        // Queries made this frame, for the debug overlay and perf checks.
        public int QueriesThisFrame => Time.frameCount == _frame ? _queries : 0;

        // `band`: metres from the target to look in (an attack's range); default = the weights' range for the purpose.
        public bool TryFind(EnemyBrain brain, ITargetable target, SpotPurpose purpose, SpotWeights weights, out Vector3 spot, out EnemySpot marked,
            Vector2 band = default)
        {
            spot = default;
            marked = null;
            if (brain == null || target == null || weights == null || !Budget())
                return false;
            Vector3 self = brain.transform.position;
            Vector3 targetPoint = target.PointFor(self);
            Vector3 facing = target.Transform.forward;
            facing.y = 0f;
            if (band == default)
                band = weights.RangeFor(purpose);
            float best = float.NegativeInfinity;
            int directions = Mathf.Max(4, weights.Directions);
            float offset = brain.NextRoll() * 360f / directions;
            for (int ring = 0; ring < weights.Rings; ring++)
            {
                float distance = weights.Rings == 1 ? (band.x + band.y) * 0.5f : Mathf.Lerp(band.x, band.y, ring / (float)(weights.Rings - 1));
                for (int d = 0; d < directions; d++)
                {
                    float angle = (offset + d * 360f / directions + ring * 180f / directions) * Mathf.Deg2Rad;
                    Vector3 candidate = targetPoint + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * distance;
                    if (!brain.Legs.CanReach(candidate, 2f, out Vector3 onGround))
                        continue;
                    float score = Score(brain, onGround, targetPoint, facing, band, purpose, weights, self);
                    if (score > best)
                    {
                        best = score;
                        spot = onGround;
                    }
                }
            }
            if (_spots != null)
            {
                IReadOnlyList<EnemySpot> spots = _spots.All;
                float reach = band.y + 6f;
                for (int i = 0; i < spots.Count; i++)
                {
                    EnemySpot world = spots[i];
                    if (world == null || !world.Fits(purpose) || !world.FreeFor(brain)
                        || FlatMath.SqrDistance(world.transform.position, targetPoint) > reach * reach
                        || !brain.Legs.CanReach(world.transform.position, 1.5f, out Vector3 onGround))
                        continue;
                    float score = Score(brain, onGround, targetPoint, facing, band, purpose, weights, self) + weights.MarkedSpot;
                    if (score > best)
                    {
                        best = score;
                        spot = onGround;
                        marked = world;
                    }
                }
            }
            return best > float.NegativeInfinity;
        }

        bool Budget()
        {
            if (Time.frameCount != _frame)
            {
                _frame = Time.frameCount;
                _queries = 0;
            }
            if (_queries >= MaxQueriesPerFrame)
                return false;
            _queries++;
            return true;
        }

        float Score(EnemyBrain brain, Vector3 point, Vector3 target, Vector3 facing, Vector2 band, SpotPurpose purpose, SpotWeights weights, Vector3 self)
        {
            float distance = Mathf.Sqrt(FlatMath.SqrDistance(point, target));
            float range = distance < band.x ? 1f - (band.x - distance) / Mathf.Max(1f, band.x)
                : distance > band.y ? 1f - (distance - band.y) / Mathf.Max(1f, band.y) : 1f;
            float score = weights.Range * Mathf.Clamp(range, -1f, 1f);
            if (!Mathf.Approximately(weights.Sight, 0f) && (purpose == SpotPurpose.Shoot || purpose == SpotPurpose.Hide))
            {
                Vector3 eye = point + Vector3.up * EnemySight.EyeHeight;
                bool sees = EnemySight.IsClear(eye, target + Vector3.up * EnemySight.TargetHeight, brain.Definition.SightBlockers, brain.transform, null);
                score += (purpose == SpotPurpose.Hide ? -weights.Sight : weights.Sight) * (sees ? 1f : -1f);
            }
            score += weights.Height * (point.y - target.y);
            if (facing.sqrMagnitude > 0.0001f && (purpose == SpotPurpose.Flank || purpose == SpotPurpose.Hold))
            {
                Vector3 from = point - target;
                from.y = 0f;
                if (from.sqrMagnitude > 0.0001f)
                    score += weights.Behind * (1f - Vector3.Dot(facing.normalized, from.normalized)) * 0.5f;
            }
            score += weights.Crowding * brain.Combat.Crowding(point, weights.Spacing);
            score += weights.Travel * Mathf.Sqrt(FlatMath.SqrDistance(point, self));
            return score;
        }
    }

    // The marked spots of the scene (123; EnemySpot), collected by EnemyInstaller.
    public sealed class EnemySpots
    {
        readonly List<EnemySpot> _all = new();
        public IReadOnlyList<EnemySpot> All => _all;

        public void Add(EnemySpot spot)
        {
            if (spot != null && !_all.Contains(spot))
                _all.Add(spot);
        }

        public void Remove(EnemySpot spot) => _all.Remove(spot);
    }
}
