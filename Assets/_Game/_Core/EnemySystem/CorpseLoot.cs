using System.Collections.Generic;
using MB13.Aipocalypse.Core.EquipmentSystem;
using MB13.Aipocalypse.Core.RandomSystem;
using MB13.Aipocalypse.Core.SpawnSystem;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // What a killed enemy leaves (EnemyBody): its kind's LootTable rolled LootRolls times, and the auto-collected part of it
    // (Tokens) bursting out of the body as a few pickups for the pickup magnet. The rest stays in its LootContainer.
    public static class CorpseLoot
    {
        public static void Roll(LootTable table, int rolls, RandomStream random, List<ItemInstance> results)
        {
            results.Clear();
            if (table == null || random == null)
                return;
            for (int i = Mathf.Max(1, rolls); i > 0; i--)
                table.Roll(random, results);
        }

        // Takes the auto-collected stacks out of `roll` and throws each out of `from` in up to LootBurstPieces pickups.
        public static void Burst(List<ItemInstance> roll, Vector3 from, EnemySystemSettings settings, SpawnService spawns)
        {
            int pieces = settings != null ? settings.LootBurstPieces : 0;
            if (pieces <= 0)
                return;
            from += Vector3.up * settings.LootBurstHeight;
            for (int i = roll.Count - 1; i >= 0; i--)
            {
                ItemInstance stack = roll[i];
                ItemDefinition definition = stack.Definition;
                if (!definition.AutoCollect || definition.Prefab == null)
                    continue;
                roll.RemoveAt(i);
                int left = stack.Count;
                for (int piece = Mathf.Min(pieces, left); piece > 0; piece--)
                {
                    int share = Mathf.CeilToInt(left / (float)piece);
                    left -= share;
                    WorldItem pickup = SpawnPickup(definition.CreateInstance(share), from, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), spawns);
                    if (pickup == null)
                        continue;
                    Vector2 side = Random.insideUnitCircle * settings.LootBurstSpeed;
                    pickup.Throw(new Vector3(side.x, settings.LootBurstLift * Random.Range(0.7f, 1.1f), side.y));
                }
            }
        }

        // From SpawnService's pool when the pickup prefab is a Spawnable (Tokens), so a big kill doesn't instantiate a burst.
        static WorldItem SpawnPickup(ItemInstance item, Vector3 position, Quaternion rotation, SpawnService spawns)
        {
            if (spawns == null || !item.Definition.Prefab.TryGetComponent(out Spawnable pooled))
                return WorldItem.Spawn(item, position, rotation, null);
            Spawnable spawned = spawns.Spawn(pooled, position, rotation);
            WorldItem pickup = spawned != null ? spawned.GetComponent<WorldItem>() : null;
            pickup?.Hold(item);
            return pickup;
        }
    }
}
