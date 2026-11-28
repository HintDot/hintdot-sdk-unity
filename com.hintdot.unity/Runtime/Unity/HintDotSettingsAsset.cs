using UnityEngine;

namespace HintDotSdk
{
    /// <summary>
    /// The settings as a project asset. Saved as <c>Resources/HintDotSettings.asset</c> with
    /// <see cref="AutoInitialize"/> on, it starts the SDK before the first scene loads, with no code.
    /// </summary>
    [CreateAssetMenu(fileName = ResourceName, menuName = "HintDot/Settings")]
    public sealed class HintDotSettingsAsset : ScriptableObject
    {
        /// <summary>The name the asset is loaded by from a <c>Resources</c> folder.</summary>
        public const string ResourceName = "HintDotSettings";

        /// <summary>Start the SDK before the first scene loads. Off: the game calls <see cref="HintDot.Init"/>.</summary>
        [Tooltip("Start the SDK before the first scene loads. Off: call HintDot.Init from code.")]
        public bool AutoInitialize = true;

        /// <summary>The settings passed to <see cref="HintDot.Init"/>. Never <c>null</c> for an asset Unity loaded.</summary>
        public HintDotSettings Settings = new HintDotSettings();
    }
}
