using System.Collections.Generic;
using UnityEngine;

namespace SunfishCreations.Controller.Mobile
{
    /// <summary>
    /// Registry of the <see cref="IMobileContextAction"/>s currently offered by the game. Lets other systems add buttons
    /// to the mobile controls without the controls knowing about them.
    /// </summary>
    public static class MobileContextActions
    {
        private static readonly List<IMobileContextAction> registeredActions = new List<IMobileContextAction>();
        private static readonly List<IMobileSessionControls> registeredSessions = new List<IMobileSessionControls>();

        // Play mode can be entered without a domain reload, which would keep actions from the previous run.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            registeredActions.Clear();
            registeredSessions.Clear();
        }

        /// <summary>Adds an action to the registry. Does nothing if it is already registered.</summary>
        /// <param name="action">Action to offer on the mobile context button.</param>
        public static void Register(IMobileContextAction action)
        {
            if (action != null && !registeredActions.Contains(action))
            {
                registeredActions.Add(action);
            }
        }

        /// <summary>Removes an action from the registry.</summary>
        /// <param name="action">Action to stop offering.</param>
        public static void Unregister(IMobileContextAction action)
        {
            registeredActions.Remove(action);
        }

        /// <summary>Adds a session to the registry. Does nothing if it is already registered.</summary>
        /// <param name="session">Session whose Use and Secondary Action buttons the mobile controls should show.</param>
        public static void Register(IMobileSessionControls session)
        {
            if (session != null && !registeredSessions.Contains(session))
            {
                registeredSessions.Add(session);
            }
        }

        /// <summary>Removes a session from the registry.</summary>
        /// <param name="session">Session to stop tracking.</param>
        public static void Unregister(IMobileSessionControls session)
        {
            registeredSessions.Remove(session);
        }

        /// <summary>Finds the first registered session that is currently running.</summary>
        /// <param name="session">The running session, or null.</param>
        /// <returns>True if a session is running.</returns>
        public static bool TryGetActiveSession(out IMobileSessionControls session)
        {
            foreach (IMobileSessionControls candidate in registeredSessions)
            {
                if (candidate.IsSessionActive)
                {
                    session = candidate;
                    return true;
                }
            }

            session = null;
            return false;
        }

        /// <summary>Finds the first registered action that is currently available.</summary>
        /// <param name="action">The available action, or null.</param>
        /// <returns>True if an action is available.</returns>
        public static bool TryGetAvailable(out IMobileContextAction action)
        {
            foreach (IMobileContextAction candidate in registeredActions)
            {
                if (candidate.IsAvailable)
                {
                    action = candidate;
                    return true;
                }
            }

            action = null;
            return false;
        }
    }
}
