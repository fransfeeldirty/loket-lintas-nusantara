using System;

namespace LoketNusantara.Core
{
    [Serializable]
    public struct ProsodyContour
    {
        public float[] normalizedPitch;
        public float[] energyEnvelope;
        public float activeDurationSeconds;

        public bool IsValid =>
            normalizedPitch != null &&
            normalizedPitch.Length > 0 &&
            energyEnvelope != null &&
            energyEnvelope.Length == normalizedPitch.Length &&
            activeDurationSeconds > 0f;
    }
}
