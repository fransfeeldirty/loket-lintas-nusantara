using LoketNusantara.Gameplay;
using LoketNusantara.Voice;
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

        [Test]
        public void PlayerVoiceReplayBuffer_StoresTrimmedClipTracksFunniestAndBestHighlightsAndDisposesCleanly()
        {
            using (var buffer = new PlayerVoiceReplayBuffer())
            {
                // Silence or null never sets HasCurrentGuestClip and never throws
                buffer.RecordAttempt(null, "Bali", 20, passed: false);
                buffer.RecordAttempt(new float[16000], "Bali", 20, passed: false);
                Assert.IsFalse(buffer.HasCurrentGuestClip);
                Assert.IsNull(buffer.GetOrCreateCurrentGuestClip());

                // Valid voice recording creates 16 kHz mono AudioClip
                float[] failPcm = ProsodyExtractorAndDtwTests.SynthesizePitchGlide(16000, 0.70f, 150f, 175f, 160f, amplitude: 0.25f);
                buffer.RecordAttempt(failPcm, "Minang", 38, passed: false);
                Assert.IsTrue(buffer.HasCurrentGuestClip);
                Assert.IsTrue(buffer.HasHighlightClip);
                StringAssert.Contains("Terkocak", buffer.HighlightCaption);
                StringAssert.Contains("Minang", buffer.HighlightCaption);

                AudioClip clip1 = buffer.GetOrCreateCurrentGuestClip();
                Assert.IsNotNull(clip1);
                Assert.AreEqual(16000, clip1.frequency);
                Assert.AreEqual(1, clip1.channels);
                Assert.Greater(clip1.length, 0.2f);

                // Higher passing attempt updates current guest clip while preserving funnier (< 70%) shift highlight
                float[] passPcm = ProsodyExtractorAndDtwTests.SynthesizePitchGlide(16000, 0.65f, 140f, 200f, 160f, amplitude: 0.25f);
                buffer.RecordAttempt(passPcm, "Bali", 91, passed: true);
                StringAssert.Contains("Minang", buffer.HighlightCaption);

                AudioClip highlightClip = buffer.GetOrCreateHighlightClip();
                Assert.IsNotNull(highlightClip);
                Assert.AreEqual(16000, highlightClip.frequency);

                buffer.ClearCurrentGuest();
                Assert.IsFalse(buffer.HasCurrentGuestClip);
                Assert.IsTrue(buffer.HasHighlightClip);

                buffer.ResetShift();
                Assert.IsFalse(buffer.HasHighlightClip);
                Assert.IsNull(buffer.GetOrCreateHighlightClip());
            }
        }

        [Test]
        public void PlayerVoiceReplayBuffer_BuildRoastComment_CoversScoreAndKataVsCengkokGapsWithoutEmDashes()
        {
            string highPass = PlayerVoiceReplayBuffer.BuildRoastComment(92, 0.94f, 0.89f, "Bali", passed: true);
            string tightPass = PlayerVoiceReplayBuffer.BuildRoastComment(72, 0.74f, 0.69f, "Jawa", passed: true);
            string stiffAccent = PlayerVoiceReplayBuffer.BuildRoastComment(62, 0.85f, 0.35f, "Sunda", passed: false);
            string wrongWords = PlayerVoiceReplayBuffer.BuildRoastComment(58, 0.35f, 0.82f, "Papua", passed: false);
            string lowFail = PlayerVoiceReplayBuffer.BuildRoastComment(35, 0.30f, 0.32f, "Minang", passed: false);

            string[] all = { highPass, tightPass, stiffAccent, wrongWords, lowFail };
            foreach (string c in all)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(c));
                Assert.IsFalse(c.Contains("\u2014"), $"Em dash found in roast: {c}");
                Assert.IsFalse(c.Contains("\u2013"), $"En dash found in roast: {c}");
            }

            Assert.AreNotEqual(highPass, tightPass);
            Assert.AreNotEqual(stiffAccent, wrongWords);
            Assert.AreNotEqual(stiffAccent, lowFail);
        }
    }
}
