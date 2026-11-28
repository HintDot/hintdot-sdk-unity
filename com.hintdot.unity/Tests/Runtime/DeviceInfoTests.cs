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

            Assert.That(props["os_version"], Is.EqualTo(SystemInfo.operatingSystem));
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
        public void Platform_IsTheServersTag(RuntimePlatform platform, string tag)
        {
            Assert.That(DeviceInfo.Platform(platform), Is.EqualTo(tag));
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
