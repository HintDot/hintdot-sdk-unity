using System;
using System.Collections.Generic;
using UnityEngine;

namespace HintDotSdk
{
    /// <summary>
    /// What the game reports about the machine on <c>session_start</c>
    /// and its platform tag. Reads Unity APIs, so <see cref="Read"/> must run on the main thread.
    /// </summary>
    public static class DeviceInfo
    {
        /// <summary>
        /// The hardware, OS, screen and language properties, under the keys the server moves into
        /// its own columns, plus <c>unity</c>. A key whose value Unity does not know is left out.
        /// </summary>
        public static Dictionary<string, object> Read()
        {
            var props = new Dictionary<string, object>();
            Put(props, "os_version", OsVersions.Of(SystemInfo.operatingSystem));
            Put(props, "cpu", SystemInfo.processorType);
            Put(props, "cpu_cores", SystemInfo.processorCount);
            Put(props, "ram_mb", SystemInfo.systemMemorySize);
            Put(props, "gpu", SystemInfo.graphicsDeviceName);
            Put(props, "gpu_vendor", SystemInfo.graphicsDeviceVendor);
            Put(props, "vram_mb", SystemInfo.graphicsMemorySize);
            Put(props, "graphics_api", SystemInfo.graphicsDeviceType.ToString());

            Resolution screen = Screen.currentResolution;
            if (screen.width > 0 && screen.height > 0)
            {
                props["screen"] = screen.width + "x" + screen.height;
            }

            Put(props, "refresh_hz", (int)Math.Round(screen.refreshRateRatio.value));
            Put(props, "language", LanguageCodes.Of(Application.systemLanguage));
            return props;
        }

        /// <summary>
        /// <c>windows</c>, <c>macos</c> or <c>linux</c> for the players and the Editor on those systems,
        /// <c>webgl</c> for a WebGL player, <c>ios</c> for an iPhone or iPad. Any other platform's Unity name in lower case.
        /// </summary>
        public static string Platform(RuntimePlatform platform)
        {
            switch (platform)
            {
                case RuntimePlatform.WindowsPlayer:
                case RuntimePlatform.WindowsEditor:
                case RuntimePlatform.WindowsServer:
                    return "windows";
                case RuntimePlatform.OSXPlayer:
                case RuntimePlatform.OSXEditor:
                case RuntimePlatform.OSXServer:
                    return "macos";
                case RuntimePlatform.LinuxPlayer:
                case RuntimePlatform.LinuxEditor:
                case RuntimePlatform.LinuxServer:
                    return "linux";
                case RuntimePlatform.WebGLPlayer:
                    return "webgl";
                case RuntimePlatform.IPhonePlayer:
                    return "ios";
                default:
                    return platform.ToString().ToLowerInvariant();
            }
        }

        private static void Put(Dictionary<string, object> props, string key, string value)
        {
            if (!string.IsNullOrEmpty(value) && value != SystemInfo.unsupportedIdentifier)
            {
                props[key] = value;
            }
        }

        private static void Put(Dictionary<string, object> props, string key, int value)
        {
            if (value > 0)
            {
                props[key] = value;
            }
        }
    }
}
