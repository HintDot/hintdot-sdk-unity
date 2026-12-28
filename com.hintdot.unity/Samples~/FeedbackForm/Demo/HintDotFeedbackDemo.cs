using System;
using System.Collections.Generic;
using HintDotSdk.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HintDotSdk.Samples
{
    /// <summary>
    /// How a game uses the feedback form: it starts HintDot, hands over the player's save and opens the form from its
    /// own button. Fill DebugApiKey in HintDotFeedbackDemoSettings to send. Without it the form opens, but does not send.
    /// </summary>
    public sealed class HintDotFeedbackDemo : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Used when nothing has started HintDot yet.")]
        private HintDotSettingsAsset settings = null;
        [SerializeField]
        private HintDotFeedbackForm form = null;
        [SerializeField]
        private Button openForm = null;
        [SerializeField]
        private Button changeTheme = null;
        [SerializeField]
        [Tooltip("On the Change theme button: the window colour of the theme in use.")]
        private Image themeColor = null;
        [SerializeField]
        private HintDotFeedbackTheme[] themes = null;

        private int theme;

        private void Start()
        {
            /* A game has its own. The demo makes one, for the input this project uses. */
            if (EventSystem.current == null)
            {
                HintDotFeedbackInput.CreateEventSystem();
            }
        }

        private void Awake()
        {
            /* A game returns its real save here, or null when there is none. */
            HintDot.SetFeedbackSaveProvider(() => HintDotSave.FromBytes("demo-save.json",
                System.Text.Encoding.UTF8.GetBytes("{\"level\":1}")));
            openForm.onClick.AddListener(() => form.Open(new Dictionary<string, object> { ["level"] = 1 }));
            changeTheme.onClick.AddListener(() =>
            {
                theme = (theme + 1) % themes.Length;
                form.Theme = themes[theme];
                ShowTheme();
            });
            ShowTheme();

            if (settings == null || HintDot.IsInitialized)
            {
                return;
            }

            try
            {
                HintDot.Init(settings.Settings);
                /*
                 * The demo says yes for the player, so its messages carry a session and wait on disk. A real game asks
                 * first, and calls this with the player's answer.
                 */
                HintDot.SetConsent(true);
            }
            catch (ArgumentException e)
            {
                Debug.LogWarning("[HintDot sample] " + e.Message + " Fill it in " + settings.name + ".", settings);
            }
        }

        private void ShowTheme()
        {
            if (themeColor == null)
            {
                /* The Editor keeps an open scene as it was when the sample is imported again over it. */
                Debug.LogWarning("[HintDot sample] This scene is older than its script. Open FeedbackFormDemo again and do "
                                 + "not save this copy.", this);
                return;
            }

            themeColor.color = form.Theme.Panel;
        }
    }
}
