using System;
using System.Linq;
using System.Text;

namespace Codebreaker
{
    public static class SubstitutionCipher
    {
        public static string Transform(string text, string map, bool decrypt = false)
        {
            map = (map ?? "").ToUpperInvariant();
            if (map.Length != 26 || map.Any(c => c < 'A' || c > 'Z') || map.Distinct().Count() != 26)
                throw new ArgumentException("Use every letter A-Z exactly once.");

            var result = new StringBuilder();
            foreach (char original in text ?? "")
            {
                char c = char.ToUpperInvariant(original);
                if (c < 'A' || c > 'Z')
                {
                    result.Append(original);
                    continue;
                }

                char replacement = decrypt ? CipherText.Alphabet[map.IndexOf(c)] : map[c - 'A'];
                if (char.IsLower(original))
                    replacement = char.ToLowerInvariant(replacement);
                result.Append(replacement);
            }

            return result.ToString();
        }
    }
}
