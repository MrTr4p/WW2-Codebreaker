using System.Text;

namespace Codebreaker
{
    public static class AtbashCipher
    {
        public static string Transform(string text)
        {
            var result = new StringBuilder();

            foreach (char original in text ?? "")
            {
                char c = char.ToUpperInvariant(original);
                if (c < 'A' || c > 'Z')
                {
                    result.Append(original);
                    continue;
                }

                char replacement = (char)('Z' - (c - 'A'));
                if (char.IsLower(original))
                    replacement = char.ToLowerInvariant(replacement);
                result.Append(replacement);
            }

            return result.ToString();
        }
    }
}
