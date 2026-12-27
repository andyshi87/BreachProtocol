using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace BreachProtocol.Tests.EditMode
{
    public sealed class ResolutionSettingsEditModeTests
    {
        [Test]
        public void 分辨率设置会校正非法值并生成有序可用选项()
        {
            GameSettings settings = new GameSettings
            {
                ResolutionWidth = 1,
                ResolutionHeight = 1
            };
            settings.Sanitize();
            Assert.That(settings.ResolutionWidth, Is.EqualTo(1920));
            Assert.That(settings.ResolutionHeight, Is.EqualTo(1080));

            settings.ResolutionWidth = 99999;
            settings.ResolutionHeight = 99999;
            settings.Sanitize();
            Assert.That(settings.ResolutionWidth, Is.EqualTo(7680));
            Assert.That(settings.ResolutionHeight, Is.EqualTo(4320));

            List<Vector2Int> options = GameSettings.GetResolutionOptions();
            Assert.That(options, Is.Not.Empty);
            int displayWidth = Mathf.Max(Screen.currentResolution.width, Display.main.systemWidth);
            int displayHeight = Mathf.Max(Screen.currentResolution.height, Display.main.systemHeight);
            if (displayWidth <= 0)
                displayWidth = 1920;
            if (displayHeight <= 0)
                displayHeight = 1080;
            for (int i = 0; i < options.Count; i++)
            {
                Assert.That(options[i].x, Is.GreaterThanOrEqualTo(640));
                Assert.That(options[i].y, Is.GreaterThanOrEqualTo(360));
                Assert.That(options[i].x, Is.LessThanOrEqualTo(displayWidth));
                Assert.That(options[i].y, Is.LessThanOrEqualTo(displayHeight));
                if (i > 0)
                    Assert.That(options[i].x, Is.GreaterThanOrEqualTo(options[i - 1].x));
            }
        }
    }
}
