using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Remembers which fishing mode tutorials were already shown, following the global <see cref="TutorialDisplayMode"/>:
    /// in memory for the current gameplay session, and in PlayerPrefs across sessions.
    /// </summary>
    public static class FishingTutorialHistory
    {
        private const string PlayerPrefsKeyPrefix = "SunfishCreations.ArcadeFishing.TutorialShown.";
        private const int ShownValue = 1;
        private const int NotShownValue = 0;

        private static readonly HashSet<FishingMode> ShownThisSession = new HashSet<FishingMode>();

        /// <summary>Returns true when the tutorial of the given fishing mode should be shown under the current display mode.</summary>
        /// <param name="mode">Fishing mode whose tutorial would be shown.</param>
        public static bool IsDue(FishingMode mode)
        {
            switch (ArcadeFishingGlobalSettings.CurrentTutorialDisplayMode)
            {
                case TutorialDisplayMode.Always:
                    return true;
                case TutorialDisplayMode.EverySession:
                    return !ShownThisSession.Contains(mode);
                case TutorialDisplayMode.PlayerPrefs:
                    return !ShownThisSession.Contains(mode) && UnityEngine.PlayerPrefs.GetInt(GetPlayerPrefsKey(mode), NotShownValue) != ShownValue;
                default:
                    return false;
            }
        }

        /// <summary>Records that the tutorial of the given fishing mode was shown. Saved to PlayerPrefs in Player Prefs mode.</summary>
        /// <param name="mode">Fishing mode whose tutorial was shown.</param>
        public static void MarkShown(FishingMode mode)
        {
            ShownThisSession.Add(mode);
            if (ArcadeFishingGlobalSettings.CurrentTutorialDisplayMode == TutorialDisplayMode.PlayerPrefs)
            {
                UnityEngine.PlayerPrefs.SetInt(GetPlayerPrefsKey(mode), ShownValue);
                UnityEngine.PlayerPrefs.Save();
            }
        }

        /// <summary>Forgets every shown tutorial, in this session and in PlayerPrefs, so they all show again.</summary>
        public static void ClearHistory()
        {
            ShownThisSession.Clear();
            foreach (FishingMode mode in (FishingMode[])Enum.GetValues(typeof(FishingMode)))
            {
                UnityEngine.PlayerPrefs.DeleteKey(GetPlayerPrefsKey(mode));
            }

            UnityEngine.PlayerPrefs.Save();
        }

        private static string GetPlayerPrefsKey(FishingMode mode)
        {
            return PlayerPrefsKeyPrefix + mode;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            // Play Mode can start without a domain reload, so reset here: each Play session is a new gameplay session.
            ShownThisSession.Clear();
        }
    }
}
