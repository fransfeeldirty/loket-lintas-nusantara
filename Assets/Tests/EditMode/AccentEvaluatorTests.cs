using System;
using System.Threading.Tasks;
using LoketNusantara.Core;
using LoketNusantara.Voice;
using NUnit.Framework;
using UnityEngine;

namespace LoketNusantara.Tests.EditMode
{
    public class AccentEvaluatorTests
    {
        private sealed class StubTranscriber : ITranscriber
        {
            private readonly Func<float[], string> _handler;
            public bool IsReady => true;

            public StubTranscriber(Func<float[], string> handler)
            {
                _handler = handler;
            }

            public Task<string> TranscribeAsync(float[] pcm16kMono)
            {
                return Task.FromResult(_handler(pcm16kMono));
            }
        }

        [Test]
        public void ComputeBestSimilarity_MatchesPhoneticAliasAtFullCredit()
        {
            float score = TextSimilarityScorer.ComputeBestSimilarity(
                transcript: "Jangan kau lama lama kali di situ ba!",
                targetPhrase: "Jangan kau lama-lama kali di situ, bah!",
                aliases: new[] { "jangan kau lama lama kali di situ ba" });
            Assert.GreaterOrEqual(score, 0.98f);
        }

        [Test]
        public async Task EvaluateAsync_PadsShortTrimmedAudioForTranscriberWithoutDistortingTempo()
        {
            int capturedSttSampleLength = 0;
            var fakeTranscriber = new StubTranscriber(samples =>
            {
                capturedSttSampleLength = samples.Length;
                return "Horas bah";
            });
            float[] refAudio = ProsodyExtractorAndDtwTests.SynthesizePitchGlide(16000, duration: 0.70f, 130f, 200f, 150f);
            var clip = AudioClip.Create("ref_short", refAudio.Length, 1, 16000, false);
            var phrase = new PhraseEntry
            {
                targetPhrase = "Horas bah!",
                referenceVoiceClip = clip,
                bakedProsody = ProsodyExtractor.Extract(refAudio, 16000).Contour
            };

            try
            {
                var evaluator = new AccentEvaluator(fakeTranscriber);
                var result = await evaluator.EvaluateAsync(refAudio, phrase, passThreshold: 65);

                Assert.GreaterOrEqual(capturedSttSampleLength, 20000);
                Assert.IsTrue(result.Passed);
                Assert.GreaterOrEqual(result.FinalScore, 85);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public async Task EvaluateAsync_CapsFinalScoreAtFortyNineWhenTextSimilarityBelowPointFourFive()
        {
            var fakeTranscriber = new StubTranscriber(_ => "kalimat salah total");
            float[] refAudio = ProsodyExtractorAndDtwTests.SynthesizePitchGlide(16000, 1.3f, 120f, 210f, 140f);
            var clip = AudioClip.Create("ref_cap", refAudio.Length, 1, 16000, false);
            var phrase = new PhraseEntry
            {
                targetPhrase = "Jangan kau lama-lama kali di situ, bah!",
                referenceVoiceClip = clip,
                bakedProsody = ProsodyExtractor.Extract(refAudio, 16000).Contour
            };

            try
            {
                var result = await new AccentEvaluator(fakeTranscriber).EvaluateAsync(refAudio, phrase);
                Assert.LessOrEqual(result.FinalScore, 49);
                Assert.IsFalse(result.Passed);
                Assert.AreEqual(AccentDiagnostic.WordsInaccurate, result.Diagnostic);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public async Task EvaluateAsync_PlaceholderAndTooQuietModes_BehaveSafely()
        {
            var fakeTranscriber = new StubTranscriber(_ => "Punten kang mangga atuh");
            var evaluator = new AccentEvaluator(fakeTranscriber);

            var quietRes = await evaluator.EvaluateAsync(new float[16000], new PhraseEntry { targetPhrase = "Punten kang" });
            Assert.AreEqual(EvaluationStatus.TooQuietOrShort, quietRes.Status);
            Assert.AreEqual(AccentDiagnostic.TooQuiet, quietRes.Diagnostic);

            float[] speech = ProsodyExtractorAndDtwTests.SynthesizePitchGlide(16000, 1.1f, 140f, 190f, 150f);
            var placeholderPhrase = new PhraseEntry
            {
                targetPhrase = "Punten kang, mangga atuh!",
                referenceVoiceClip = null
            };
            var phRes = await evaluator.EvaluateAsync(speech, placeholderPhrase);
            Assert.AreEqual(EvaluationStatus.PlaceholderEvaluated, phRes.Status);
            Assert.IsTrue(phRes.Passed);
        }

        [Test]
        public async Task EvaluateAsync_MonotoneVoiceWithExactWords_FailsBelowSixtyFiveWithIntonationTooFlat()
        {
            var fakeTranscriber = new StubTranscriber(_ => "Jangan kau lama-lama kali di situ, bah!");
            float[] expressiveRef = ProsodyExtractorAndDtwTests.SynthesizePitchGlide(16000, 1.4f, 120f, 215f, 135f);
            float[] flatAttempt = ProsodyExtractorAndDtwTests.SynthesizePitchGlide(16000, 1.4f, 150f, 150f, 150f);

            var clip = AudioClip.Create("ref_expressive", expressiveRef.Length, 1, 16000, false);
            clip.SetData(expressiveRef, 0);
            var phrase = new PhraseEntry
            {
                targetPhrase = "Jangan kau lama-lama kali di situ, bah!",
                referenceVoiceClip = clip,
                bakedProsody = ProsodyExtractor.Extract(expressiveRef, 16000).Contour
            };

            try
            {
                var result = await new AccentEvaluator(fakeTranscriber).EvaluateAsync(flatAttempt, phrase, passThreshold: 65);
                Assert.IsFalse(result.Passed, $"Monotone speech should fail but scored {result.FinalScore}");
                Assert.LessOrEqual(result.FinalScore, 54);
                Assert.AreEqual(AccentDiagnostic.IntonationTooFlat, result.Diagnostic);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(clip);
            }
        }
    }
}
