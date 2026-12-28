using UnityEngine;

namespace HintDotSdk
{
    /// <summary>
    /// The long side of a feedback screenshot (<see cref="HintDotSettings.ScreenshotSize"/>). A larger screen is scaled
    /// down to it, a smaller one is kept as it is.
    /// </summary>
    public enum HintDotScreenshotSize
    {
        /// <summary>854 pixels, about 480p.</summary>
        [InspectorName("Small (854 px)")]
        Small = 854,

        /// <summary>1280 pixels, about 720p. The default: enough to show the place and the problem.</summary>
        [InspectorName("Medium (1280 px)")]
        Medium = 1280,

        /// <summary>1920 pixels, about 1080p.</summary>
        [InspectorName("Large (1920 px)")]
        Large = 1920,
    }
}
