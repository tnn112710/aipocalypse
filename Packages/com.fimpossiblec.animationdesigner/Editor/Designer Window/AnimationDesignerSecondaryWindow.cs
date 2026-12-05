using System;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    /// <summary> Dockable view of an independently configured participant in a shared preview </summary>
    public class AnimationDesignerSecondaryWindow : AnimationDesignerWindow
    {
        internal static AnimationDesignerSecondaryWindow Open(AnimationDesignerWindow primary, AnimationDesignerSave save, Transform animator, AnimationClip clip)
        {
            AnimationDesignerSecondaryWindow window = GetWindow<AnimationDesignerSecondaryWindow>("AD Secondary", true, Type.GetType("UnityEditor.SceneHierarchyWindow,UnityEditor.dll"));
            window.titleContent = new GUIContent("AD Secondary", Resources.Load<Texture>("ADPackage/AD_Logo32"));
            window.minSize = new Vector2(340f, 400f);
            window.ConnectSecondary(primary, save, animator, clip);
            window.Show();

            return window;
        }
    }

}
