using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Base asset that maps animator state names to the integer written to the animator's StateID parameter.
    /// The core only knows Locomotion and Jump. Each asset (system) derives its own asset and adds its states.
    /// </summary>
    public abstract class CharacterAnimationStateIdsBase : ScriptableObject
    {
        /// <summary>Name of the default state used when nothing else is playing.</summary>
        public const string LocomotionName = "Locomotion";

        /// <summary>Name of the jump state.</summary>
        public const string JumpName = "Jump";

        private const int LocomotionDefaultId = 0;
        private const int JumpDefaultId = 1;
        private const int MissingId = -1;

        /// <summary>A single named animator state and its id.</summary>
        [Serializable]
        public struct Entry
        {
            [Tooltip("Readable name of the state, used by code to look the id up.")]
            public string stateName;

            [Tooltip("Value written to the animator's StateID parameter. Must be unique.")]
            public int id;
        }

        [Tooltip("All animator states and their StateID values.")]
        [SerializeField] private List<Entry> entries = new List<Entry>
        {
            new Entry { stateName = LocomotionName, id = LocomotionDefaultId },
            new Entry { stateName = JumpName, id = JumpDefaultId },
        };

        /// <summary>All configured entries.</summary>
        public IReadOnlyList<Entry> Entries => entries;

        /// <summary>Looks up the id of a state by name.</summary>
        /// <param name="stateName">Name of the state, case sensitive.</param>
        /// <param name="id">The id when found.</param>
        /// <returns>True if the state exists.</returns>
        public bool TryGetId(string stateName, out int id)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].stateName == stateName)
                {
                    id = entries[i].id;
                    return true;
                }
            }

            id = MissingId;
            return false;
        }

        /// <summary>Adds an entry if no entry with that name exists yet. Intended for derived assets to register their default states.</summary>
        /// <param name="stateName">Name of the state.</param>
        /// <param name="id">Default StateID value.</param>
        protected void AddDefaultEntry(string stateName, int id)
        {
            if (!TryGetId(stateName, out _))
            {
                entries.Add(new Entry { stateName = stateName, id = id });
            }
        }

        private void OnValidate()
        {
            HashSet<int> seenIds = new HashSet<int>();
            for (int i = 0; i < entries.Count; i++)
            {
                if (!seenIds.Add(entries[i].id))
                {
                    Debug.LogWarning($"{GetType().Name} '{name}': duplicate id {entries[i].id} on '{entries[i].stateName}'.", this);
                }
            }
        }
    }
}
