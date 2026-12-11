using System.Collections.Generic;
using MB13.Aipocalypse.Core.AudioSystem;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Debugging;
using MB13.Aipocalypse.Core.Effects;
using MB13.Aipocalypse.Core.Events;
using MB13.Aipocalypse.Core.SurfaceSystem;
using MB13.Aipocalypse.Core.WeaponSystem;
using MessagePipe;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using VContainer;

namespace MB13.Aipocalypse.Tests
{
    // Bullets as data under one tick, followed through their pooled tracers.
    public class BulletSystemTests
    {
        // Away from whatever scene is open, so its colliders can't be hit.
        static readonly Vector3 Far = new(1000f, 1000f, 1000f);

        readonly List<Object> _created = new();
        IObjectResolver _resolver;
        EffectPool _effects;
        BulletSystem _bullets;
        BulletEffects _bulletEffects;
        PooledEffect _tracer;

        [SetUp]
        public void SetUp()
        {
            var builder = new ContainerBuilder();
            builder.RegisterMessagePipe();
            builder.Register<DamageService>(Lifetime.Singleton);
            builder.Register<EffectPool>(Lifetime.Singleton);
            builder.Register<AudioService>(Lifetime.Singleton);
            // No settings: one surface, the gun's own impact effect, no sounds.
            new SurfaceInstaller(null).Install(builder);
            builder.Register<BulletSystem>(Lifetime.Singleton);
            _resolver = builder.Build();
            _effects = _resolver.Resolve<EffectPool>();
            _bullets = _resolver.Resolve<BulletSystem>();

            _tracer = Effect("Tracer", maxActive: 0);
            _bulletEffects = ScriptableObject.CreateInstance<BulletEffects>();
            _created.Add(_bulletEffects);
            var so = new SerializedObject(_bulletEffects);
            so.FindProperty("_tracer").objectReferenceValue = _tracer;
            so.FindProperty("_tracerConvergeTime").floatValue = 0f;
            so.FindProperty("_tracerLinger").floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            _resolver.Dispose();
            GameObject root = GameObject.Find("[Effects]");
            if (root != null)
                Object.DestroyImmediate(root);
            foreach (Object created in _created)
                Object.DestroyImmediate(created);
            _created.Clear();
        }

        PooledEffect Effect(string name, int maxActive)
        {
            var go = new GameObject(name);
            _created.Add(go);
            var effect = go.AddComponent<PooledEffect>();
            var so = new SerializedObject(effect);
            so.FindProperty("_lifetime").floatValue = 0f;
            so.FindProperty("_maxActive").intValue = maxActive;
            so.ApplyModifiedPropertiesWithoutUndo();
            return effect;
        }

        void SetMaxActive(PooledEffect effect, int maxActive)
        {
            var so = new SerializedObject(effect);
            so.FindProperty("_maxActive").intValue = maxActive;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        GameObject Box(Vector3 position, Vector3 scale)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = Far + position;
            box.transform.localScale = scale;
            _created.Add(box);
            Physics.SyncTransforms();
            return box;
        }

        void Fire(Vector3 origin, float range, Transform ignore = null, bool noTracer = false) => _bullets.Fire(new BulletShot
        {
            Origin = Far + origin,
            VisualOrigin = Far + origin,
            Direction = Vector3.forward,
            Speed = 100f,
            Range = range,
            Layers = Physics.DefaultRaycastLayers,
            Ignore = ignore,
            Effects = _bulletEffects,
            NoTracer = noTracer,
        });

        // The tracer each live bullet is moving, spawned in order under the pool root.
        static List<Transform> LiveTracers()
        {
            var live = new List<Transform>();
            GameObject root = GameObject.Find("[Effects]");
            if (root == null)
                return live;
            foreach (Transform child in root.transform)
                if (child.gameObject.activeSelf)
                    live.Add(child);
            return live;
        }

        [Test]
        public void Bullet_FliesUntilItsRange_ThenReturnsItsTracer()
        {
            Fire(Vector3.zero, range: 10f);

            _bullets.Advance(0.05f);
            Assert.AreEqual(1, LiveTracers().Count);
            Assert.AreEqual(5f, LiveTracers()[0].position.z - Far.z, 0.01f);

            _bullets.Advance(0.06f);
            Assert.AreEqual(0, LiveTracers().Count);
        }

        [Test]
        public void Tracer_StopsAtTheHitPoint_AndLingersForItsTrail()
        {
            var so = new SerializedObject(_bulletEffects);
            so.FindProperty("_tracerLinger").floatValue = 1f;
            so.ApplyModifiedPropertiesWithoutUndo();
            Box(new Vector3(0f, 0f, 3f), new Vector3(4f, 4f, 0.2f));

            Fire(Vector3.zero, range: 100f);
            _bullets.Advance(0.05f);

            List<Transform> live = LiveTracers();
            Assert.AreEqual(1, live.Count, "kept after the hit so its trail can reach the wall");
            Assert.AreEqual(2.9f, live[0].position.z - Far.z, 0.01f, "at the hit point, not where the step would have ended");
        }

