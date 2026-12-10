using System;
using UnityEngine;

namespace HintDotSdk
{
    /* Starts the SDK from Resources/HintDotSettings.asset before the first scene, when the asset asks for it. */
    internal static class HintDotBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoInitialize()
        {
            HintDotSettingsAsset asset = Resources.Load<HintDotSettingsAsset>(HintDotSettingsAsset.ResourceName);
            if (asset == null || !asset.AutoInitialize)
            {
                return;
            }

            try
            {
                HintDot.Init(asset.Settings);
            }
            catch (ArgumentException e)
            {
                Debug.LogWarning(UnityLog.Prefix + "Not started: " + e.Message + " Fill them in the " + HintDotSettingsAsset.ResourceName
                                 + " asset or turn Auto Initialize off.");
            }
        }
    }
}
