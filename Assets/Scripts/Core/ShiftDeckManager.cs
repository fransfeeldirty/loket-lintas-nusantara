using System;
using System.Collections.Generic;

namespace LoketNusantara.Core
{
    public readonly struct ShiftGuestAssignment
    {
        public TribeProfile Tribe { get; }
        public PhraseEntry Phrase { get; }

        public ShiftGuestAssignment(TribeProfile tribe, PhraseEntry phrase)
        {
            Tribe = tribe;
            Phrase = phrase;
        }
    }

    public sealed class ShiftDeckManager
    {
        private readonly Dictionary<string, string> _lastPhraseIdByTribe = new Dictionary<string, string>();

        public List<ShiftGuestAssignment> BuildShiftQueue(
            IReadOnlyList<TribeProfile> pool,
            int guestsPerShift = 6,
            int? seed = null)
        {
            if (pool == null || pool.Count == 0)
            {
                throw new ArgumentException("Tribe pool must contain at least one TribeProfile.", nameof(pool));
            }
            if (guestsPerShift <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(guestsPerShift));
            }

            var rng = seed.HasValue ? new Random(seed.Value) : new Random();
            var result = new List<ShiftGuestAssignment>(guestsPerShift);
            var working = new List<TribeProfile>(pool.Count);

            while (result.Count < guestsPerShift)
            {
                working.Clear();
                for (int i = 0; i < pool.Count; i++)
                {
                    if (pool[i] != null)
                    {
                        working.Add(pool[i]);
                    }
                }
                if (working.Count == 0)
                {
                    throw new ArgumentException("Tribe pool contains only null entries.", nameof(pool));
                }

                for (int i = working.Count - 1; i > 0; i--)
                {
                    int swapIdx = rng.Next(i + 1);
                    (working[i], working[swapIdx]) = (working[swapIdx], working[i]);
                }

                for (int i = 0; i < working.Count && result.Count < guestsPerShift; i++)
                {
                    TribeProfile tribe = working[i];
                    PhraseEntry phrase = PickNonRepeatingPhrase(tribe, rng);
                    result.Add(new ShiftGuestAssignment(tribe, phrase));
                }
            }

            return result;
        }

        public void AppendNextCycle(
            List<ShiftGuestAssignment> queue,
            IReadOnlyList<TribeProfile> pool,
            int? seed = null)
        {
            if (queue == null)
            {
                throw new ArgumentNullException(nameof(queue));
            }
            if (pool == null || pool.Count == 0)
            {
                throw new ArgumentException("Tribe pool must contain at least one TribeProfile.", nameof(pool));
            }

            var rng = seed.HasValue ? new Random(seed.Value) : new Random();
            var working = new List<TribeProfile>(pool.Count);
            for (int i = 0; i < pool.Count; i++)
            {
                if (pool[i] != null)
                {
                    working.Add(pool[i]);
                }
            }
            if (working.Count == 0)
            {
                throw new ArgumentException("Tribe pool contains only null entries.", nameof(pool));
            }

            for (int i = working.Count - 1; i > 0; i--)
            {
                int swapIdx = rng.Next(i + 1);
                (working[i], working[swapIdx]) = (working[swapIdx], working[i]);
            }

            if (queue.Count > 0 && working.Count > 1)
            {
                string previousTribeId = queue[queue.Count - 1].Tribe != null
                    ? queue[queue.Count - 1].Tribe.tribeId
                    : null;
                if (!string.IsNullOrEmpty(previousTribeId) &&
                    string.Equals(working[0].tribeId, previousTribeId, StringComparison.OrdinalIgnoreCase))
                {
                    (working[0], working[working.Count - 1]) = (working[working.Count - 1], working[0]);
                }
            }

            for (int i = 0; i < working.Count; i++)
            {
                TribeProfile tribe = working[i];
                PhraseEntry phrase = PickNonRepeatingPhrase(tribe, rng);
                queue.Add(new ShiftGuestAssignment(tribe, phrase));
            }
        }

        private PhraseEntry PickNonRepeatingPhrase(TribeProfile tribe, Random rng)
        {
            List<PhraseEntry> phrases = tribe.challengePhrases;
            if (phrases == null || phrases.Count == 0)
            {
                throw new InvalidOperationException($"Tribe '{tribe.tribeId}' has no challengePhrases.");
            }

            string tribeKey = string.IsNullOrEmpty(tribe.tribeId) ? tribe.name : tribe.tribeId;
            _lastPhraseIdByTribe.TryGetValue(tribeKey, out string previousId);

            if (phrases.Count == 1)
            {
                _lastPhraseIdByTribe[tribeKey] = phrases[0].phraseId;
                return phrases[0];
            }

            var candidates = new List<PhraseEntry>(phrases.Count);
            for (int i = 0; i < phrases.Count; i++)
            {
                if (phrases[i] != null && phrases[i].phraseId != previousId)
                {
                    candidates.Add(phrases[i]);
                }
            }

            PhraseEntry chosen = candidates.Count > 0
                ? candidates[rng.Next(candidates.Count)]
                : phrases[rng.Next(phrases.Count)];

            _lastPhraseIdByTribe[tribeKey] = chosen.phraseId;
            return chosen;
        }
    }
}
