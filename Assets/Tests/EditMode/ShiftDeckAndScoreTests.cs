using System.Collections.Generic;
using System.Linq;
using LoketNusantara.Core;
using NUnit.Framework;
using UnityEngine;

namespace LoketNusantara.Tests.EditMode
{
    public class ShiftDeckAndScoreTests
    {
        private readonly List<TribeProfile> _spawnedProfiles = new List<TribeProfile>();

        [TearDown]
        public void TearDown()
        {
            foreach (var profile in _spawnedProfiles)
            {
                if (profile != null)
                {
                    Object.DestroyImmediate(profile);
                }
            }
            _spawnedProfiles.Clear();
        }

        private List<TribeProfile> CreateMockTribePool(int count, int phrasesPerTribe)
        {
            var list = new List<TribeProfile>(count);
            for (int i = 0; i < count; i++)
            {
                var profile = ScriptableObject.CreateInstance<TribeProfile>();
                profile.tribeId = $"tribe_{i}";
                profile.tribeDisplayName = $"Suku {i}";
                profile.regionName = $"Daerah {i}";
                profile.npcDisplayName = $"Warga {i}";
                profile.challengePhrases = new List<PhraseEntry>(phrasesPerTribe);
                for (int p = 0; p < phrasesPerTribe; p++)
                {
                    profile.challengePhrases.Add(new PhraseEntry
                    {
                        phraseId = $"tribe_{i}_p_{p}",
                        targetPhrase = $"Kalimat tantangan {p} dari suku {i}"
                    });
                }
                _spawnedProfiles.Add(profile);
                list.Add(profile);
            }
            return list;
        }

        [Test]
        public void BuildShiftQueue_DrawsSixUniqueShuffledTribesAndAvoidsImmediatePhraseRepeat()
        {
            var pool = CreateMockTribePool(count: 8, phrasesPerTribe: 2);
            var deck = new ShiftDeckManager();

            var q1 = deck.BuildShiftQueue(pool, guestsPerShift: 6, seed: 42);
            Assert.AreEqual(6, q1.Count);
            Assert.AreEqual(6, q1.Select(x => x.Tribe.tribeId).Distinct().Count());

            var singleTribePool = pool.Take(1).ToList();
            var firstDraw = deck.BuildShiftQueue(singleTribePool, guestsPerShift: 1, seed: 10)[0];
            var secondDraw = deck.BuildShiftQueue(singleTribePool, guestsPerShift: 1, seed: 10)[0];
            Assert.AreNotEqual(firstDraw.Phrase.phraseId, secondDraw.Phrase.phraseId);
        }

        [Test]
        public void ShiftScoreCalculator_ThreeFailsIssuesOneSpRecordsZeroAndThreeSpFiresPlayer()
        {
            var calc = new ShiftScoreCalculator(guestsPerShift: 6);
            Assert.AreEqual(AttemptOutcome.RetryAllowed, calc.RecordAttempt("Batak", 50));
            Assert.AreEqual(2, calc.CurrentGuestPatience);
            Assert.AreEqual(AttemptOutcome.RetryAllowed, calc.RecordAttempt("Batak", 60));
            Assert.AreEqual(1, calc.CurrentGuestPatience);

            var third = calc.RecordAttempt("Batak", 64);
            Assert.AreEqual(AttemptOutcome.GuestWalkedOutSpIssued, third);
            Assert.AreEqual(1, calc.SpCount);
            Assert.AreEqual(3, calc.CurrentGuestPatience);

            for (int g = 0; g < 2; g++)
            {
                calc.RecordAttempt("Jawa", 40);
                calc.RecordAttempt("Jawa", 40);
                calc.RecordAttempt("Jawa", 40);
            }
            Assert.IsTrue(calc.IsFired);
            Assert.IsTrue(calc.IsShiftOver);
        }

        [Test]
        public void BuildReport_UsesPassingAttemptScoreAndEnforcesRankThresholds()
        {
            var calc = new ShiftScoreCalculator(guestsPerShift: 6);
            calc.RecordAttempt("Batak", 52);
            Assert.AreEqual(AttemptOutcome.GuestPassed, calc.RecordAttempt("Batak", 90));
            calc.RecordAttempt("Jawa", 88);
            calc.RecordAttempt("Sunda", 86);
            calc.RecordAttempt("Minang", 84);
            calc.RecordAttempt("Papua", 82);
            calc.RecordAttempt("Bali", 86);

            Assert.IsTrue(calc.IsShiftOver);
            Assert.IsFalse(calc.IsFired);

            ShiftReport report = calc.BuildReport();
            Assert.AreEqual(86f, report.AverageScore, 0.01f);
            Assert.AreEqual(0, report.SpCount);
            Assert.AreEqual(ShiftRank.S, report.Rank);
            Assert.AreEqual("Batak", report.BestTribeName);
            Assert.AreEqual("Papua", report.StiffestTribeName);
        }
    }
}
