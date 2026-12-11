using System.Collections.Generic;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // The bodies an enemy has found this life (EnemyBodyManager.Corpses, by CorpseId) and its look for a new one: a body
    // within BodySightShare × its SpotRange, in its view cone or within FeelRange, with nothing solid between (EnemyBrain).
    public sealed class CorpseWatch
    {
        // Height on a lying body the sight line goes to.
        const float BodyHeight = 0.4f;

        readonly HashSet<int> _found = new();
        float _nextLook;

        public void Reset(float firstLook)
        {
            _found.Clear();
            _nextLook = firstLook;
        }

        public bool HasFound(EnemyBody body) => body != null && _found.Contains(body.CorpseId);

        // A body it hasn't found yet and sees now (it counts as found from here), or null. Looks every BodyLookInterval.
        public EnemyBody Look(Transform self, EnemyBody own, IReadOnlyList<EnemyBody> corpses, EnemyDefinition kind, EnemySystemSettings settings, float now)
        {
            if (settings == null || !settings.NoticeBodies || corpses == null || corpses.Count == 0 || now < _nextLook)
                return null;
            _nextLook = now + settings.BodyLookInterval;
            float range = kind.SpotRange * settings.BodySightShare;
            Vector3 eye = self.position + Vector3.up * EnemySight.EyeHeight;
            for (int i = 0; i < corpses.Count; i++)
            {
                EnemyBody body = corpses[i];
                if (!Lies(body, own) || _found.Contains(body.CorpseId))
                    continue;
                Vector3 at = body.transform.position;
                if (!Sees(self.position, self.forward, at, range, kind.SightAngle, kind.FeelRange))
                    continue;
                if (!EnemySight.IsClear(eye, at + Vector3.up * BodyHeight, kind.SightBlockers, self, body.transform))
                    continue;
                _found.Add(body.CorpseId);
                return body;
            }
            return null;
        }

        // Every body within `range` counts as found: it was hunting when they fell, so finding them later is no news.
        public void FoundAllWithin(Vector3 self, EnemyBody own, IReadOnlyList<EnemyBody> corpses, float range)
        {
            if (corpses == null)
                return;
            for (int i = 0; i < corpses.Count; i++)
            {
                EnemyBody body = corpses[i];
                if (Lies(body, own) && FlatMath.SqrDistance(self, body.transform.position) <= range * range)
                    _found.Add(body.CorpseId);
            }
        }

        // A body at `at` is within `range` and in the view cone round `forward` (or within `feel` metres all round).
        public static bool Sees(Vector3 self, Vector3 forward, Vector3 at, float range, float sightAngle, float feel) =>
            FlatMath.SqrDistance(self, at) <= range * range && Perception.InView(forward, at - self, sightAngle, feel);

        static bool Lies(EnemyBody body, EnemyBody own) => body != null && body != own && body.IsDead && body.isActiveAndEnabled;
    }
}
