using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace HintDotSdk.Tests
{
    public sealed class DeviceInfoTests
    {
        [Test]
        public void Read_GivesTheHardwareUnderTheServersKeys()
        {
            Dictionary<string, object> props = DeviceInfo.Read();

            Assert.That(props["os_version"], Is.EqualTo(OsVersions.Of(SystemInfo.operatingSystem)));
            Assert.That(props["cpu_cores"], Is.EqualTo(SystemInfo.processorCount));
            Assert.That(props["ram_mb"], Is.EqualTo(SystemInfo.systemMemorySize));
            Assert.That(props.ContainsKey("unity"), Is.False, "the engine version is an annotation of every event");
            Assert.That(props.Keys, Is.SubsetOf(new[]
            {
                "os_version", "cpu", "cpu_cores", "ram_mb", "gpu", "gpu_vendor", "vram_mb", "graphics_api",
                "screen", "refresh_hz", "language",
            }));
        }

        [Test]
        public void Read_GivesTheScreenAsWidthByHeight()
        {
            Dictionary<string, object> props = DeviceInfo.Read();

            /* Batch mode has no screen: then both keys are left out, never sent empty. */
            if (props.TryGetValue("screen", out object screen))
            {
                Assert.That(screen, Does.Match("^[0-9]+x[0-9]+$"));
            }

            if (props.TryGetValue("refresh_hz", out object hz))
            {
                Assert.That((int)hz, Is.GreaterThan(0));
            }
        }

        [TestCase(RuntimePlatform.WindowsPlayer, "windows")]
        [TestCase(RuntimePlatform.WindowsEditor, "windows")]
        [TestCase(RuntimePlatform.OSXPlayer, "macos")]
        [TestCase(RuntimePlatform.LinuxEditor, "linux")]
        [TestCase(RuntimePlatform.Android, "android")]
        [TestCase(RuntimePlatform.IPhonePlayer, "ios")]
        public void Platform_IsTheServersTag(RuntimePlatform platform, string tag)
        {
            Assert.That(DeviceInfo.Platform(platform), Is.EqualTo(tag));
        }

        /* Android's own string carries the firmware build, so every phone model would be its own version. */
        [TestCase("Android OS 14 / API-34 (UP1A.231005.007/A528BXXSBGYI3)", "Android 14 (API 34)")]
        [TestCase("Android OS 9 / API-28 (PPR1.180610.011/G960FXXU2CRLI)", "Android 9 (API 28)")]
        [TestCase("Android OS 12.1 / API-32 (SP2A.220505.002/8353555)", "Android 12.1 (API 32)")]
        [TestCase("Windows 11  (10.0.22631) 64bit", "Windows 11  (10.0.22631) 64bit")]
        [TestCase("iOS 17.5.1", "iOS 17.5.1")]
        [TestCase("Android OS", "Android OS")]
        public void OsVersion_DropsAndroidsFirmwareBuild(string operatingSystem, string sent)
        {
            Assert.That(OsVersions.Of(operatingSystem), Is.EqualTo(sent));
        }

        [TestCase(SystemLanguage.German, "de")]
        [TestCase(SystemLanguage.ChineseSimplified, "zh-Hans")]
        [TestCase(SystemLanguage.Russian, "ru")]
        [TestCase(SystemLanguage.Unknown, null)]
        public void Language_IsAnIsoCode(SystemLanguage language, string code)
        {
            Assert.That(LanguageCodes.Of(language), Is.EqualTo(code));
        }
    }
}