        [Test]
        public void Bullet_SkipsTheShooter_AndStopsAtTheWall()
        {
            GameObject shooter = Box(Vector3.zero, Vector3.one);
            Box(new Vector3(0f, 0f, 3f), new Vector3(4f, 4f, 0.2f));

            Assert.IsTrue(_bullets.TryHit(Far, Vector3.forward, 10f, Physics.DefaultRaycastLayers, shooter.transform, out RaycastHit hit));
            Assert.AreEqual(2.9f, hit.distance, 0.01f, "the shooter's own collider is skipped");

            Fire(Vector3.zero, range: 100f, ignore: shooter.transform);
            _bullets.Advance(0.02f);
            Assert.AreEqual(1, LiveTracers().Count, "2 m out, short of the wall");
            _bullets.Advance(0.02f);
            Assert.AreEqual(0, LiveTracers().Count, "stopped at the wall");
        }

        [Test]
        public void BulletHole_StaysOnTheTargetItHit_AtItsOwnSize()
        {
            PooledEffect hole = Effect("Hole", maxActive: 0);
            var decalGo = new GameObject("Decal");
            decalGo.transform.SetParent(hole.transform, false);
            var decal = decalGo.AddComponent<DecalProjector>();
            decal.scaleMode = DecalScaleMode.ScaleInvariant;
            decal.size = new Vector3(0.1f, 0.1f, 0.1f);
            var so = new SerializedObject(_bulletEffects);
            so.FindProperty("_bulletHole").objectReferenceValue = hole;
            so.FindProperty("_bulletHoleScale").vector2Value = new Vector2(2f, 2f);
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject target = Box(new Vector3(0f, 0f, 3f), new Vector3(4f, 1f, 0.2f));
            Fire(Vector3.zero, range: 100f);
            _bullets.Advance(0.05f);

            DecalProjector spawned = target.GetComponentInChildren<DecalProjector>();
            Assert.IsNotNull(spawned, "the hole is parented to the collider it hit");
            Assert.AreEqual(new Vector3(0.2f, 0.2f, 0.1f), spawned.size, "only width and height scale");

            target.transform.position += Vector3.right * 5f;
            Assert.AreEqual(target.transform.position.x, spawned.transform.position.x, 0.01f, "it moves with the target");
        }

        [Test]
        public void RoundBetweenTracers_StillHits_WithoutATracer()
        {
            PooledEffect hole = Effect("Hole", maxActive: 0);
            var so = new SerializedObject(_bulletEffects);
            so.FindProperty("_bulletHole").objectReferenceValue = hole;
            so.ApplyModifiedPropertiesWithoutUndo();
            GameObject target = Box(new Vector3(0f, 0f, 3f), new Vector3(4f, 1f, 0.2f));

            Fire(Vector3.zero, range: 100f, noTracer: true);
            Assert.AreEqual(0, LiveTracers().Count);
            _bullets.Advance(0.05f);
            Assert.AreEqual(1, target.transform.childCount, "it hit and left a hole");
        }

        [TestCase(2, 3, 0f, 2)]
        [TestCase(2, 3, 0.49f, 2)]
        [TestCase(2, 3, 0.5f, 3)]
        [TestCase(2, 3, 0.999f, 3)]
        [TestCase(1, 1, 0.7f, 1)]
        [TestCase(0, 0, 0.7f, 1)]
        [TestCase(3, 1, 0.2f, 3)]
        public void TracerGap_IsPickedWithinTracerEvery(int min, int max, float roll, int expected)
        {
            var so = new SerializedObject(_bulletEffects);
            so.FindProperty("_tracerEvery").vector2IntValue = new Vector2Int(min, max);
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.AreEqual(expected, _bulletEffects.NextTracerGap(roll));
        }

        [TestCase(2f, 70f, 1f)]
        [TestCase(15f, 70f, 1f)]
        [TestCase(45f, 70f, 3f)]
        [TestCase(500f, 70f, 6f)]
        [TestCase(45f, 17.5f, 1f)]
        public void TracerWidth_KeepsItsScreenSizeFarAway_LessWhenZoomed_UpToTheCap(float distance, float fov, float expected)
        {
            float tan = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), reference = Mathf.Tan(35f * Mathf.Deg2Rad);
            Assert.AreEqual(expected, TracerStreak.ScreenScale(distance, tan, 15f, reference, 6f), 0.001f);
        }

