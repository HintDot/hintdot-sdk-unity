using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM && HINTDOT_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace HintDotSdk.Samples
{
    /*
     * What the form needs from the game's input while it is open: an event system, a free cursor, and a selection that
     * stays inside the form, so a gamepad does not walk into the game's menu under it.
     */
    internal sealed class HintDotFeedbackInput
    {
        private readonly Transform form;
        private GameObject ownEventSystem;
        private GameObject selectedBefore;
        private GameObject lastSelected;
        private CursorLockMode lockBefore;
        private bool visibleBefore;
        private bool cursorFreed;

        internal HintDotFeedbackInput(Transform form)
        {
            this.form = form;
        }

        internal void Begin(bool freeCursor)
        {
            if (EventSystem.current == null)
            {
                ownEventSystem = CreateEventSystem();
            }

            selectedBefore = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            lastSelected = null;
            cursorFreed = freeCursor;
            if (freeCursor)
            {
                lockBefore = Cursor.lockState;
                visibleBefore = Cursor.visible;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        internal void End()
        {
            if (cursorFreed)
            {
                Cursor.lockState = lockBefore;
                Cursor.visible = visibleBefore;
                cursorFreed = false;
            }

            EventSystem events = EventSystem.current;
            if (events != null && !events.alreadySelecting)
            {
                events.SetSelectedGameObject(selectedBefore != null ? selectedBefore : null);
            }

            if (ownEventSystem != null)
            {
                Object.Destroy(ownEventSystem);
                ownEventSystem = null;
            }
        }

        internal void Select(Component control)
        {
            EventSystem events = EventSystem.current;
            if (events != null && control != null)
            {
                events.SetSelectedGameObject(control.gameObject);
                lastSelected = control.gameObject;
            }
        }

        /*
         * Once a frame while open. `fallback` is selected when nothing is, so a gamepad has where to start from after
         * a click beside the controls.
         */
        internal void KeepInside(Component fallback)
        {
            EventSystem events = EventSystem.current;
            if (events == null)
            {
                return;
            }

            GameObject now = events.currentSelectedGameObject;
            if (now != null && now.activeInHierarchy && now.transform.IsChildOf(form))
            {
                lastSelected = now;
                return;
            }

            bool lastUsable = now != null && lastSelected != null && lastSelected.activeInHierarchy;
            GameObject back = lastUsable ? lastSelected : fallback != null ? fallback.gameObject : null;
            if (back != null && !events.alreadySelecting)
            {
                events.SetSelectedGameObject(back);
            }
        }

        /* An event system for the input the project uses. */
        internal static GameObject CreateEventSystem()
        {
            var events = new GameObject("HintDot Feedback EventSystem");
            events.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && HINTDOT_INPUT_SYSTEM
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#elif ENABLE_LEGACY_INPUT_MANAGER
            events.AddComponent<StandaloneInputModule>();
#endif
            return events;
        }
    }
}
