using System;
using System.Text;

namespace Codebreaker
{
    public static class VigenereCipher
    {
        public static string Transform(string text, string key, bool decrypt = false)
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentException("A key is required.");

            key = key.ToUpperInvariant();
            foreach (char c in key)
            {
                if (c < 'A' || c > 'Z')
                    throw new ArgumentException("Use an alphabetic key.");
            }

            var result = new StringBuilder(text.Length);
            int position = 0;

            foreach (char c in text)
            {
                bool letter = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
                if (!letter)
                {
                    result.Append(c);
                    continue;
                }

                int shift = key[position % key.Length] - 'A';
                position++;
                if (decrypt)
                    shift = -shift;
                result.Append(CaesarCipher.Transform(c.ToString(), shift));
            }

            return result.ToString();
        }
    }
}
