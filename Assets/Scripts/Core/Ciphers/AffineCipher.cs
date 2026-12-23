using System;

namespace Codebreaker
{
    public static class AffineCipher
    {
        public static readonly int[] Multipliers = { 1, 3, 5, 7, 9, 11, 15, 17, 19, 21, 23, 25 };

        public static string Transform(string text, int a, int b, bool decrypt = false)
        {
            a = CipherText.Mod(a);
            b = CipherText.Mod(b);
            if (Array.IndexOf(Multipliers, a) < 0)
                throw new ArgumentException("Multiplier must be coprime to 26: 1,3,5,7,9,11,15,17,19,21,23,25.");

            int inverse = 1;
            while (inverse * a % 26 != 1)
                inverse++;

            var map = new char[26];
            for (int i = 0; i < map.Length; i++)
            {
                int value = decrypt ? inverse * (i - b) : a * i + b;
                map[i] = (char)('A' + CipherText.Mod(value));
            }

            return SubstitutionCipher.Transform(text, new string(map));
        }
    }
}
