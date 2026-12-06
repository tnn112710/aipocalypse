using System.Diagnostics;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Trace logging for the fishing flow (bites, nibbles, catches, area changes). These calls are compiled out unless the
    /// <see cref="VerboseDefine"/> scripting define is added in Player Settings, so they cost nothing in a normal build.
    /// </summary>
    public static class FishingLog
    {
        /// <summary>Scripting define that turns verbose fishing logs on.</summary>
        public const string VerboseDefine = "SUNFISH_FISHING_VERBOSE";

        /// <summary>
        /// Logs a trace message about the fishing flow. Only compiled when <see cref="VerboseDefine"/> is defined, so the
        /// message string is not even built otherwise.
        /// </summary>
        /// <param name="message">Message to log.</param>
        /// <param name="context">Object highlighted when the message is clicked in the Console.</param>
        [Conditional(VerboseDefine)]
        public static void Verbose(string message, Object context = null)
        {
            Debug.Log(message, context);
        }
    }
}
