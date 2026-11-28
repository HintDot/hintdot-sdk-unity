namespace HintDotSdk
{
    /// <summary>The kind of build the game runs as, which picks one of the keys in <see cref="HintDotSettings"/>.</summary>
    public enum BuildKind
    {
        /// <summary>The Editor or a development build: <see cref="HintDotSettings.DebugApiKey"/>.</summary>
        Debug,

        /// <summary>A regular build with the scripting define <c>HINTDOT_PLAYTEST</c>: <see cref="HintDotSettings.PlaytestApiKey"/>.</summary>
        Playtest,

        /// <summary>Any other regular build: <see cref="HintDotSettings.ApiKey"/>.</summary>
        Release,
    }

    /// <summary>
    /// Picks the key for the running build: one app per build kind, so
    /// play from the Editor or from playtesters never mixes into the players' data.
    /// </summary>
    public static class BuildKeys
    {
        /// <summary>
        /// The running build's kind. <c>HINTDOT_PLAYTEST</c> is read at compile time from the Build Profile's
        /// scripting defines and has no effect in the Editor or a development build.
        /// </summary>
        public static BuildKind Current
        {
            get
            {
                if (UnityEngine.Application.isEditor || UnityEngine.Debug.isDebugBuild)
                {
                    return BuildKind.Debug;
                }
#if HINTDOT_PLAYTEST
                return BuildKind.Playtest;
#else
                return BuildKind.Release;
#endif
            }
        }

        /// <summary>
        /// The key of <paramref name="kind"/>, trimmed. Empty when the developer left it blank.
        /// Never falls back to another kind's key.
        /// </summary>
        public static string For(HintDotSettings settings, BuildKind kind)
        {
            string key;
            switch (kind)
            {
                case BuildKind.Debug:
                    key = settings.DebugApiKey;
                    break;
                case BuildKind.Playtest:
                    key = settings.PlaytestApiKey;
                    break;
                default:
                    key = settings.ApiKey;
                    break;
            }

            return (key ?? string.Empty).Trim();
        }
    }
}
