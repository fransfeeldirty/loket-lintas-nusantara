using System;
using UnityEngine;

namespace LoketNusantara.Core
{
    [Serializable]
    public class PhraseEntry
    {
        public string phraseId;
        [TextArea(2, 4)]
        public string targetPhrase;
        public string[] acceptedTranscriptAliases = Array.Empty<string>();
        public AudioClip referenceVoiceClip;
        public bool isHumanRecorded;
        public ProsodyContour bakedProsody;
    }
}
