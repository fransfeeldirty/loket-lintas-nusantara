using System;
using LoketNusantara.Core;
using UnityEngine;

namespace LoketNusantara.Voice
{
    public readonly struct ProsodyExtractionResult
    {
        public ProsodyContour Contour { get; }
        public float PitchStdDevSemitones { get; }
        public bool IsMonotone { get; }

        public ProsodyExtractionResult(ProsodyContour contour, float pitchStdDevSemitones, bool isMonotone)
        {
            Contour = contour;
            PitchStdDevSemitones = pitchStdDevSemitones;
            IsMonotone = isMonotone;
        }
    }

    public static class ProsodyExtractor
    {
        public const float MinPitchHz = 75f;
        public const float MaxPitchHz = 450f;
        public const float MonotoneStdDevThresholdSemitones = 0.15f;
        private const float YinThreshold = 0.15f;
        private const float VoicedRmsFloor = 0.008f;

        public static ProsodyExtractionResult Extract(float[] trimmedSamples, int sampleRate = 16000)
        {
            if (trimmedSamples == null || trimmedSamples.Length == 0 || sampleRate <= 0)
            {
                var empty = new ProsodyContour
                {
                    normalizedPitch = Array.Empty<float>(),
                    energyEnvelope = Array.Empty<float>(),
                    activeDurationSeconds = 0f
                };
                return new ProsodyExtractionResult(empty, 0f, true);
            }

            int windowSamples = Mathf.Max(128, Mathf.RoundToInt(sampleRate * 0.025f)); // 25 ms
            int hopSamples = Mathf.Max(64, Mathf.RoundToInt(sampleRate * 0.010f));    // 10 ms
            int tauMin = Mathf.Max(2, Mathf.FloorToInt(sampleRate / MaxPitchHz));
            int tauMax = Mathf.Max(tauMin + 2, Mathf.CeilToInt(sampleRate / MinPitchHz));
            int requiredSpan = windowSamples + tauMax;

            int numFrames = trimmedSamples.Length <= requiredSpan
                ? 1
                : 1 + (trimmedSamples.Length - requiredSpan) / hopSamples;

            float[] rawRms = new float[numFrames];
            float[] semitones = new float[numFrames];
            bool[] voiced = new bool[numFrames];
            float maxRms = 0f;

            float[] diff = new float[tauMax + 1];
            float[] cmnd = new float[tauMax + 1];

            for (int f = 0; f < numFrames; f++)
            {
                int start = f * hopSamples;
                int rmsLen = Mathf.Min(windowSamples, trimmedSamples.Length - start);
                double sumSq = 0.0;
                for (int i = 0; i < rmsLen; i++)
                {
                    float s = trimmedSamples[start + i];
                    sumSq += s * s;
                }
                float rms = rmsLen > 0 ? (float)Math.Sqrt(sumSq / rmsLen) : 0f;
                rawRms[f] = rms;
                if (rms > maxRms)
                {
                    maxRms = rms;
                }

                if (rms < VoicedRmsFloor || start + tauMax + 32 >= trimmedSamples.Length)
                {
                    continue;
                }

                int integrationLen = Mathf.Min(windowSamples, trimmedSamples.Length - start - tauMax - 1);
                float f0 = EstimateYinPitch(trimmedSamples, start, integrationLen, tauMin, tauMax, sampleRate, diff, cmnd);
                if (f0 >= MinPitchHz && f0 <= MaxPitchHz)
                {
                    voiced[f] = true;
                    semitones[f] = 12f * Mathf.Log(f0 / 100f, 2f);
                }
            }

            int voicedCount = 0;
            double sumSemi = 0.0;
            for (int i = 0; i < numFrames; i++)
            {
                if (voiced[i])
                {
                    sumSemi += semitones[i];
                    voicedCount++;
                }
            }

            float[] normPitch = new float[numFrames];
            float stdDev = 0f;
            bool isMonotone = true;

            if (voicedCount >= 3)
            {
                float mean = (float)(sumSemi / voicedCount);
                double varSum = 0.0;
                for (int i = 0; i < numFrames; i++)
                {
                    if (voiced[i])
                    {
                        double d = semitones[i] - mean;
                        varSum += d * d;
                    }
                }
                stdDev = (float)Math.Sqrt(varSum / voicedCount);

                InterpolateUnvoicedGaps(semitones, voiced);

                if (stdDev >= MonotoneStdDevThresholdSemitones)
                {
                    isMonotone = false;
                    for (int i = 0; i < numFrames; i++)
                    {
                        float z = (semitones[i] - mean) / stdDev;
                        normPitch[i] = Mathf.Clamp(z, -3.5f, 3.5f);
                    }
                }
            }

            float[] energyEnv = new float[numFrames];
            if (maxRms > 1e-5f)
            {
                for (int i = 0; i < numFrames; i++)
                {
                    energyEnv[i] = Mathf.Clamp01(rawRms[i] / maxRms);
                }
            }

            var contour = new ProsodyContour
            {
                normalizedPitch = normPitch,
                energyEnvelope = energyEnv,
                activeDurationSeconds = trimmedSamples.Length / (float)sampleRate
            };
            return new ProsodyExtractionResult(contour, stdDev, isMonotone);
        }

