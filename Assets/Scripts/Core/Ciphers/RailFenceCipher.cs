using System;

namespace Codebreaker
{
    public static class RailFenceCipher
    {
        public static int RailAt(int position, int rails)
        {
            if (rails < 2 || rails > 12)
                throw new ArgumentException("Choose 2-12 rails.");

            int cycle = 2 * (rails - 1);
            int step = position % cycle;
            return step < rails ? step : cycle - step;
        }

        public static string Transform(string text, int rails, bool decrypt = false)
        {
            RailAt(0, rails);
            string symbols = CipherText.Alphanumeric(text);
            var result = new char[symbols.Length];
            int cursor = 0;

            for (int rail = 0; rail < rails; rail++)
            {
                for (int position = 0; position < symbols.Length; position++)
                {
                    if (RailAt(position, rails) != rail)
                        continue;

                    if (decrypt)
                        result[position] = symbols[cursor++];
                    else
                        result[cursor++] = symbols[position];
                }
            }

            return new string(result);
        }
    }
}
