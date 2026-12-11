using System.Collections.Generic;
using System.Linq;
using MB13.Aipocalypse.Core.EnemySystem;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    // Smooth legs: a kind whose Locomotion blend tree has gait bands (one clip at several speeds and rates) must walk, approach
    // and chase at speeds inside a band, so its stride always matches the ground (the animspec headers, aipocalypse-characters
    // §3). Tuning a speed in the stat assets past a band makes the feet slide: this catches it.
    public sealed class EnemyGaitTests
    {
        [Test]
        public void GaitBands_KeepTheirStrideAcrossTheBand()
        {
            foreach ((string path, List<(Motion clip, float lo, float hi, float stride)> bands, _, _) in Kinds())
                foreach (var band in bands)
                    Assert.That(band.stride, Is.Not.NaN, $"{path}: {band.clip.name} changes stride inside its band ({band.lo}-{band.hi} m/s): rate must be speed / the clip's speed");
        }

        [Test]
        public void EnemySpeeds_StayInsideTheirGaitBands()
        {
            int checkedKinds = 0;
            foreach ((string path, List<(Motion clip, float lo, float hi, float stride)> bands, EnemyDefinition definition, float scale) in Kinds())
            {
                checkedKinds++;
                float walk = definition.BaseStat(EnemyStat.MoveSpeed);
                // The legs see speed ÷ body scale (EnemyAnimator): the prefab's scale times each life's size roll. Each life also
                // varies its speed; an elite is faster but also bigger, so its strides are longer.
                Vector2 size = definition.SizeRange.x > 0f && definition.SizeRange.y > 0f ? definition.SizeRange : Vector2.one;
                float low = (1f - definition.SpeedVariance) / (scale * size.y), high = (1f + definition.SpeedVariance) / (scale * size.x);
                if (definition.Ranks != null)
                {
                    // Each rank is bigger and a little faster (EnemyRankSettings): its own stride.
                    float slowest = 1f, fastest = 1f;
                    for (int rank = 1; rank <= EnemyRankSettings.Count; rank++)
                    {
                        EnemyRankSettings.Rank row = definition.Ranks.Get(rank);
                        slowest = Mathf.Min(slowest, row.SpeedMultiplier / row.Scale);
                        fastest = Mathf.Max(fastest, row.SpeedMultiplier / row.Scale);
                    }
                    low *= slowest;
                    high *= fastest;
                }
                else if (definition.Elite != null)
                {
                    float elite = definition.Elite.SpeedMultiplier / definition.Elite.Scale;
                    low *= Mathf.Min(1f, elite);
                    high *= Mathf.Max(1f, elite);
                }
                var speeds = new List<(string what, float speed)> { ("wander", walk) };
                if (definition.Melee != null)
                {
                    speeds.Add(("approach", walk * definition.Melee.ApproachSpeedMultiplier));
                    speeds.Add(("chase", walk * definition.Melee.ChaseSpeedMultiplier));
                    if (definition.Melee.Attacks.Count > 0)
                    {
                        if (definition.Melee.CircleBand.y > 0f)
                            speeds.Add(("circle", walk * definition.Melee.CircleSpeedMultiplier));
                        speeds.Add(("guarded", walk * definition.Melee.GuardedApproachMultiplier));
                    }
                }
                foreach ((string what, float speed) in speeds)
                {
                    float lo = speed * low, hi = speed * high;
                    Assert.That(bands.Any(b => b.lo <= lo + 0.01f && hi <= b.hi + 0.01f), Is.True,
                        $"{path}: {what} {lo:0.00}-{hi:0.00} m/s is outside its gait bands ({string.Join(", ", bands.Select(b => $"{b.clip.name} {b.lo}-{b.hi}"))})");
                }
            }
            if (checkedKinds == 0)
                Assert.Ignore("no enemy kind has gait bands");
        }

        // Enemy prefabs whose Locomotion tree has bands: runs of one clip at two or more speeds (the 1D thresholds, or the
        // forward Speed tree under a direction tree with side and back moves). A band's stride is speed / rate, the same for each entry (NaN
        // when they differ by more than 3%).
        static IEnumerable<(string, List<(Motion, float, float, float)>, EnemyDefinition, float)> Kinds()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Content/Enemies" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var brain = prefab.GetComponent<EnemyBrain>();
                var enemyAnimator = prefab.GetComponent<EnemyAnimator>();
                if (brain == null || brain.Definition == null || enemyAnimator == null
                    || enemyAnimator.Animator.runtimeAnimatorController is not AnimatorController controller)
                    continue;
                AnimatorState locomotion = controller.layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Locomotion");
                if (locomotion == null || locomotion.motion is not BlendTree tree)
                    continue;
                var bands = new List<(Motion, float, float, float)>();
                // With side and back moves the forward gait is the 1D Speed tree under the direction tree's forward point.
                if (tree.blendType != BlendTreeType.Simple1D)
                    tree = tree.children.Select(c => c.motion).OfType<BlendTree>().FirstOrDefault(t => t.name.EndsWith(" Forward"));
                if (tree == null)
                    continue;
                ChildMotion[] children = tree.children.OrderBy(c => c.threshold).ToArray();
                for (int i = 0; i < children.Length;)
                {
                    int j = i;
                    while (j + 1 < children.Length && children[j + 1].motion == children[i].motion)
                        j++;
                    if (j > i)
                    {
                        float stride = children[i].threshold / children[i].timeScale;
                        for (int k = i; k <= j; k++)
                            if (Mathf.Abs(children[k].threshold / children[k].timeScale - stride) > 0.03f * stride)
                                stride = float.NaN;
                        bands.Add((children[i].motion, children[i].threshold, children[j].threshold, stride));
                    }
                    i = j + 1;
                }
                if (bands.Count > 0)
                    yield return (path, bands, brain.Definition, prefab.transform.localScale.y);
            }
        }
    }
}