        [TestCase(10, false)]
        [TestCase(4, false)]
        [TestCase(3, true)]
        [TestCase(0, true)]
        public void LastRoundsOfAMagazine_AlwaysShowTracers(int roundsLeft, bool expected)
        {
            var so = new SerializedObject(_bulletEffects);
            so.FindProperty("_tracerLastRounds").intValue = 4;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.AreEqual(expected, _bulletEffects.IsLastRound(roundsLeft));
        }

        [Test]
        public void CappedPool_RecyclesTheOldestEffect()
        {
            PooledEffect prefab = Effect("Flash", maxActive: 2);

            PooledEffect first = _effects.Spawn(prefab, Vector3.zero, Quaternion.identity);
            PooledEffect second = _effects.Spawn(prefab, Vector3.zero, Quaternion.identity);
            PooledEffect third = _effects.Spawn(prefab, Vector3.zero, Quaternion.identity);

            Assert.AreSame(first, third, "the oldest was taken back and reused");
            Assert.IsTrue(second.gameObject.activeSelf);
        }

        [Test]
        public void RecycledTracer_FollowsOnlyTheBulletItWasHandedTo()
        {
            SetMaxActive(_tracer, 1);
            Fire(Vector3.zero, range: 100f);
            Fire(new Vector3(5f, 0f, 0f), range: 100f);

            _bullets.Advance(0.01f);
            List<Transform> live = LiveTracers();
            Assert.AreEqual(1, live.Count);
            Assert.AreEqual(5f, live[0].position.x - Far.x, 0.01f, "the second bullet owns the only tracer");

            _bullets.Advance(1.5f);
            Assert.AreEqual(0, LiveTracers().Count, "the first bullet ending doesn't take it back early; the second returns it at its range");
        }

        // A damageable box on the Enemy layer (a TargetDummy, woken by hand: edit mode doesn't call Awake).
        GameObject Enemy(Vector3 position)
        {
            GameObject box = Box(position, Vector3.one);
            box.layer = LayerMask.NameToLayer("Enemy");
            var dummy = box.AddComponent<TargetDummy>();
            typeof(TargetDummy).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(dummy, null);
            return box;
        }

        List<(GameObject target, float amount)> Hits()
        {
            var hits = new List<(GameObject, float)>();
            _resolver.Resolve<ISubscriber<DamageDealt>>().Subscribe(e => hits.Add((((Component)e.Target).gameObject, e.Info.Amount)));
            return hits;
        }

        void FirePiercing(int pierce, float keep) => _bullets.Fire(new BulletShot
        {
            Origin = Far,
            VisualOrigin = Far,
            Direction = Vector3.forward,
            Speed = 100f,
            Range = 50f,
            Damage = 10f,
            Layers = Physics.DefaultRaycastLayers,
            Pierce = pierce,
            PierceDamage = keep,
            Effects = _bulletEffects,
            NoTracer = true,
        });

        [Test]
        public void Pierce_GoesOnThroughEnemies_WeakerEachTime()
        {
            GameObject first = Enemy(new Vector3(0f, 0f, 5f));
            GameObject second = Enemy(new Vector3(0f, 0f, 10f));
            GameObject third = Enemy(new Vector3(0f, 0f, 15f));
            var hits = Hits();
            FirePiercing(pierce: 1, keep: 0.5f);
            _bullets.Advance(1f);
            Assert.AreEqual(2, hits.Count, "through the first, stopped in the second");
            Assert.AreEqual(first, hits[0].target);
            Assert.AreEqual(10f, hits[0].amount, 1e-4f);
            Assert.AreEqual(second, hits[1].target);
            Assert.AreEqual(5f, hits[1].amount, 1e-4f, "half its damage left");
            Assert.IsFalse(hits.Exists(h => h.target == third));
        }

        [Test]
        public void Pierce_StopsAtWalls_AndPlainRoundsStopInTheFirstEnemy()
        {
            Enemy(new Vector3(0f, 0f, 5f));
            Box(new Vector3(0f, 0f, 8f), Vector3.one);
            GameObject behind = Enemy(new Vector3(0f, 0f, 11f));
            var hits = Hits();
            FirePiercing(pierce: 3, keep: 0.7f);
            _bullets.Advance(1f);
            Assert.AreEqual(1, hits.Count, "the wall stops it");
            FirePiercing(pierce: 0, keep: 0.7f);
            _bullets.Advance(1f);
            Assert.AreEqual(2, hits.Count, "a plain round stops in the first");
            Assert.IsFalse(hits.Exists(h => h.target == behind));
        }

        [Test]
        public void CheatPierce_AddsToEveryBullet()
        {
            Enemy(new Vector3(0f, 0f, 5f));
            Enemy(new Vector3(0f, 0f, 10f));
            var hits = Hits();
            _bullets.CheatPierce = 1;
            FirePiercing(pierce: 0, keep: 1f);
            _bullets.Advance(1f);
            _bullets.CheatPierce = 0;
            Assert.AreEqual(2, hits.Count);
        }
    }
}
