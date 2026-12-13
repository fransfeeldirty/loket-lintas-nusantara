using System.Collections.Generic;
using System.IO;
using LoketNusantara.Core;
using NUnit.Framework;

namespace LoketNusantara.Tests.EditMode
{
    public class LocalProgressAndOnboardingTests
    {
        private string _tempSavePath;

        [SetUp]
        public void SetUp()
        {
            _tempSavePath = Path.Combine(Path.GetTempPath(), $"loket_progress_test_{System.Guid.NewGuid():N}.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(_tempSavePath) && File.Exists(_tempSavePath))
            {
                File.Delete(_tempSavePath);
            }
        }

        [Test]
        public void LocalProgressStore_RoundTripSaveLoadAndHighWaterMarkRecords()
        {
            var calc = new ShiftScoreCalculator(guestsPerShift: 6);
            calc.RecordAttempt("Batak", "Batak", 88);
            calc.RecordAttempt("Jawa", "Jawa", 76);
            calc.RecordAttempt("Sunda", "Sunda", 91);
            calc.RecordAttempt("Minang", "Minang", 82);
            calc.RecordAttempt("Papua", "Papua", 85);
            calc.RecordAttempt("Bali", "Bali", 89);

            ShiftReport report1 = calc.BuildReport();
            Assert.AreEqual(6, report1.GuestEntries.Count);
            Assert.IsTrue(report1.GuestEntries[0].Passed);
            Assert.AreEqual("Batak", report1.GuestEntries[0].TribeId);
            StringAssert.Contains("DUTA LIDAH NUSANTARA", report1.SkHeadline);
            Assert.IsFalse(string.IsNullOrWhiteSpace(report1.EpilogueNarrative));

            var data = LocalProgressStore.Load(_tempSavePath);
            data.hasCompletedOnboarding = true;
            List<string> firstNewRecords = LocalProgressStore.RecordShiftReport(data, report1);
            Assert.AreEqual(6, firstNewRecords.Count);
            LocalProgressStore.Save(_tempSavePath, data);

            PlayerProgressData reloaded = LocalProgressStore.Load(_tempSavePath);
            Assert.IsTrue(reloaded.hasCompletedOnboarding);
            Assert.AreEqual(1, reloaded.totalShiftsCompleted);
            Assert.AreEqual(88, LocalProgressStore.GetBestScore(reloaded, "Batak"));
            Assert.AreEqual(1, LocalProgressStore.GetPassCount(reloaded, "Batak"));

            var calc2 = new ShiftScoreCalculator(guestsPerShift: 6);
            calc2.RecordAttempt("Batak", "Batak", 72);
            calc2.RecordAttempt("Jawa", "Jawa", 94);
            calc2.RecordAttempt("Sunda", "Sunda", 70);
            calc2.RecordAttempt("Minang", "Minang", 70);
            calc2.RecordAttempt("Papua", "Papua", 70);
            calc2.RecordAttempt("Bali", "Bali", 70);

            List<string> secondNewRecords = LocalProgressStore.RecordShiftReport(reloaded, calc2.BuildReport());
            Assert.AreEqual(1, secondNewRecords.Count);
            Assert.AreEqual("Jawa", secondNewRecords[0]);
            Assert.AreEqual(88, LocalProgressStore.GetBestScore(reloaded, "Batak"));
            Assert.AreEqual(94, LocalProgressStore.GetBestScore(reloaded, "Jawa"));
            Assert.AreEqual(2, LocalProgressStore.GetPassCount(reloaded, "Batak"));
        }

        [Test]
        public void LocalProgressStore_LoadCorruptedOrMissingFile_ReturnsCleanDefaultWithoutThrowing()
        {
            PlayerProgressData missing = LocalProgressStore.Load(_tempSavePath);
            Assert.IsNotNull(missing);
            Assert.IsFalse(missing.hasCompletedOnboarding);
            Assert.AreEqual(0, missing.totalShiftsCompleted);

            File.WriteAllText(_tempSavePath, "{corrupted json !!! not valid");
            PlayerProgressData corrupted = LocalProgressStore.Load(_tempSavePath);
            Assert.IsNotNull(corrupted);
            Assert.IsFalse(corrupted.hasCompletedOnboarding);
            Assert.AreEqual(0, corrupted.tribeRecords.Count);
        }
    }
}
