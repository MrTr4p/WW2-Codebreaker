using System;
using System.Linq;
using System.Text;

namespace Codebreaker
{
    public static class PlayfairCipher
    {
        public static string Square(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword) ||
                keyword.Any(c => char.ToUpperInvariant(c) < 'A' || char.ToUpperInvariant(c) > 'Z'))
                throw new ArgumentException("Enter an A-Z keyword. I and J share a cell.");

            string letters = (keyword.ToUpperInvariant() + CipherText.Alphabet).Replace('J', 'I');
            return new string(letters.Distinct().ToArray());
        }

        public static string Prepare(string text)
        {
            string[] digits = { "ZERO", "ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN", "EIGHT", "NINE" };
            var expanded = new StringBuilder();
            foreach (char c in text ?? "")
                expanded.Append(c >= '0' && c <= '9' ? digits[c - '0'] : c.ToString());

            string letters = CipherText.Letters(expanded.ToString()).Replace('J', 'I');
            var result = new StringBuilder();

            for (int i = 0; i < letters.Length;)
            {
                char first = letters[i++];
                char second;
                if (i >= letters.Length || letters[i] == first)
                    second = first == 'X' ? 'Q' : 'X';
                else
                    second = letters[i++];

                result.Append(first);
                result.Append(second);
            }

            return result.ToString();
        }

        public static string Transform(string text, string keyword, bool decrypt = false)
        {
            string square = Square(keyword);
            string input = decrypt ? CipherText.Letters(text).Replace('J', 'I') : Prepare(text);
            if (decrypt && (input.Length % 2 != 0 ||
                input.Length != (text ?? "").Count(c => !char.IsWhiteSpace(c))))
                throw new ArgumentException("Playfair ciphertext must contain an even number of letters.");

            var result = new StringBuilder();
            int step = decrypt ? -1 : 1;

            for (int i = 0; i < input.Length; i += 2)
            {
                int first = square.IndexOf(input[i]);
                int second = square.IndexOf(input[i + 1]);
                int firstRow = first / 5;
                int firstColumn = first % 5;
                int secondRow = second / 5;
                int secondColumn = second % 5;

                if (firstRow == secondRow)
                {
                    firstColumn = CipherText.Mod(firstColumn + step, 5);
                    secondColumn = CipherText.Mod(secondColumn + step, 5);
                }
                else if (firstColumn == secondColumn)
                {
                    firstRow = CipherText.Mod(firstRow + step, 5);
                    secondRow = CipherText.Mod(secondRow + step, 5);
                }
                else
                {
                    int savedColumn = firstColumn;
                    firstColumn = secondColumn;
                    secondColumn = savedColumn;
                }

                result.Append(square[firstRow * 5 + firstColumn]);
                result.Append(square[secondRow * 5 + secondColumn]);
            }

            return result.ToString();
        }
    }
}
