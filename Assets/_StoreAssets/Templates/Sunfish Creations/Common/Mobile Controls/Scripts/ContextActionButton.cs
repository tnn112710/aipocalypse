using UnityEngine;
using UnityEngine.EventSystems;

namespace SunfishCreations.Controller.Mobile
{
    /// <summary>
    /// On-screen button that performs the <see cref="IMobileContextAction"/> assigned to it when tapped.
    /// </summary>
    public class ContextActionButton : MonoBehaviour, IPointerClickHandler
    {
        /// <summary>Action performed on tap. Assigned by <see cref="ContextActionButtonsPresenter"/>.</summary>
        public IMobileContextAction Action { get; set; }

        /// <summary>Performs the assigned action if it is still available.</summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (Action != null && Action.IsAvailable)
            {
                Action.Perform();
            }
        }
    }
}
