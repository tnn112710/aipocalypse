using UnityEditor.Animations;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow
    {
        internal AnimatorController SessionMecanimController;
        AnimatorStateMachine SessionMecanimStateMachine;
        AnimatorState SessionMecanimState;

        /// <summary> Keep Mecanim preview controllers independent for every participant </summary>
        void SampleSessionMecanim(AnimationClip clip, float time)
        {
            if (!clip) return;
            if (!currentMecanim) return;
            if (clip.length <= 0f) return;

            if (!SessionMecanimController)
            {
                SessionMecanimController = new AnimatorController { name = "ADesigner-Session-Controller", hideFlags = HideFlags.HideAndDontSave };
                SessionMecanimStateMachine = new AnimatorStateMachine { hideFlags = HideFlags.HideAndDontSave };
                SessionMecanimState = SessionMecanimStateMachine.AddState("0");
                SessionMecanimState.hideFlags = HideFlags.HideAndDontSave;
                SessionMecanimState.iKOnFeet = true;
                SessionMecanimStateMachine.defaultState = SessionMecanimState;

                SessionMecanimController.AddLayer(new AnimatorControllerLayer { name = "0", iKPass = true, defaultWeight = 1f, stateMachine = SessionMecanimStateMachine });
            }

            SessionMecanimState.motion = clip;

            AnimatorUpdateMode previousMode = currentMecanim.updateMode;

            try
            {
                currentMecanim.updateMode = AnimatorUpdateMode.UnscaledTime;
                currentMecanim.Rebind();
                currentMecanim.runtimeAnimatorController = SessionMecanimController;
                currentMecanim.Play("0", 0, time / clip.length);
                currentMecanim.Update(0f);
            }
            finally
            {
                currentMecanim.updateMode = previousMode;
            }
        }

        void ReleaseMecanimSession()
        {
            if (currentMecanim && currentMecanim.runtimeAnimatorController == SessionMecanimController)
                currentMecanim.runtimeAnimatorController = originalAnimatorController;

            if (SessionMecanimController) DestroyImmediate(SessionMecanimController);
            if (SessionMecanimState) DestroyImmediate(SessionMecanimState);
            if (SessionMecanimStateMachine) DestroyImmediate(SessionMecanimStateMachine);

            SessionMecanimController = null;
            SessionMecanimState = null;
            SessionMecanimStateMachine = null;
        }
    }

}
