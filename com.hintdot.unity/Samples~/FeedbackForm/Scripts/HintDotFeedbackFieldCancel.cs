using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HintDotSdk.Samples
{
    /*
     * Cancel (Escape, a gamepad's B) in a text field: the first ends the typing, the next one goes to the form. The
     * form adds it itself. It runs after the field, whose own LateUpdate is where the typing starts.
     */
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(TMP_InputField))]
    internal sealed class HintDotFeedbackFieldCancel : MonoBehaviour, ICancelHandler
    {
        internal Action Cancelled;

        private TMP_InputField field;

        /* As of the last frame: the field may have ended the typing in this one, before Cancel came here. */
        private bool wasTyping;

        private void Awake()
        {
            field = GetComponent<TMP_InputField>();
        }

        private void OnDisable()
        {
            wasTyping = false;
        }

        private void LateUpdate()
        {
            wasTyping = field.isFocused;
        }

        public void OnCancel(BaseEventData eventData)
        {
            if (wasTyping || field.isFocused)
            {
                /* TextMesh Pro 3 has no Cancel of its own, so a gamepad's B would not end the typing. */
                field.DeactivateInputField();
                return;
            }

            Cancelled?.Invoke();
        }
    }
}
