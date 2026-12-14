using System.Text.RegularExpressions;

namespace HintDotSdk
{
    /// <summary>
    /// Unity's <c>SystemInfo.operatingSystem</c> as the <c>os_version</c> the game sends.
    /// </summary>
    internal static class OsVersions
    {
        private static readonly Regex Android = new Regex(@"^Android OS (\S+) / API-(\d+)\b");

        /// <summary>
        /// Android's <c>Android OS 14 / API-34 (UP1A.231005.007/A528BXXSBGYI3)</c> becomes <c>Android 14 (API 34)</c>,
        /// the form the Flutter SDK sends. The firmware build is dropped: each phone model has its own,
        /// so one Android version would split into hundreds of rows. Any other text is returned as it is.
        /// </summary>
        public static string Of(string operatingSystem)
        {
            if (operatingSystem == null)
            {
                return null;
            }

            Match android = Android.Match(operatingSystem);
            return android.Success
                ? "Android " + android.Groups[1].Value + " (API " + android.Groups[2].Value + ")"
                : operatingSystem;
        }
    }
}
