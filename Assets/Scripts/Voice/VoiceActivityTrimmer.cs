using System;
using UnityEngine;

namespace LoketNusantara.Voice
{
    public readonly struct TrimResult
    {
        public bool IsValidSpeech { get; }
        public float[] TrimmedSamples { get; }
        public float[] SttPaddedSamples { get; }
        public float ActiveDurationSeconds { get; }
        public float PeakRms { get; }

        public TrimResult(
            bool isValidSpeech,
            float[] trimmedSamples,
            float[] sttPaddedSamples,
            float activeDurationSeconds,
            float peakRms)
        {
            IsValidSpeech = isValidSpeech;
            TrimmedSamples = trimmedSamples ?? Array.Empty<float>();
            SttPaddedSamples = sttPaddedSamples ?? Array.Empty<float>();
            ActiveDurationSeconds = activeDurationSeconds;
            PeakRms = peakRms;
        }
    }

    public static class VoiceActivityTrimmer
    {
        public static TrimResult TrimAndPad(
            float[] samples,
            int sampleRate = 16000,
            float rmsSilenceThreshold = 0.012f,
            float minSpeechSeconds = 0.35f,
            float minSttSeconds = 1.25f)
        {
            if (samples == null || samples.Length == 0 || sampleRate <= 0)
            {
                return new TrimResult(false, Array.Empty<float>(), Array.Empty<float>(), 0f, 0f);
            }

            int windowSize = Mathf.Max(64, sampleRate / 50); // 20 ms
            int numWindows = samples.Length / windowSize;
            if (numWindows == 0)
            {
                return new TrimResult(false, Array.Empty<float>(), Array.Empty<float>(), 0f, 0f);
            }

            int firstActive = -1;
            int lastActive = -1;
            float peakRms = 0f;

            for (int w = 0; w < numWindows; w++)
            {
                int offset = w * windowSize;
                double sumSq = 0.0;
                for (int i = 0; i < windowSize; i++)
                {
                    float s = samples[offset + i];
                    sumSq += s * s;
                }
                float rms = (float)Math.Sqrt(sumSq / windowSize);
                if (rms > peakRms)
                {
                    peakRms = rms;
                }
                if (rms >= rmsSilenceThreshold)
                {
                    if (firstActive < 0)
                    {
                        firstActive = w;
                    }
                    lastActive = w;
                }
            }

            if (firstActive < 0 || peakRms < rmsSilenceThreshold * 1.5f)
            {
                return new TrimResult(false, Array.Empty<float>(), Array.Empty<float>(), 0f, peakRms);
            }

            int startSample = Mathf.Max(0, (firstActive - 1) * windowSize);
            int endSample = Mathf.Min(samples.Length, (lastActive + 2) * windowSize);
            int trimmedLen = endSample - startSample;
            float activeSeconds = trimmedLen / (float)sampleRate;

            if (activeSeconds < minSpeechSeconds)
            {
                return new TrimResult(false, Array.Empty<float>(), Array.Empty<float>(), activeSeconds, peakRms);
            }

            float[] trimmed = new float[trimmedLen];
            Array.Copy(samples, startSample, trimmed, 0, trimmedLen);

            int minSttSamples = Mathf.CeilToInt(minSttSeconds * sampleRate);
            int paddedLen = Mathf.Max(trimmedLen + sampleRate / 4, minSttSamples);
            float[] sttPadded = new float[paddedLen];
            Array.Copy(trimmed, 0, sttPadded, 0, trimmedLen);

            return new TrimResult(true, trimmed, sttPadded, activeSeconds, peakRms);
        }
    }
}
