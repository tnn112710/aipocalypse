using System;
using System.Collections.Generic;
using MB13.Aipocalypse.Core.Combat;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // What happened to an enemy, for its reaction rules (EnemyBrain.React).
    public enum ReactionTrigger
    {
        // A sound it heard (steps, a far shot).
        Noise,
        // A shot or its line passing close.
        NoiseClose,
        // Hit or shot at by the player while unaware.
        ShotAt,
        BodyFound,
        // It spotted the player (its alarm to the others).
        SpottedPlayer,
        // A packmate died near it.
        AllyKilled,
        // Its pack's leader died.
        LeaderDied,
        PartBroken,
        Enraged,
        // A packmate spotted the player.
        PackSpotted,
    }

    public enum ReactionResponse
    {
        // Search the spot, walking.
        Search,
        // Search the spot in a hurry (running).
        SearchUrgent,
        // Call the unaware ones near it (its pack, else within AlertRadius) to search the spot in a hurry.
        CallNeighbours,
        // Its alarm cry.
        Alarm,
        // Run from its target for Seconds (MeleeSettings.FleeDistance).
        Flee,
        // Stand and roar for Seconds.
        Roar,
        // Get Tag for Seconds (0: for good).
        AddTag,
        // Know where the player is at once (a pack's call).
        Notice,
    }

    [Serializable]
    public sealed class ReactionRule
    {
        public ReactionTrigger Trigger;
        public ReactionResponse Response;
        [Range(0f, 1f), Tooltip("Chance it reacts this way each time")] public float Chance = 1f;
        [Min(0f), Tooltip("Flee, Roar, AddTag: how long")] public float Seconds;
        [Tooltip("AddTag: the tag")] public CreatureTag Tag;
        [Tooltip("Only with all of these tags on")] public CreatureTag Requires;
        [Tooltip("Not with any of these on")] public CreatureTag BlockedBy;
    }

    // An enemy's reactions as data (126): what it does when something happens, checked in order. A kind links its own
    // (EnemyDefinition.Reactions), else the shared EnemySystemSettings.DefaultReactions, else the built-in Defaults (today's).
    [CreateAssetMenu(fileName = "Reactions", menuName = "Aipocalypse/Enemies/Reactions")]
    public sealed class EnemyReactions : ScriptableObject
    {
        public List<ReactionRule> Rules = new();

        static readonly int TriggerCount = Enum.GetValues(typeof(ReactionTrigger)).Length;
        ReactionRule[][] _byTrigger;

        // The rules for `trigger`, in order (cached; no allocation after the first call).
        public ReactionRule[] For(ReactionTrigger trigger)
        {
            if (_byTrigger == null)
                _byTrigger = Index(Rules);
            int i = (int)trigger;
            return i >= 0 && i < _byTrigger.Length ? _byTrigger[i] : Array.Empty<ReactionRule>();
        }

        void OnValidate() => _byTrigger = null;

        static ReactionRule[][] Index(List<ReactionRule> rules)
        {
            var lists = new List<ReactionRule>[TriggerCount];
            foreach (ReactionRule rule in rules)
                if (rule != null)
                    (lists[(int)rule.Trigger] ??= new List<ReactionRule>()).Add(rule);
            var result = new ReactionRule[TriggerCount][];
            for (int i = 0; i < TriggerCount; i++)
                result[i] = lists[i] != null ? lists[i].ToArray() : Array.Empty<ReactionRule>();
            return result;
        }

        // Today's behaviour, for kinds and tests without an asset (and the seed of Data/Enemies/Reactions_Default).
        public static List<ReactionRule> DefaultRules() => new()
        {
            new ReactionRule { Trigger = ReactionTrigger.Noise, Response = ReactionResponse.Search },
            new ReactionRule { Trigger = ReactionTrigger.NoiseClose, Response = ReactionResponse.SearchUrgent },
            new ReactionRule { Trigger = ReactionTrigger.ShotAt, Response = ReactionResponse.SearchUrgent },
            new ReactionRule { Trigger = ReactionTrigger.ShotAt, Response = ReactionResponse.CallNeighbours },
            new ReactionRule { Trigger = ReactionTrigger.BodyFound, Response = ReactionResponse.Alarm },
            new ReactionRule { Trigger = ReactionTrigger.BodyFound, Response = ReactionResponse.SearchUrgent },
            new ReactionRule { Trigger = ReactionTrigger.BodyFound, Response = ReactionResponse.CallNeighbours },
            new ReactionRule { Trigger = ReactionTrigger.SpottedPlayer, Response = ReactionResponse.CallNeighbours },
            new ReactionRule { Trigger = ReactionTrigger.PackSpotted, Response = ReactionResponse.SearchUrgent },
            new ReactionRule { Trigger = ReactionTrigger.LeaderDied, Response = ReactionResponse.Flee, Seconds = 4f, BlockedBy = CreatureTag.Leader },
        };

        static EnemyReactions _builtIn;

        // The built-in rules as an asset in memory (made once).
        public static EnemyReactions BuiltIn
        {
            get
            {
                if (_builtIn != null)
                    return _builtIn;
                _builtIn = CreateInstance<EnemyReactions>();
                _builtIn.hideFlags = HideFlags.HideAndDontSave;
                _builtIn.Rules = DefaultRules();
                return _builtIn;
            }
        }
    }
}
