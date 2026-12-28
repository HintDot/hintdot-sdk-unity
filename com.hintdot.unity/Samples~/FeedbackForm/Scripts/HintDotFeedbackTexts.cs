using UnityEngine;

namespace HintDotSdk.Samples
{
    /// <summary>
    /// Every text of the feedback form. For another language make an asset of it and set
    /// <see cref="HintDotFeedbackForm.Texts"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "HintDot/Feedback Texts", fileName = "HintDotFeedbackTexts")]
    public sealed class HintDotFeedbackTexts : ScriptableObject
    {
        [Header("The form")]
        public string Title = "Send feedback";
        public string Bug = "Bug";
        public string Idea = "Idea";
        public string Other = "Other";
        public string Placeholder = "What happened?";
        public string AttachScreenshot = "Attach screenshot";
        public string MarkUp = "Mark up";
        public string AttachSave = "Attach save";
        [Tooltip("What a save is, for the player.")]
        public string AttachSaveHint = "Your progress, to replay the bug";
        [Tooltip("The game is still making the save. The player may send without waiting.")]
        public string TakingSave = "Being prepared, follows your message while the game runs";
        public string NoSave = "The save could not be taken";
        public string AttachDetails = "Attach technical details";
        [Tooltip("What goes with the details. Keep it true: the player agrees to this list.")]
        public string AttachDetailsHint = "Game version, platform and the last lines of the game log";
        public string Send = "Send";
        public string Cancel = "Cancel";
        public string NotSent = "The message could not be sent";

        [Header("After sending")]
        public string ThanksTitle = "Thank you!";
        public string ThanksText = "Your message goes to the developers";
        public string Close = "Close";

        [Header("The screenshot editor")]
        public string Pen = "Pen";
        public string Hide = "Hide";
        public string Undo = "Undo";
        public string Clear = "Clear";
        public string Done = "Done";
    }
}
