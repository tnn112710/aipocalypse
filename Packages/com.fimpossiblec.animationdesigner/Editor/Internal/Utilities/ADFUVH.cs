using UnityEditor;

#if UNITY_6000_4_OR_NEWER
using ObjectId = UnityEngine.EntityId;
#else
using ObjectId = System.Int32;
#endif

namespace FimpossibleC.AnimationDesignerInternal
{
    /// <summary> 
    /// FUVH - Fimpossible Unity Versions Helper. 
    /// It is implementing unity's #ifdefs so you can use methods from this class to avoid dirty code.
    /// </summary>
    public static class ADFUVH
    {
        internal static ObjectId GetObjectId(UnityEngine.Object target)
        {
#if UNITY_6000_4_OR_NEWER
            return target ? target.GetEntityId() : UnityEngine.EntityId.None;
#else
            return target ? target.GetInstanceID() : 0;
#endif
        }

        public static void ImportPackage(string path, bool interactive)
        {
#if UNITY_6000_6_OR_NEWER
            UnityEditor.AssetPackage.Package.Import(path, interactive);
#else
            AssetDatabase.ImportPackage(path, interactive);
#endif
        }

        public static System.Reflection.Assembly[] GetCurrentAssemblies()
        {
#if UNITY_6000_6_OR_NEWER
            var assemblies = UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies();
            var result = new System.Reflection.Assembly[assemblies.Count];

            for (int i = 0; i < result.Length; i++) result[i] = assemblies[i];

            return result;
#else
            return System.AppDomain.CurrentDomain.GetAssemblies();
#endif
        }
    }

}
