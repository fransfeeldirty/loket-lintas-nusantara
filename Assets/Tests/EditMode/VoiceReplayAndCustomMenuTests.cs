using LoketNusantara.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace LoketNusantara.Tests.EditMode
{
    public class VoiceReplayAndCustomMenuTests
    {
        private static readonly string[] ExpectedMenuSpriteNames =
        {
            "Panel_LoketCenter_2x",
            "Logo_LoketLintasNusantara",
            "BtnStartShift_Normal", "BtnStartShift_Hover", "BtnStartShift_Pressed",
            "BtnMainMenuHandbook_Normal", "BtnMainMenuHandbook_Hover", "BtnMainMenuHandbook_Pressed",
            "BtnReplayStory_Normal", "BtnReplayStory_Hover", "BtnReplayStory_Pressed",
            "BtnMenuSettings_Normal", "BtnMenuSettings_Hover", "BtnMenuSettings_Pressed",
            "BtnQuit_Normal", "BtnQuit_Hover", "BtnQuit_Pressed",
            "BtnMainMenuRecheckMic_Normal", "BtnMainMenuRecheckMic_Hover", "BtnMainMenuRecheckMic_Pressed"
        };

        [Test]
        public void MenuSpriteImporter_ImportsTwentyCrispSprites_AndLoketHudViewAppliesSpriteSwapWithAccessibleContrast()
        {
            foreach (string spriteName in ExpectedMenuSpriteNames)
            {
                Sprite s = Resources.Load<Sprite>($"UI/MainMenu/{spriteName}");
                Assert.IsNotNull(s, $"Expected custom menu sprite at Resources/UI/MainMenu/{spriteName}");
            }

            var canvasGo = new GameObject("CustomMenuCanvas", typeof(Canvas));
            try
            {
                var hud = canvasGo.AddComponent<LoketHudView>();
                hud.BuildRuntimeUi(canvasGo.GetComponent<Canvas>());

                Assert.IsTrue(hud.HasCustomMainMenuSprites);

                Button startBtn = hud.transform.Find("MainMenuOverlay/BtnStartShift")?.GetComponent<Button>();
                Assert.IsNotNull(startBtn);
                Assert.AreEqual(Selectable.Transition.SpriteSwap, startBtn.transition);
                Assert.IsNotNull(startBtn.spriteState.highlightedSprite);
                Assert.IsNotNull(startBtn.spriteState.pressedSprite);

                Color startLabel = hud.GetMainMenuButtonLabelColor("BtnStartShift");
                Color handbookLabel = hud.GetMainMenuButtonLabelColor("BtnMainMenuHandbook");
                Color replayLabel = hud.GetMainMenuButtonLabelColor("BtnReplayStory");
                Color recheckLabel = hud.GetMainMenuButtonLabelColor("BtnMainMenuRecheckMic");
                Color settingsLabel = hud.GetMainMenuButtonLabelColor("BtnMenuSettings");
                Color quitLabel = hud.GetMainMenuButtonLabelColor("BtnQuit");

                Assert.LessOrEqual(startLabel.grayscale, 0.2f, "Brass gold button must use dark ink text");
                Assert.LessOrEqual(handbookLabel.grayscale, 0.2f, "Cream folder button must use dark ink text");
                Assert.LessOrEqual(replayLabel.grayscale, 0.2f, "Warm parchment button must use dark ink text");
                Assert.Greater(recheckLabel.r, 0.4f, "Recheck alert button must use deep crimson text");
                Assert.Less(recheckLabel.g, 0.2f, "Recheck alert button must use deep crimson text");
                Assert.GreaterOrEqual(settingsLabel.grayscale, 0.85f, "Deep forest green button must use warm ivory text");
                Assert.GreaterOrEqual(quitLabel.grayscale, 0.85f, "Dark espresso wood button must use warm ivory text");
            }
            finally
            {
                Object.DestroyImmediate(canvasGo);
            }
        }
    }
}
