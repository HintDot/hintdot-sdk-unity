using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace HintDotSdk.Samples.Tests
{
    /*
     * Escape, or a gamepad's B, in the Feedback Form sample. Both input modules pass it to the selected object as
     * Cancel, and the tests do the same. Run with scripts/test-sample.ps1: a sample is not compiled inside its package.
     */
    public sealed class FeedbackFormCancelTests
    {
        private HintDotFeedbackForm form;
        private TMP_InputField message;

        [UnitySetUp]
        public IEnumerator OpenTheForm()
        {
            string path = AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("HintDotFeedbackForm t:Prefab")[0]);
            form = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path)).GetComponent<HintDotFeedbackForm>();
            message = form.GetComponentInChildren<TMP_InputField>(true);
            yield return OpenAndWaitForTyping();
        }

        [UnityTearDown]
        public IEnumerator RemoveTheForm()
        {
            Object.Destroy(form.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheFirstCancelEndsTheTypingAndTheNextClosesTheForm()
        {
            message.text = "The door is stuck";

            Cancel();
            yield return Frames(3);
            Assert.IsTrue(form.IsOpen, "the first Cancel keeps the form open");
            Assert.IsFalse(message.isFocused, "the first Cancel ends the typing");
            Assert.AreEqual("The door is stuck", message.text);

            Cancel();
            yield return Frames(3);
            Assert.IsFalse(form.IsOpen, "the second Cancel closes the form");
        }

        /* The field may read Escape from the keyboard and end the typing before Cancel comes in the same frame. */
        [UnityTest]
        public IEnumerator ACancelInTheFrameTheFieldEndedTheTypingKeepsTheFormOpen()
        {
            message.ProcessEvent(Event.KeyboardEvent("escape"));
            message.DeactivateInputField();
            Assert.IsFalse(message.isFocused);

            Cancel();
            yield return Frames(3);
            Assert.IsTrue(form.IsOpen);
        }

        [UnityTest]
        public IEnumerator AReopenedFormTakesTwoCancelsAgain()
        {
            Cancel();
            yield return Frames(3);
            Cancel();
            yield return Frames(3);
            Assert.IsFalse(form.IsOpen);

            yield return OpenAndWaitForTyping();
            Cancel();
            yield return Frames(3);
            Assert.IsTrue(form.IsOpen);
            Cancel();
            Assert.IsFalse(form.IsOpen);
        }

        private IEnumerator OpenAndWaitForTyping()
        {
            form.Open();
            /* The form waits up to a second for its screenshot. */
            float startedAt = Time.realtimeSinceStartup;
            while (!message.isFocused && Time.realtimeSinceStartup - startedAt < 5f)
            {
                yield return null;
            }

            yield return Frames(2);
            Assert.IsTrue(message.isFocused, "an open form is ready to type in");
        }

        private static void Cancel()
        {
            EventSystem events = EventSystem.current;
            ExecuteEvents.Execute(events.currentSelectedGameObject, new BaseEventData(events), ExecuteEvents.cancelHandler);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }
    }
}
