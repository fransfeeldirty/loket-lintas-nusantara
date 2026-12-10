using System.Collections.Generic;
using UnityEngine;

namespace LoketNusantara.Core
{
    [CreateAssetMenu(fileName = "Tribe_New", menuName = "Loket Nusantara/Tribe Profile")]
    public class TribeProfile : ScriptableObject
    {
        public string tribeId;
        public string tribeDisplayName;
        public string regionName;
        public string npcDisplayName;

        public GameObject npcPrefab;
        public GameObject deskPropPrefab;
        public Texture2D panoramaTexture;

        public AudioClip entranceStingClip;
        public AudioClip greetingClip;
        public AudioClip passPraiseClip;
        public AudioClip failTeaseClip;

        [TextArea(2, 3)]
        public string greetingSubtitle;
        [TextArea(2, 3)]
        public string passSubtitle;
        [TextArea(2, 3)]
        public string failSubtitle;

        public List<PhraseEntry> challengePhrases = new List<PhraseEntry>();
    }
}
