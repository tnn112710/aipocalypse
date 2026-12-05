using System;
using System.Collections.Generic;

namespace FimpossibleC.AnimationDesigner
{
#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class ADModuleDirectories
    {
        static readonly SortedDictionary<string, string> folders = new SortedDictionary<string, string>(StringComparer.Ordinal);

        internal static IEnumerable<KeyValuePair<string, string>> Registered => folders;

        /// <summary> Registers a project-relative preset folder under a group in the module selector </summary>
        public static void Register(string folder, string menuGroup)
        {
            if (string.IsNullOrWhiteSpace(folder)) throw new ArgumentException(nameof(folder));
            if (string.IsNullOrWhiteSpace(menuGroup)) throw new ArgumentException(nameof(menuGroup));

            string path = folder.Replace('\\', '/').TrimEnd('/');
            folders[path] = menuGroup.Trim().Trim('/');
        }
    }

}
