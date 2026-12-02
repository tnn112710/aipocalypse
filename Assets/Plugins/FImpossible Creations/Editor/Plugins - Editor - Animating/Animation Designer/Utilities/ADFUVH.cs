using UnityEditor;

namespace FIMSpace
{
    /// <summary> 
    /// FUVH - Fimpossible Unity Versions Helper. 
    /// It is implementing unity's #ifdefs so you can use methods from this class to avoid dirty code.
    /// </summary>
    public static class ADFUVH
    {
        public static void ImportPackage( string path, bool interactive )
        {
#if UNITY_6000_7_OR_NEWER
            UnityEditor.AssetPackage.Package.Import( path, interactive );
#else
            AssetDatabase.ImportPackage( path, interactive );
#endif
        }

        public static System.Reflection.Assembly[] GetCurrentAssemblies()
        {
#if UNITY_6000_7_OR_NEWER
            var assem = UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies();
            var asArray = new System.Reflection.Assembly[assem.Count];
            for( int i = 0; i < assem.Count; i++ ) asArray[i] = assem[i] as System.Reflection.Assembly;
            return asArray;
#else
            return System.AppDomain.CurrentDomain.GetAssemblies();
#endif
        }
    }
}
