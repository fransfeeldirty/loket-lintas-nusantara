using System;
using System.Threading.Tasks;
using LoketNusantara.Core;
using UnityEngine;

namespace LoketNusantara.Voice
{
    public enum EvaluationStatus
    {
        TooQuietOrShort,
        Evaluated,
        PlaceholderEvaluated
    }

    public enum AccentDiagnostic
    {
        None,
        TooQuiet,
        WordsInaccurate,
        IntonationTooFlat,
        TempoMismatch
    }

    public readonly struct AccentEvaluationResult
    {
        public EvaluationStatus Status { get; }
        public int FinalScore { get; }
        public bool Passed { get; }
        public float TextSimilarity { get; }
        public float ProsodySimilarity { get; }
        public string RecognizedText { get; }
        public AccentDiagnostic Diagnostic { get; }
        public string FeedbackMessageId { get; }

        public AccentEvaluationResult(
            EvaluationStatus status,
            int finalScore,
            bool passed,
            float textSimilarity,
            float prosodySimilarity,
            string recognizedText,
            AccentDiagnostic diagnostic,
            string feedbackMessageId)
        {
            Status = status;
            FinalScore = finalScore;
            Passed = passed;
            TextSimilarity = textSimilarity;
            ProsodySimilarity = prosodySimilarity;
            RecognizedText = recognizedText ?? string.Empty;
            Diagnostic = diagnostic;
            FeedbackMessageId = feedbackMessageId ?? string.Empty;
        }
    }

    public sealed class AccentEvaluator
    {
        public const int SampleRate = 16000;
        public const float TextMumbleFloor = 0.45f;
        public const int MumbleScoreCap = 49;
        public const int MonotoneScoreCap = 54;
        public const float PlaceholderTextPassFloor = 0.70f;

        private readonly ITranscriber _transcriber;

        public AccentEvaluator(ITranscriber transcriber)
        {
            _transcriber = transcriber ?? throw new ArgumentNullException(nameof(transcriber));
        }

        public async Task<AccentEvaluationResult> EvaluateAsync(
            float[] rawPcm16kMono,
            PhraseEntry phrase,
            int passThreshold = 65)
        {
            if (phrase == null)
            {
                throw new ArgumentNullException(nameof(phrase));
            }

            TrimResult trim = VoiceActivityTrimmer.TrimAndPad(rawPcm16kMono, SampleRate);
            if (!trim.IsValidSpeech)
            {
                return new AccentEvaluationResult(
                    EvaluationStatus.TooQuietOrShort,
                    finalScore: 0,
                    passed: false,
                    textSimilarity: 0f,
                    prosodySimilarity: 0f,
                    recognizedText: string.Empty,
                    diagnostic: AccentDiagnostic.TooQuiet,
                    feedbackMessageId: "Suara tidak terdengar, coba bicara lebih dekat ke mikrofon");
            }

            string transcript = await _transcriber.TranscribeAsync(trim.SttPaddedSamples);
            float textSim = TextSimilarityScorer.ComputeBestSimilarity(
                transcript,
                phrase.targetPhrase,
                phrase.acceptedTranscriptAliases);

            if (phrase.referenceVoiceClip == null && !phrase.bakedProsody.IsValid)
            {
                int phScore = Mathf.RoundToInt(textSim * 100f);
                bool phPassed = textSim >= PlaceholderTextPassFloor && phScore >= passThreshold;
                AccentDiagnostic phDiag = phPassed ? AccentDiagnostic.None : AccentDiagnostic.WordsInaccurate;
                string phMsg = phPassed ? "Lulus mode contoh teks" : "Kata belum tepat";

                return new AccentEvaluationResult(
                    EvaluationStatus.PlaceholderEvaluated,
                    phScore,
                    phPassed,
                    textSim,
                    prosodySimilarity: textSim,
                    transcript,
                    phDiag,
                    phMsg);
            }

            ProsodyContour referenceContour = EnsureReferenceContour(phrase);
            ProsodyExtractionResult attemptProsody = ProsodyExtractor.Extract(trim.TrimmedSamples, SampleRate);
            ProsodyComparisonResult prosodyCmp = ProsodyDtwScorer.Compare(attemptProsody, referenceContour);

            int rawScore = Mathf.RoundToInt(0.40f * textSim * 100f + 0.60f * prosodyCmp.CompositeScore * 100f);
            int finalScore = Mathf.Clamp(rawScore, 0, 100);

            if (textSim < TextMumbleFloor)
            {
                finalScore = Mathf.Min(finalScore, MumbleScoreCap);
            }
            if (prosodyCmp.FailedByMonotone)
            {
                finalScore = Mathf.Min(finalScore, MonotoneScoreCap);
            }

            bool passed = finalScore >= passThreshold;
            AccentDiagnostic diag = ClassifyDiagnostic(passed, textSim, prosodyCmp);
            string feedback = FormatFeedbackMessage(diag);

            return new AccentEvaluationResult(
                EvaluationStatus.Evaluated,
                finalScore,
                passed,
                textSim,
                prosodyCmp.CompositeScore,
                transcript,
                diag,
                feedback);
        }

        private static ProsodyContour EnsureReferenceContour(PhraseEntry phrase)
        {
            if (phrase.bakedProsody.IsValid)
            {
                return phrase.bakedProsody;
            }

            AudioClip clip = phrase.referenceVoiceClip;
            if (clip == null)
            {
                return default;
            }

            float[] raw = new float[clip.samples * clip.channels];
            clip.GetData(raw, 0);
            float[] mono = clip.channels == 1 ? raw : DownmixToMono(raw, clip.channels);
            TrimResult trimmed = VoiceActivityTrimmer.TrimAndPad(mono, clip.frequency);
            float[] target = trimmed.IsValidSpeech ? trimmed.TrimmedSamples : mono;
            phrase.bakedProsody = ProsodyExtractor.Extract(target, clip.frequency).Contour;
            return phrase.bakedProsody;
        }

        private static float[] DownmixToMono(float[] interleaved, int channels)
        {
            int frames = interleaved.Length / channels;
            float[] mono = new float[frames];
            for (int i = 0; i < frames; i++)
            {
                float sum = 0f;
                int baseIdx = i * channels;
                for (int c = 0; c < channels; c++)
                {
                    sum += interleaved[baseIdx + c];
                }
                mono[i] = sum / channels;
            }
            return mono;
        }

        private static AccentDiagnostic ClassifyDiagnostic(
            bool passed,
            float textSim,
            ProsodyComparisonResult prosodyCmp)
        {
            if (passed)
            {
                return AccentDiagnostic.None;
            }
            if (textSim < 0.60f)
            {
                return AccentDiagnostic.WordsInaccurate;
            }
            if (prosodyCmp.FailedByMonotone || prosodyCmp.PitchContourScore <= prosodyCmp.TempoScore)
            {
                return AccentDiagnostic.IntonationTooFlat;
            }
            return AccentDiagnostic.TempoMismatch;
        }

        private static string FormatFeedbackMessage(AccentDiagnostic diagnostic)
        {
            switch (diagnostic)
            {
                case AccentDiagnostic.TooQuiet:
                    return "Suara tidak terdengar, coba bicara lebih dekat ke mikrofon";
                case AccentDiagnostic.WordsInaccurate:
                    return "Kata belum tepat";
                case AccentDiagnostic.IntonationTooFlat:
                    return "Logat masih terlalu datar";
                case AccentDiagnostic.TempoMismatch:
                    return "Tempo kurang pas";
                default:
                    return "Logat terdengar pas";
            }
        }
    }
}
