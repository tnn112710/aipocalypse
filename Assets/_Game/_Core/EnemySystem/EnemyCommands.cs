using System;
using System.Collections.Generic;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Debugging;
using MB13.Aipocalypse.Core.Entities;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Core.SpawnSystem;
using UnityEngine;
using VContainer;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Console commands on the scene's enemies (editor and development builds); they exist only in scenes with an EnemyInstaller.
    // Spawning needs the scene's SpawnInstaller (optional: without it, spawn refuses and clear only hides).
    [CommandGroup("enemy")]
    public sealed class EnemyCommands : ConsoleCommands
    {
        // Metres in front of the player a console spawn lands, off the crosshair.
        const float SpawnDistance = 15f;
        const float SpawnSideOffset = 4f;

        readonly EnemyRegistry _enemies;
        readonly SpawnService _spawns;
        readonly EnemySystemSettings _settings;
        readonly PlayerRegistry _players;
        readonly DamageService _damage;
        readonly EnemyManager _manager;
        readonly List<EnemyBrain> _gone = new();
        readonly List<SpawnHandle> _handles = new();

        public EnemyCommands(CommandRegistry registry, EnemyRegistry enemies, EnemySystemSettings settings, PlayerRegistry players,
            DamageService damage, EnemyManager manager, IObjectResolver resolver) : base(registry)
        {
            _manager = manager;
            _damage = damage;
            _enemies = enemies;
            resolver.TryResolve(out _spawns);
            _settings = settings;
            _players = players;
        }

        [Command("Enemies in play")]
        int Count() => _enemies.Count;

        [Command("Freeze every enemy where it stands (no thinking, swings dropped) or let them go again")]
        string Freeze(bool on = true)
        {
            _manager.Frozen = on;
            return on ? $"{_enemies.Count} enemies frozen" : "enemies thinking again";
        }

        [Command("Spawn enemies of a card (EnemySystemSettings.Cards, by name: koboldknight) in front of the player, as raiders (they go for " +
            "the farm until they notice the player); `elite` makes every one elite")]
        CommandResult Spawn(string card, int count = 1, bool elite = false)
        {
            EnemySpawnCard found = Find(card);
            if (found == null)
                return CommandResult.Fail($"No card '{card}'. Cards: {string.Join(", ", _settings.Cards.ConvertAll(c => c != null ? c.name : "-"))}");
            if (_spawns == null)
                return CommandResult.Fail("No SpawnInstaller in this scene");
            if (_players.Current is not { } player)
                return CommandResult.Fail("No player in this scene");
            Transform body = player.Transform;
            Vector3 center = body.position + body.forward * SpawnDistance + body.right * SpawnSideOffset;
            SpawnHandle handle = _spawns.Spawn(SpawnRequest.At(found, center, Mathf.Max(1, count)).Facing(body.position - center)
                .WithTag(new SpawnOrders(TargetKind.Farm, elite)));
            _handles.Add(handle);
            return handle.Cancelled ? CommandResult.Fail("No walkable ground there") : CommandResult.Ok($"{handle.Count} {found.name}");
        }

        [Command("Hit every enemy within `radius` m of the player with `power` N·s of push away from the player and almost no damage (a rocket-sized hit before rockets exist): tries knockback and stagger")]
        CommandResult Hit(float power, float radius = 25f)
        {
            if (_players.Current is not { } player)
                return CommandResult.Fail("No player in this scene");
            Vector3 from = player.Transform.position;
            int hit = 0;
            _gone.Clear();
            for (int i = 0; i < _enemies.Count; i++)
                _gone.Add(_enemies[i]);
            foreach (EnemyBrain enemy in _gone)
            {
                Vector3 away = enemy.transform.position - from;
                away.y = 0f;
                if (enemy.Body == null || enemy.IsDead || away.sqrMagnitude > radius * radius)
                    continue;
                Vector3 force = (away.sqrMagnitude > 0.0001f ? away.normalized : enemy.transform.forward) * power;
                _damage.Deal(enemy.Body, new DamageInfo(0.01f, DamageType.Generic, enemy.transform.position + Vector3.up, force));
                hit++;
            }
            _gone.Clear();
            return CommandResult.Ok($"{hit} hit with {power} N·s");
        }

        [Command("Despawn every enemy in play (and drop the ones still to spawn)")]
        CommandResult Clear()
        {
            // Only the console's own queued spawns: a raid's are its own business.
            foreach (SpawnHandle handle in _handles)
                handle.Cancel();
            _handles.Clear();
            _gone.Clear();
            for (int i = 0; i < _enemies.Count; i++)
                _gone.Add(_enemies[i]);
            foreach (EnemyBrain enemy in _gone)
            {
                if (enemy.Spawnable != null && _spawns != null)
                    _spawns.Despawn(enemy.Spawnable);
                else
                    enemy.gameObject.SetActive(false);
            }
            return CommandResult.Ok($"{_gone.Count} despawned");
        }

        EnemySpawnCard Find(string name)
        {
            foreach (EnemySpawnCard card in _settings.Cards)
                if (card != null && card.name.StartsWith(name, StringComparison.OrdinalIgnoreCase))
                    return card;
            return null;
        }
    }
}
