using System;
using System.Collections.Generic;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Which side a kind is on: factions a FactionTable marks hostile fight each other (Monster Hunter's turf wars, Far Cry's
    // predators). Append only (assets store the number).
    public enum EnemyFaction
    {
        None,
        Kobolds,
        Mushrooms,
        Beasts,
        Dragons,
        Undead,
        Custom1,
        Custom2,
    }

    // Which factions fight each other (EnemySystemSettings.Factions); each pair works both ways.
    [CreateAssetMenu(fileName = "Factions", menuName = "Aipocalypse/Enemies/Faction Table")]
    public sealed class FactionTable : ScriptableObject
    {
        [Serializable]
        public struct Pair
        {
            public EnemyFaction A;
            public EnemyFaction B;
        }

        public List<Pair> Hostile = new();

        public bool AreHostile(EnemyFaction a, EnemyFaction b)
        {
            if (a == EnemyFaction.None || b == EnemyFaction.None)
                return false;
            for (int i = 0; i < Hostile.Count; i++)
            {
                Pair pair = Hostile[i];
                if ((pair.A == a && pair.B == b) || (pair.A == b && pair.B == a))
                    return true;
            }
            return false;
        }
    }
}
