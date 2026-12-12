using System;

namespace TestScript
{
    /// <summary>
    /// Variants of Jenkins' one-at-a-time hash ("joaat") as used by RAGE, kept to compare
    /// against RAGE.AtStringHash.
    /// </summary>
    internal static class JoaatHash
    {
        /// <summary>Plain joaat over the UTF-16 code units of <paramref name="input"/>.</summary>
        public static uint Compute(string input)
        {
            if (input == null)
                throw new ArgumentNullException(nameof(input));

            uint hash = 0;
            foreach (char c in input)
                hash = Mix(hash, c);

            return Finish(hash);
        }

        /// <summary>Joaat over the lowercased input (what RAGE.AtStringHash does for model names).</summary>
        public static uint ComputeLowercase(string input)
        {
            if (input == null)
                throw new ArgumentNullException(nameof(input));

            return Compute(input.ToLowerInvariant());
        }

        /// <summary>
        /// Joaat over the low byte of each char only (the engine hashes ASCII byte strings).
        /// </summary>
        public static uint ComputeAsciiBytes(string input)
        {
            if (input == null)
                throw new ArgumentNullException(nameof(input));

            uint hash = 0;
            for (int i = 0; i < input.Length; i++)
                hash = Mix(hash, (byte)input[i]);

            return Finish(hash);
        }

        /// <summary>
        /// The engine's key hash: an optional surrounding pair of quotes is skipped, A-Z is
        /// lowercased and '\\' becomes '/'. 0 and 1 are reserved by the engine, so they are bumped by 2.
        /// </summary>
        public static uint ComputeEngineKey(string name)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentNullException(nameof(name));

            uint key = 0;
            foreach (char c in NormalizedChars(name))
                key = Mix(key, c);

            key = Finish(key);
            return key < 2 ? key + 2 : key;
        }

        /// <summary>
        /// Rockstar's seeded variant: same normalization as <see cref="ComputeEngineKey"/>, a
        /// different mixing step, and a final <c>32769 * ((9*x) ^ ((9*x) &gt;&gt; 11))</c>.
        /// </summary>
        /// <param name="seed">Initial accumulator; for native hashing this is the script's seed.</param>
        public static uint ComputeSeeded(string input, uint seed)
        {
            if (input == null)
                throw new ArgumentNullException(nameof(input));

            uint h = seed;
            foreach (char c in NormalizedChars(input))
            {
                uint mix = 1025u * (h + (byte)c);
                h = (mix >> 6) ^ mix;
            }

            uint f = 9u * h;
            return 32769u * (f ^ (f >> 11));
        }

        private static System.Collections.Generic.IEnumerable<char> NormalizedChars(string input)
        {
            bool quoted = input.Length > 0 && input[0] == '"';
            for (int i = quoted ? 1 : 0; i < input.Length; i++)
            {
                char c = input[i];
                if (quoted && c == '"')
                    yield break;

                if (c >= 'A' && c <= 'Z')
                    c = (char)(c + ('a' - 'A'));
                else if (c == '\\')
                    c = '/';

                yield return c;
            }
        }

        private static uint Mix(uint hash, uint value)
        {
            hash += value;
            hash += hash << 10;
            hash ^= hash >> 6;
            return hash;
        }

        private static uint Finish(uint hash)
        {
            hash += hash << 3;
            hash ^= hash >> 11;
            hash += hash << 15;
            return hash;
        }
    }
}
