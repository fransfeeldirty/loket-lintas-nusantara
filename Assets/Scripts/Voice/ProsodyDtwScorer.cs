using System;
using LoketNusantara.Core;
using UnityEngine;

namespace LoketNusantara.Voice
{
    public readonly struct ProsodyComparisonResult
    {
        public float PitchContourScore { get; }
        public float EnergyContourScore { get; }
        public float TempoScore { get; }
        public float CompositeScore { get; }
        public bool FailedByMonotone { get; }

        public ProsodyComparisonResult(
            float pitchContourScore,
            float energyContourScore,
            float tempoScore,
            float compositeScore,
            bool failedByMonotone)
        {
            PitchContourScore = pitchContourScore;
            EnergyContourScore = energyContourScore;
            TempoScore = tempoScore;
            CompositeScore = compositeScore;
            FailedByMonotone = failedByMonotone;
        }
    }

    public static class ProsodyDtwScorer
    {
        public static ProsodyComparisonResult Compare(ProsodyExtractionResult attempt, ProsodyContour reference)
        {
            if (!attempt.Contour.IsValid || !reference.IsValid)
            {
                return new ProsodyComparisonResult(0f, 0f, 0f, 0f, attempt.IsMonotone);
            }

            float pitchDist = ComputeBandedDtwMeanAbsDistance(
                attempt.Contour.normalizedPitch,
                reference.normalizedPitch);
            float pitchScore = Mathf.Clamp01(Mathf.Exp(-0.85f * pitchDist));

            bool refIsExpressive = HasExpressiveVariance(reference.normalizedPitch);
            bool failedByMonotone = attempt.IsMonotone && refIsExpressive;
            if (failedByMonotone)
            {
                pitchScore = Mathf.Min(pitchScore, 0.22f);
            }

            float energyDist = ComputeBandedDtwMeanAbsDistance(
                attempt.Contour.energyEnvelope,
                reference.energyEnvelope);
            float energyScore = Mathf.Clamp01(Mathf.Exp(-1.6f * energyDist));

            float refDur = Mathf.Max(0.1f, reference.activeDurationSeconds);
            float attDur = Mathf.Max(0.1f, attempt.Contour.activeDurationSeconds);
            float logRatio = Mathf.Abs(Mathf.Log(attDur / refDur, 2f));
            float tempoScore = Mathf.Clamp01(1f - logRatio * 0.85f);

            float composite = Mathf.Clamp01(
                0.50f * pitchScore +
                0.30f * energyScore +
                0.20f * tempoScore);

            return new ProsodyComparisonResult(pitchScore, energyScore, tempoScore, composite, failedByMonotone);
        }

        private static bool HasExpressiveVariance(float[] pitch)
        {
            for (int i = 0; i < pitch.Length; i++)
            {
                if (Mathf.Abs(pitch[i]) > 0.35f)
                {
                    return true;
                }
            }
            return false;
        }

        public static float ComputeBandedDtwMeanAbsDistance(float[] seqA, float[] seqB)
        {
            int n = seqA.Length;
            int m = seqB.Length;
            if (n == 0 || m == 0)
            {
                return 10f;
            }

            int band = Mathf.Max(10, Mathf.Max(n, m) / 3 + Mathf.Abs(n - m));
            float[,] cost = new float[n + 1, m + 1];
            const float inf = 1e9f;

            for (int i = 0; i <= n; i++)
            {
                for (int j = 0; j <= m; j++)
                {
                    cost[i, j] = inf;
                }
            }
            cost[0, 0] = 0f;

            for (int i = 1; i <= n; i++)
            {
                int centerJ = Mathf.RoundToInt(i * (m / (float)n));
                int jStart = Mathf.Max(1, centerJ - band);
                int jEnd = Mathf.Min(m, centerJ + band);
                float ai = seqA[i - 1];

                for (int j = jStart; j <= jEnd; j++)
                {
                    float d = Mathf.Abs(ai - seqB[j - 1]);
                    float prev = Mathf.Min(cost[i - 1, j], Mathf.Min(cost[i, j - 1], cost[i - 1, j - 1]));
                    cost[i, j] = d + prev;
                }
            }

            float finalCost = cost[n, m];
            if (finalCost >= inf * 0.5f)
            {
                return 10f;
            }
            return finalCost / Mathf.Max(1, (n + m) / 2);
        }
    }
}
