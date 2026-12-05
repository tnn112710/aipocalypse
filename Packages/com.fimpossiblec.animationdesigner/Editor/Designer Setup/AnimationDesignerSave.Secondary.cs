using System;
using System.Collections.Generic;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerSave
    {
        [NonSerialized] public AnimationDesignerWindow EditorOwner;
        [NonSerialized] internal Vector3 PreviewRootModsOffset;

        public enum ESecondaryTimeMode { Seconds, Normalized }

        [Serializable]
        public class SecondaryAnimationBinding
        {
            public AnimationDesignerSave MainSave;
            public AnimationClip MainClip;
            public int MainSetHash;
            public AnimationClip Clip;
            public int SetHash;
            public ESecondaryTimeMode TimeMode;
            public float TimeOffset;
            public bool OverridePlacement;
            public Vector3 Position;
            public Vector3 Rotation;

            public bool Matches(AnimationDesignerSave save, AnimationClip clip, int hash)
            {
                return MainSave == save && MainClip == clip && MainSetHash == hash;
            }
        }

        [HideInInspector] public List<SecondaryAnimationBinding> SecondaryAnimationBindings = new List<SecondaryAnimationBinding>();

        public SecondaryAnimationBinding FindSecondaryBinding(AnimationDesignerSave mainSave, AnimationClip mainClip, int mainSetHash)
        {
            return SecondaryAnimationBindings.Find(binding => binding.Matches(mainSave, mainClip, mainSetHash));
        }
    }
}
