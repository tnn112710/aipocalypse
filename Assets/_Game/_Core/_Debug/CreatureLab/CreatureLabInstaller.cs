using System;
using System.Collections.Generic;
using MB13.Aipocalypse.Core.Bootstrap;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.EquipmentSystem;
using MB13.Aipocalypse.Core.SpawnSystem;
using TMPro;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.Debugging
{
    // Scene system of the Creature Lab (Prototype_Functionalities): the lab service, its fight telemetry, its lab.* commands (editor and
    // cheat builds) and the on-screen help. Needs the scene's EnemyInstaller, SpawnInstaller and NavigationInstaller on the same scope.
    public sealed class CreatureLabInstaller : SceneInstaller
    {
        [Serializable]
        public struct KitItem
        {
            public ItemDefinition Item;
            [Min(1)] public int Count;
        }

        [SerializeField, Tooltip("The fight area's middle; its open side faces -Z (towards the pedestals)")] Transform _area;
        [SerializeField, Tooltip("The fight area's width (X) and depth (Z), metres: lab spawns wander and fight only inside it")]
        Vector2 _areaSize = new(50f, 50f);
        [SerializeField, Tooltip("Where lab.reset puts the player back")] Transform _playerSpawn;
        [SerializeField, Tooltip("What lab.kit hands out")] List<KitItem> _kit = new();
        [SerializeField, Tooltip("The pedestals in the scene (filled by PrototypeFunctionalitiesSetup)")] List<CreatureShowcase> _showcases = new();
        [SerializeField, Tooltip("Font of the lab.debug labels over enemies")] TMP_FontAsset _overlayFont;
        [SerializeField, Tooltip("The buttons on the floor: autoplay, arena reset, day / night, move previews (filled by " +
            "PrototypeFunctionalitiesSetup)")]
        List<LabButton> _buttons = new();

        public override string Problem =>
            _area == null ? "no fight area assigned" :
            !TryGetComponent(out EnemyInstaller enemies) || enemies.Problem != null ? "needs a ready EnemyInstaller on this scope" :
            !TryGetComponent(out SpawnInstaller spawns) || spawns.Problem != null ? "needs a ready SpawnInstaller on this scope" :
            !TryGetComponent(out NavigationSystem.NavigationInstaller navigation) || navigation.Problem != null ? "needs a ready NavigationInstaller on this scope" :
            null;

        public override void Install(IContainerBuilder builder)
        {
            builder.Register<LabState>(Lifetime.Singleton);
            builder.RegisterEntryPoint<CreatureLab>()
                .WithParameter("area", _area)
                .WithParameter("areaSize", _areaSize)
                .WithParameter("playerSpawn", _playerSpawn)
                .WithParameter<IReadOnlyList<KitItem>>(_kit)
                .AsSelf();
            builder.RegisterEntryPoint<EnemyDebugOverlay>().WithParameter(_overlayFont).AsSelf();
            builder.RegisterEntryPoint<LabTelemetry>().AsSelf();
            builder.RegisterEntryPoint<ShowcaseTicker>().WithParameter<IReadOnlyList<CreatureShowcase>>(_showcases);
            builder.RegisterEntryPoint<LabAutopilot>().AsSelf();
            builder.RegisterEntryPoint<LabArena>().WithParameter<IReadOnlyList<LabButton>>(_buttons).AsSelf();
            if (Cheats.Enabled)
            {
                builder.RegisterEntryPoint<LabCommands>();
                builder.RegisterEntryPoint<LabHotkeys>();
            }
        }
    }
}
