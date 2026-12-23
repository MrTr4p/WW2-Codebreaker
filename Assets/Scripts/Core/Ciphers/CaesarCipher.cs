using System.Text;

namespace Codebreaker
{
    public static class CaesarCipher
    {
        public static string Transform(string text, int shift)
        {
            shift = CipherText.Mod(shift);
            var result = new StringBuilder(text.Length);

            foreach (char c in text)
            {
                if (c >= 'A' && c <= 'Z')
                    result.Append((char)('A' + (c - 'A' + shift) % 26));
                else if (c >= 'a' && c <= 'z')
                    result.Append((char)('a' + (c - 'a' + shift) % 26));
                else
                    result.Append(c);
            }

            return result.ToString();
        }
    }
}
