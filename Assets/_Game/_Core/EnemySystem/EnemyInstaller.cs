using System.Collections.Generic;
using MB13.Aipocalypse.Core.Bootstrap;
using MB13.Aipocalypse.Core.Debugging;
using MB13.Aipocalypse.Core.Entities;
using MB13.Aipocalypse.Core.NavigationSystem;
using Sirenix.OdinInspector;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Scene system: enemy services (ticking, targeting, sounds), and injection of the enemies placed in the scene. Those are
    // listed automatically when the scene is saved or Play starts, so nobody keeps the list by hand. The navmesh is
    // NavigationInstaller's; spawning and pooling are SpawnInstaller's (only spawned enemies and the cheats need it).
    public sealed class EnemyInstaller : SceneInstaller
    {
        [SerializeField, InlineEditor] EnemySystemSettings _settings;
        [SerializeField, ReadOnly, Tooltip("Collected on save / Play")] List<EnemyBrain> _sceneEnemies = new();
        [SerializeField, ReadOnly, Tooltip("Marked spots enemies may use (EnemySpot); collected on save / Play")] List<EnemySpot> _sceneSpots = new();
        [SerializeField, ReadOnly, Tooltip("Tree crowns that hide the player from flyers (TreeCrown); collected on save / Play")]
        List<TreeCrown> _sceneCrowns = new();

        public override string Problem =>
            _settings == null ? "no Enemy System Settings assigned" :
            !TryGetComponent(out NavigationInstaller navigation) || navigation.Problem != null ? "needs a ready NavigationInstaller on this scope (the navmesh)" :
            null;

        public override void Install(IContainerBuilder builder)
        {
            builder.RegisterInstance(_settings);
            builder.Register<EnemyRegistry>(Lifetime.Singleton).AsSelf().As<IHostiles>();
            builder.Register<TargetRegistry>(Lifetime.Singleton);
            builder.Register<TargetSelector>(Lifetime.Singleton);
            builder.Register<AttackSlots>(Lifetime.Singleton);
            builder.Register<AttackDirector>(Lifetime.Singleton);
            builder.Register<EnemyPacks>(Lifetime.Singleton);
            builder.Register<EnemyEcology>(Lifetime.Singleton);
            builder.Register<SpotQuery>(Lifetime.Singleton);
            var spots = new EnemySpots();
            foreach (EnemySpot spot in _sceneSpots)
                spots.Add(spot);
            builder.RegisterInstance(spots);
            builder.RegisterInstance(new CanopyMap(_settings, _sceneCrowns));
            builder.RegisterEntryPoint<FlightSystem>().AsSelf();
            builder.RegisterInstance(new EnemyVoiceBudget(_settings.MaxVoicesPerSecond));
            builder.RegisterEntryPoint<EnemyManager>().AsSelf();
            builder.RegisterEntryPoint<EnemyAnimationManager>();
            builder.RegisterEntryPoint<EnemyBodyManager>().AsSelf();
            builder.RegisterEntryPoint<HitFlinchManager>().AsSelf();
            builder.RegisterEntryPoint<TailSpringManager>().AsSelf();
            builder.RegisterEntryPoint<KillSlowMotion>();
            builder.RegisterEntryPoint<EnemySoundManager>();
            builder.RegisterEntryPoint<ProjectileSystem>().AsSelf();
            builder.RegisterEntryPoint<HazardField>().AsSelf();
            builder.RegisterEntryPoint<CombatMusic>();
            builder.RegisterEntryPoint<EnemyHearing>();
            builder.RegisterEntryPoint<BodySizeGraphs>();
            // Editor and cheat builds only.
            if (Cheats.Enabled)
            {
                builder.RegisterEntryPoint<EnemyCommands>();
                builder.RegisterEntryPoint<EnemyCheatCommands>();
                builder.RegisterEntryPoint<Debugging.RaidAutopilot>();
            }
            builder.RegisterBuildCallback(resolver =>
            {
                foreach (EnemyBrain enemy in _sceneEnemies)
                    if (enemy != null)
                        resolver.InjectGameObject(enemy.gameObject);
            });
        }

#if UNITY_EDITOR
        [Button("Collect scene enemies"), PropertyOrder(-1)]
        public void CollectSceneEnemies()
        {
            SceneCollection.Collect(this, _sceneEnemies);
            SceneCollection.Collect(this, _sceneSpots);
            SceneCollection.Collect(this, _sceneCrowns);
        }

        [UnityEditor.InitializeOnLoadMethod]
        static void HookCollection() => SceneCollection.Hook<EnemyInstaller>(installer => installer.CollectSceneEnemies());
#endif
    }
}
