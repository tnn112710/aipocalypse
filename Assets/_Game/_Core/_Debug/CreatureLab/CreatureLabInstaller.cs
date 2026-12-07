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
    // Scene system of Proto_Enemies (the Creature Lab): the lab service, its lab.* commands (editor and cheat builds) and the
    // on-screen help. Needs the scene's EnemyInstaller and SpawnInstaller on the same scope.
    public sealed class CreatureLabInstaller : SceneInstaller
    {
        [Serializable]
        public struct KitItem
        {
            public ItemDefinition Item;
            [Min(1)] public int Count;
        }

        [SerializeField, Tooltip("Where lab spawns arrive, facing the player")] Transform _arenaGate;
        [SerializeField, Tooltip("Where lab.reset puts the player back")] Transform _playerSpawn;
        [SerializeField, Tooltip("Where a fight puts the player, facing the gate; empty = the player spawn")] Transform _fightSpot;
        [SerializeField, Tooltip("What lab.kit hands out")] List<KitItem> _kit = new();
        [SerializeField, Tooltip("The pedestals in the scene (filled by ProtoEnemiesSetup)")] List<CreatureShowcase> _showcases = new();
        [SerializeField, Tooltip("Font of the lab.debug labels over enemies")] TMP_FontAsset _overlayFont;

        public override string Problem =>
            _arenaGate == null ? "no arena gate assigned" :
            !TryGetComponent(out EnemyInstaller enemies) || enemies.Problem != null ? "needs a ready EnemyInstaller on this scope" :
            !TryGetComponent(out SpawnInstaller spawns) || spawns.Problem != null ? "needs a ready SpawnInstaller on this scope" :
            null;

        public override void Install(IContainerBuilder builder)
        {
            builder.Register<LabState>(Lifetime.Singleton);
            builder.RegisterEntryPoint<CreatureLab>()
                .WithParameter("gate", _arenaGate)
                .WithParameter("playerSpawn", _playerSpawn)
                .WithParameter("fightSpot", _fightSpot)
                .WithParameter<IReadOnlyList<KitItem>>(_kit)
                .AsSelf();
            builder.RegisterEntryPoint<EnemyDebugOverlay>().WithParameter(_overlayFont).AsSelf();
            builder.RegisterEntryPoint<ShowcaseTicker>().WithParameter<IReadOnlyList<CreatureShowcase>>(_showcases);
            if (Cheats.Enabled)
                builder.RegisterEntryPoint<LabCommands>();
        }
    }
}
