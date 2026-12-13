using System.Collections.Generic;
using LoketNusantara.Core;
using LoketNusantara.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace LoketNusantara.Tests.EditMode
{
    public class ShiftReportPakBalaiTests
    {
        private static readonly string[] ExpectedReportSpriteNames =
        {
            "ReportPanel_Pass", "ReportPanel_Fired",
            "PakBalai_Portrait_Pass", "PakBalai_Portrait_Fired",
            "ReportStamp_Lulus", "ReportStamp_Dipecat",
            "BtnReportPlayHighlight_Normal", "BtnReportPlayHighlight_Hover", "BtnReportPlayHighlight_Pressed",
            "BtnPlayAgain_Normal", "BtnPlayAgain_Hover", "BtnPlayAgain_Pressed",
            "BtnReportHandbook_Normal", "BtnReportHandbook_Hover", "BtnReportHandbook_Pressed",
            "BtnBackMenu_Normal", "BtnBackMenu_Hover", "BtnBackMenu_Pressed"
        };

        [Test]
        public void ShiftReportSprites_AllEighteenLoadAndSwapCleanlyBetweenPassAndFiredWithPakBalaiPortrait()
        {
            foreach (string spriteName in ExpectedReportSpriteNames)
            {
                Sprite s = Resources.Load<Sprite>($"UI/ShiftReport/{spriteName}");
                Assert.IsNotNull(s, $"Expected report sprite at Resources/UI/ShiftReport/{spriteName}");
            }

            var canvasGo = new GameObject("PakBalaiReportCanvas", typeof(Canvas));
            try
            {
                var hud = canvasGo.AddComponent<LoketHudView>();
                hud.BuildRuntimeUi(canvasGo.GetComponent<Canvas>());

                Assert.IsTrue(hud.HasCustomReportSprites);

                Image panelImg = hud.transform.Find("ShiftReportOverlay")?.GetComponent<Image>();
                Image portraitImg = hud.transform.Find("ShiftReportOverlay/PakBalaiPortrait")?.GetComponent<Image>();
                Image stampImg = hud.transform.Find("ShiftReportOverlay/ReportDecisionStamp")?.GetComponent<Image>();
                Assert.IsNotNull(panelImg);
                Assert.IsNotNull(portraitImg);
                Assert.IsNotNull(stampImg);

                // Pass report
                var passCalc = new ShiftScoreCalculator(6);
                for (int i = 0; i < 6; i++)
                {
                    passCalc.RecordAttempt("Bali", "Bali", 90);
                }
                ShiftReport passReport = passCalc.BuildReport();
                hud.ShowShiftReport(passReport, new List<string> { "Bali" });

                Assert.AreEqual("ReportPanel_Pass", panelImg.sprite.name);
                Assert.AreEqual("PakBalai_Portrait_Pass", portraitImg.sprite.name);
                Assert.AreEqual("ReportStamp_Lulus", stampImg.sprite.name);

                // Fired report right after pass must cleanly swap all 3 visuals (no stale pass sprites)
                var firedCalc = new ShiftScoreCalculator(6);
                for (int g = 0; g < 3; g++)
                {
                    for (int a = 0; a < 3; a++)
                    {
                        firedCalc.RecordAttempt("Jawa", "Jawa", 35);
                    }
                }
                ShiftReport firedReport = firedCalc.BuildReport();
                Assert.IsTrue(firedReport.IsFired);
                hud.ShowGameOver(firedReport);

                Assert.AreEqual("ReportPanel_Fired", panelImg.sprite.name);
                Assert.AreEqual("PakBalai_Portrait_Fired", portraitImg.sprite.name);
                Assert.AreEqual("ReportStamp_Dipecat", stampImg.sprite.name);
            }
            finally
            {
                Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void FirstLaunchIntroDecision_PlaysAutomaticallyOnlyOnFirstRunWhenVideoExists()
        {
            Assert.IsTrue(ShiftSessionController.ShouldPlayFirstLaunchIntroOnStart(
                isPlaying: true,
                hasCompletedOnboarding: false,
                introVideoPath: @"D:\LoketNusantara_Unity\Assets\StreamingAssets\Video\LoketIntro.mp4"));

            Assert.IsFalse(ShiftSessionController.ShouldPlayFirstLaunchIntroOnStart(
                isPlaying: true,
                hasCompletedOnboarding: true,
                introVideoPath: @"D:\LoketNusantara_Unity\Assets\StreamingAssets\Video\LoketIntro.mp4"));

            Assert.IsFalse(ShiftSessionController.ShouldPlayFirstLaunchIntroOnStart(
                isPlaying: true,
                hasCompletedOnboarding: false,
                introVideoPath: null));
        }
    }
}