        private static float EstimateYinPitch(
            float[] samples,
            int offset,
            int integrationLen,
            int tauMin,
            int tauMax,
            int sampleRate,
            float[] diff,
            float[] cmnd)
        {
            diff[0] = 0f;
            cmnd[0] = 1f;
            float runningSum = 0f;

            for (int tau = 1; tau <= tauMax; tau++)
            {
                double sum = 0.0;
                for (int j = 0; j < integrationLen; j++)
                {
                    float delta = samples[offset + j] - samples[offset + j + tau];
                    sum += delta * delta;
                }
                float d = (float)sum;
                diff[tau] = d;
                runningSum += d;
                cmnd[tau] = runningSum > 1e-9f ? d * tau / runningSum : 1f;
            }

            int bestTau = -1;
            for (int tau = tauMin; tau <= tauMax; tau++)
            {
                if (cmnd[tau] < YinThreshold)
                {
                    while (tau + 1 <= tauMax && cmnd[tau + 1] < cmnd[tau])
                    {
                        tau++;
                    }
                    bestTau = tau;
                    break;
                }
            }

            if (bestTau < 0)
            {
                return 0f;
            }

            float refinedTau = bestTau;
            if (bestTau > 1 && bestTau < tauMax)
            {
                float s0 = cmnd[bestTau - 1];
                float s1 = cmnd[bestTau];
                float s2 = cmnd[bestTau + 1];
                float denom = 2f * (2f * s1 - s2 - s0);
                if (Mathf.Abs(denom) > 1e-7f)
                {
                    refinedTau = bestTau + (s2 - s0) / denom;
                }
            }

            return refinedTau > 0f ? sampleRate / refinedTau : 0f;
        }

        private static void InterpolateUnvoicedGaps(float[] values, bool[] voiced)
        {
            int n = values.Length;
            int firstVoiced = -1;
            for (int i = 0; i < n; i++)
            {
                if (voiced[i])
                {
                    firstVoiced = i;
                    break;
                }
            }
            if (firstVoiced < 0)
            {
                return;
            }

            for (int i = 0; i < firstVoiced; i++)
            {
                values[i] = values[firstVoiced];
            }

            int prevVoiced = firstVoiced;
            for (int i = firstVoiced + 1; i < n; i++)
            {
                if (voiced[i])
                {
                    if (i - prevVoiced > 1)
                    {
                        float startVal = values[prevVoiced];
                        float endVal = values[i];
                        int gap = i - prevVoiced;
                        for (int k = 1; k < gap; k++)
                        {
                            values[prevVoiced + k] = Mathf.Lerp(startVal, endVal, k / (float)gap);
                        }
                    }
                    prevVoiced = i;
                }
            }

            for (int i = prevVoiced + 1; i < n; i++)
            {
                values[i] = values[prevVoiced];
            }
        }
    }
}
