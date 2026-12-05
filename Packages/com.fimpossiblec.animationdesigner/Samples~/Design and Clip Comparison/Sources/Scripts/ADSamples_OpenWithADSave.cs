using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public class ADSamples_OpenWithADSave : MonoBehaviour
    {
#if UNITY_EDITOR

        public AnimationDesignerSave TargetSaveFile;


        [UnityEditor.CanEditMultipleObjects]
        [UnityEditor.CustomEditor(typeof( ADSamples_OpenWithADSave ) )]
        public class ADSamples_OpenWithADSaveEditor : UnityEditor.Editor
        {
            public override void OnInspectorGUI()
            {
                DrawDefaultInspector();

                ADSamples_OpenWithADSave sample = (ADSamples_OpenWithADSave)target;
                Animator animator = sample.GetComponentInParent<Animator>();

                GUILayout.Space( 4f );

                bool previousEnabled = GUI.enabled;
                GUI.enabled = previousEnabled && sample.TargetSaveFile && animator;
                bool openClicked = GUILayout.Button( "Open In Animation Designer" );
                GUI.enabled = previousEnabled;

                if( openClicked ) AnimationDesignerWindow.SwitchEditingSaveFile( sample.TargetSaveFile, animator );
            }
        }
#endif
    }
}
