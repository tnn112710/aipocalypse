using System.Collections.Generic;

namespace FimpossibleC.AnimationDesignerInternal
{
    /// <summary>
    /// FM: Class which contains many helpful logic methods
    /// </summary>
    public static class ADLogicMethods
    {

        #region Lerping

        public static float InverseLerpUnclamped(float xx, float yy, float value)
        {
            if (yy - xx == 0f) return 0f; else return (value - xx) / (yy - xx);
        }

        #endregion

        public static bool ContainsIndex<T>(this List<T> list, int i, bool falseIfNull = true) where T : class
        {
            if (list == null) return false;
            if (i < 0) return false;
            if (i >= list.Count) return false;
            if (falseIfNull) if (list[i] == null) return false;
            return true;
        }
    }

}