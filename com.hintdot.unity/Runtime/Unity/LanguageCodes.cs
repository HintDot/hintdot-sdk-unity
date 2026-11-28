using System.Collections.Generic;
using UnityEngine;

namespace HintDotSdk
{
    /// <summary>
    /// Unity's <see cref="SystemLanguage"/> as an ISO 639-1 code (<c>de</c>, <c>pt</c>, <c>zh-Hans</c>),
    /// the form the web tracker sends, so one Languages report reads both.
    /// </summary>
    public static class LanguageCodes
    {
        private static readonly Dictionary<SystemLanguage, string> Codes = new Dictionary<SystemLanguage, string>
        {
            [SystemLanguage.Afrikaans] = "af",
            [SystemLanguage.Arabic] = "ar",
            [SystemLanguage.Basque] = "eu",
            [SystemLanguage.Belarusian] = "be",
            [SystemLanguage.Bulgarian] = "bg",
            [SystemLanguage.Catalan] = "ca",
            [SystemLanguage.Chinese] = "zh",
            [SystemLanguage.ChineseSimplified] = "zh-Hans",
            [SystemLanguage.ChineseTraditional] = "zh-Hant",
            [SystemLanguage.Czech] = "cs",
            [SystemLanguage.Danish] = "da",
            [SystemLanguage.Dutch] = "nl",
            [SystemLanguage.English] = "en",
            [SystemLanguage.Estonian] = "et",
            [SystemLanguage.Faroese] = "fo",
            [SystemLanguage.Finnish] = "fi",
            [SystemLanguage.French] = "fr",
            [SystemLanguage.German] = "de",
            [SystemLanguage.Greek] = "el",
            [SystemLanguage.Hebrew] = "he",
            [SystemLanguage.Hindi] = "hi",
            [SystemLanguage.Hungarian] = "hu",
            [SystemLanguage.Icelandic] = "is",
            [SystemLanguage.Indonesian] = "id",
            [SystemLanguage.Italian] = "it",
            [SystemLanguage.Japanese] = "ja",
            [SystemLanguage.Korean] = "ko",
            [SystemLanguage.Latvian] = "lv",
            [SystemLanguage.Lithuanian] = "lt",
            [SystemLanguage.Norwegian] = "no",
            [SystemLanguage.Polish] = "pl",
            [SystemLanguage.Portuguese] = "pt",
            [SystemLanguage.Romanian] = "ro",
            [SystemLanguage.Russian] = "ru",
            [SystemLanguage.SerboCroatian] = "sh",
            [SystemLanguage.Slovak] = "sk",
            [SystemLanguage.Slovenian] = "sl",
            [SystemLanguage.Spanish] = "es",
            [SystemLanguage.Swedish] = "sv",
            [SystemLanguage.Thai] = "th",
            [SystemLanguage.Turkish] = "tr",
            [SystemLanguage.Ukrainian] = "uk",
            [SystemLanguage.Vietnamese] = "vi",
        };

        /// <summary>The code of <paramref name="language"/>. <c>null</c> for <c>Unknown</c> and unmapped values.</summary>
        public static string Of(SystemLanguage language)
        {
            return Codes.TryGetValue(language, out string code) ? code : null;
        }
    }
}
