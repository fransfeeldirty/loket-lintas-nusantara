using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace LoketNusantara.Voice
{
    public static class TextSimilarityScorer
    {
        public static float ComputeBestSimilarity(
            string transcript,
            string targetPhrase,
            IReadOnlyList<string> aliases = null)
        {
            string normTranscript = NormalizeIndonesianText(transcript);
            if (string.IsNullOrEmpty(normTranscript))
            {
                return 0f;
            }

            float best = ComputeSingleSimilarity(normTranscript, NormalizeIndonesianText(targetPhrase));
            if (aliases != null)
            {
                for (int i = 0; i < aliases.Count; i++)
                {
                    if (!string.IsNullOrWhiteSpace(aliases[i]))
                    {
                        float candidate = ComputeSingleSimilarity(normTranscript, NormalizeIndonesianText(aliases[i]));
                        if (candidate > best)
                        {
                            best = candidate;
                        }
                    }
                }
            }

            return Mathf.Clamp01(best);
        }

        public static string NormalizeIndonesianText(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(raw.Length);
            bool lastWasSpace = true;

            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(char.ToLowerInvariant(c));
                    lastWasSpace = false;
                }
                else if (char.IsWhiteSpace(c) || c == '-' || c == '_')
                {
                    if (!lastWasSpace)
                    {
                        sb.Append(' ');
                        lastWasSpace = true;
                    }
                }
            }

            return sb.ToString().Trim();
        }

        private static float ComputeSingleSimilarity(string normA, string normB)
        {
            if (string.IsNullOrEmpty(normA) || string.IsNullOrEmpty(normB))
            {
                return 0f;
            }
            if (normA == normB)
            {
                return 1f;
            }

            int charDist = LevenshteinDistance(normA, normB);
            float charSim = 1f - charDist / (float)Math.Max(normA.Length, normB.Length);

            string[] tokensA = normA.Split(' ');
            string[] tokensB = normB.Split(' ');
            int wordDist = TokenLevenshteinDistance(tokensA, tokensB);
            float wordSim = 1f - wordDist / (float)Math.Max(tokensA.Length, tokensB.Length);

            return Mathf.Clamp01(0.65f * charSim + 0.35f * wordSim);
        }

        private static int LevenshteinDistance(string s, string t)
        {
            int n = s.Length;
            int m = t.Length;
            int[] prev = new int[m + 1];
            int[] curr = new int[m + 1];

            for (int j = 0; j <= m; j++)
            {
                prev[j] = j;
            }

            for (int i = 1; i <= n; i++)
            {
                curr[0] = i;
                char sc = s[i - 1];
                for (int j = 1; j <= m; j++)
                {
                    int cost = sc == t[j - 1] ? 0 : 1;
                    curr[j] = Math.Min(Math.Min(curr[j - 1] + 1, prev[j] + 1), prev[j - 1] + cost);
                }
                (prev, curr) = (curr, prev);
            }

            return prev[m];
        }

        private static int TokenLevenshteinDistance(string[] s, string[] t)
        {
            int n = s.Length;
            int m = t.Length;
            int[] prev = new int[m + 1];
            int[] curr = new int[m + 1];

            for (int j = 0; j <= m; j++)
            {
                prev[j] = j;
            }

            for (int i = 1; i <= n; i++)
            {
                curr[0] = i;
                for (int j = 1; j <= m; j++)
                {
                    int cost = string.Equals(s[i - 1], t[j - 1], StringComparison.Ordinal) ? 0 : 1;
                    curr[j] = Math.Min(Math.Min(curr[j - 1] + 1, prev[j] + 1), prev[j - 1] + cost);
                }
                (prev, curr) = (curr, prev);
            }

            return prev[m];
        }
    }
}
