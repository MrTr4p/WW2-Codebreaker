using System;
using System.Text;

namespace Codebreaker
{
    public static class XorCipher
    {
        public static string Transform(string text, byte[] pad, bool decrypt = false)
        {
            byte[] data = decrypt ? CipherText.ParseHex(text) : Encoding.ASCII.GetBytes(CipherText.Alphanumeric(text));
            if (pad == null || pad.Length < data.Length)
                throw new ArgumentException("The pad must cover every message byte.");

            var result = new byte[data.Length];
            for (int i = 0; i < data.Length; i++)
            {
                result[i] = (byte)(data[i] ^ pad[i]);
                if (decrypt && !(result[i] >= 'A' && result[i] <= 'Z') &&
                    !(result[i] >= '0' && result[i] <= '9'))
                    throw new ArgumentException("This trial produces non-message bytes. Recheck the reference and alignment.");
            }

            return decrypt ? Encoding.ASCII.GetString(result) : CipherText.Hex(result);
        }

        public static byte[] RecoverPad(string referenceCipher, string knownPlaintext)
        {
            byte[] cipher = CipherText.ParseHex(referenceCipher);
            byte[] known = Encoding.ASCII.GetBytes(CipherText.Alphanumeric(knownPlaintext));
            if (cipher.Length == 0 || cipher.Length != known.Length)
                throw new ArgumentException("The known text must cover exactly the reference bytes (A-Z and digits).");

            var pad = new byte[cipher.Length];
            for (int i = 0; i < pad.Length; i++)
                pad[i] = (byte)(cipher[i] ^ known[i]);
            return pad;
        }
    }
}
