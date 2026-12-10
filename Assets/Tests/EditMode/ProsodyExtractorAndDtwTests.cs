using System.Linq;
using LoketNusantara.Voice;
using NUnit.Framework;
using UnityEngine;

namespace LoketNusantara.Tests.EditMode
{
    public class ProsodyExtractorAndDtwTests
    {
        public static float[] SynthesizePitchGlide(
            int sampleRate,
            float duration,
            float startHz,
            float peakHz,
            float endHz,
            float amplitude = 0.35f)
        {
            int count = Mathf.RoundToInt(sampleRate * duration);
            float[] buffer = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Mathf.Max(1, count - 1);
                float hz = t < 0.5f
                    ? Mathf.Lerp(startHz, peakHz, t * 2f)
                    : Mathf.Lerp(peakHz, endHz, (t - 0.5f) * 2f);
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)) * 0.65f + 0.35f;
                phase += 2f * Mathf.PI * hz / sampleRate;
                buffer[i] = Mathf.Sin(phase) * amplitude * env;
            }
            return buffer;
        }

        private static float[] SynthesizePitchGlideWithUnvoicedStop(
            int sampleRate,
            float duration,
            float gapStartSec,
            float gapDurationSec)
        {
            float[] samples = SynthesizePitchGlide(sampleRate, duration, 125f, 195f, 140f);
            int start = Mathf.Clamp(Mathf.RoundToInt(gapStartSec * sampleRate), 0, samples.Length);
            int end = Mathf.Clamp(Mathf.RoundToInt((gapStartSec + gapDurationSec) * sampleRate), start, samples.Length);
            for (int i = start; i < end; i++)
            {
                samples[i] = 0f;
            }
            return samples;
        }

        [Test]
        public void TrimAndPad_RemovesSilenceRejectsShortNoiseAndPadsSttBufferToOnePointTwoFiveSeconds()
        {
            float[] speech = SynthesizePitchGlide(16000, 0.65f, 130f, 180f, 140f);
            float[] paddedInput = new float[16000 * 2];
            System.Array.Copy(speech, 0, paddedInput, 4800, speech.Length);

            TrimResult res = VoiceActivityTrimmer.TrimAndPad(paddedInput, 16000);
            Assert.IsTrue(res.IsValidSpeech);
            Assert.That(res.ActiveDurationSeconds, Is.InRange(0.55f, 0.75f));
            Assert.GreaterOrEqual(res.SttPaddedSamples.Length, 20000);

            float[] tooShort = new float[16000];
            Assert.IsFalse(VoiceActivityTrimmer.TrimAndPad(tooShort, 16000).IsValidSpeech);
        }

        [Test]
        public void Compare_OctaveShiftedIdenticalIntonationCurve_ScoresAbovePointEightFive()
        {
            float[] maleCurve = SynthesizePitchGlide(sampleRate: 16000, duration: 1.4f, startHz: 120f, peakHz: 185f, endHz: 135f);
            float[] femaleCurve = SynthesizePitchGlide(sampleRate: 16000, duration: 1.45f, startHz: 240f, peakHz: 370f, endHz: 270f);

            var reference = ProsodyExtractor.Extract(maleCurve, 16000).Contour;
            var attempt = ProsodyExtractor.Extract(femaleCurve, 16000);
            var cmp = ProsodyDtwScorer.Compare(attempt, reference);

            Assert.GreaterOrEqual(cmp.PitchContourScore, 0.85f);
            Assert.GreaterOrEqual(cmp.CompositeScore, 0.85f);
        }

        [Test]
        public void Extract_MonotoneSignal_ProducesFiniteZeroContourAndFailsExpressiveReference()
        {
            float[] expressive = SynthesizePitchGlide(16000, 1.4f, 115f, 210f, 130f);
            float[] flat = SynthesizePitchGlide(16000, 1.4f, 150f, 150f, 150f);

            var reference = ProsodyExtractor.Extract(expressive, 16000).Contour;
            var attempt = ProsodyExtractor.Extract(flat, 16000);
            Assert.IsTrue(attempt.IsMonotone);
            Assert.IsTrue(attempt.Contour.normalizedPitch.All(x => !float.IsNaN(x) && !float.IsInfinity(x)));

            var cmp = ProsodyDtwScorer.Compare(attempt, reference);
            Assert.Less(cmp.PitchContourScore, 0.35f);
            Assert.IsTrue(cmp.FailedByMonotone);
        }

        [Test]
        public void Extract_SignalWithUnvoicedGaps_InterpolatesWithoutOutlierSpikes()
        {
            float[] gapped = SynthesizePitchGlideWithUnvoicedStop(16000, 1.4f, gapStartSec: 0.55f, gapDurationSec: 0.12f);
            var res = ProsodyExtractor.Extract(gapped, 16000);
            Assert.IsTrue(res.Contour.normalizedPitch.All(v => Mathf.Abs(v) < 4.0f));
        }
    }
}
