using System;
using System.Linq;

namespace Codebreaker
{
    public static class CipherText
    {
        public const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

        public static string Alphanumeric(string text)
        {
            return new string((text ?? "").ToUpperInvariant()
                .Where(c => (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')).ToArray());
        }

        public static string Letters(string text)
        {
            return new string((text ?? "").ToUpperInvariant()
                .Where(c => c >= 'A' && c <= 'Z').ToArray());
        }

        public static int Mod(int value, int modulus = 26)
        {
            return (value % modulus + modulus) % modulus;
        }

        public static string Hex(byte[] bytes)
        {
            return string.Join(" ", bytes.Select(b => b.ToString("X2")));
        }

        public static byte[] ParseHex(string text)
        {
            string hex = new string((text ?? "").Where(c => !char.IsWhiteSpace(c)).ToArray());
            if (hex.Length % 2 != 0 || hex.Any(c => !Uri.IsHexDigit(c)))
                throw new ArgumentException("Use complete hex bytes, for example 4A 0F.");

            var bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            return bytes;
        }
    }
}
