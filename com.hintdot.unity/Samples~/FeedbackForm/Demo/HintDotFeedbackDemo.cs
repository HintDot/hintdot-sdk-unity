using System;
using System.Collections.Generic;
using HintDotSdk.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HintDotSdk.Samples
{
    /// <summary>
    /// How a game uses the feedback form: it hands over the player's save and opens the form from its own button. To
    /// send, the project needs its own Resources/HintDotSettings. Without it the form opens, but does not send.
    /// </summary>
    public sealed class HintDotFeedbackDemo : MonoBehaviour
    {
        private const string NoSettings = "HintDot is not started: no settings found.\n"
                                          + "1. Create the folder Assets/Resources, if there is none.\n"
                                          + "2. In it choose Create \u2192 HintDot \u2192 Settings and keep the name HintDotSettings.\n"
                                          + "3. Fill in Debug Api Key and Endpoint: copy both from your app's Setup screen on app.hintdot.com.\n"
                                          + "4. Press Play again.";

        private const string SettingsNotUsed = "HintDot is not started, though its settings are there. Fill in Debug Api Key and "
                                               + "Endpoint from your app's Setup screen on app.hintdot.com, keep Auto Initialize on and press Play again.";

        [SerializeField]
        [Tooltip("Optional: your settings asset, when it does not start HintDot by itself.")]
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

            if (HintDot.IsInitialized)
            {
                return;
            }

            if (settings == null)
            {
                bool found = Resources.Load<HintDotSettingsAsset>(HintDotSettingsAsset.ResourceName) != null;
                Debug.LogWarning("[HintDot sample] " + (found ? SettingsNotUsed : NoSettings), this);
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
