using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HintDotSdk.Samples
{
    /*
     * Passes Cancel (Escape, a gamepad's B) from the selected control to the form: the event system tells only the
     * selected object. The form adds it itself.
     */
    internal sealed class HintDotFeedbackCancel : MonoBehaviour, ICancelHandler
    {
        internal Action Cancelled;

        public void OnCancel(BaseEventData eventData)
        {
            Cancelled?.Invoke();
        }
    }
}
