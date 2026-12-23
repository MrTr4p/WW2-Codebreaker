using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Codebreaker
{
    public static class AesCipher
    {
        public const string Prefix = "AES1";
        public const string OraclePrefix = "CBC1";

        public static string EncryptOracle(string plaintext, byte[] key)
        {
            byte[] iv = new byte[16];
            using (var random = RandomNumberGenerator.Create())
                random.GetBytes(iv);

            byte[] ciphertext = Transform(Encoding.UTF8.GetBytes(plaintext), key, iv, false);
            return OraclePrefix + ":" + Hex(iv) + ":" + Hex(ciphertext);
        }

        public static byte[][] OracleBlocks(string envelope)
        {
            string[] fields = (envelope ?? "").Trim().Split(':');
            if (fields.Length != 3 || fields[0] != OraclePrefix)
                throw new ArgumentException("Select a CBC1 padding-oracle intercept.");

            byte[] iv = ParseHex(fields[1]);
            byte[] ciphertext = ParseHex(fields[2]);
            if (iv.Length != 16 || ciphertext.Length == 0 || ciphertext.Length % 16 != 0)
                throw new ArgumentException("CBC needs a 16-byte IV and complete 16-byte ciphertext blocks.");

            var blocks = new byte[1 + ciphertext.Length / 16][];
            blocks[0] = iv;
            for (int i = 1; i < blocks.Length; i++)
            {
                blocks[i] = new byte[16];
                Array.Copy(ciphertext, (i - 1) * 16, blocks[i], 0, 16);
            }
            return blocks;
        }

        public static string DecryptOracle(string envelope, byte[] key)
        {
            byte[][] blocks = OracleBlocks(envelope);
            byte[] ciphertext = blocks.Skip(1).SelectMany(block => block).ToArray();
            byte[] plaintext = Transform(ciphertext, key, blocks[0], true);
            return new UTF8Encoding(false, true).GetString(plaintext);
        }

        public static byte[] DecryptBlock(byte[] block, byte[] key)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.Mode = CipherMode.ECB;
                aes.Padding = PaddingMode.None;
                using (var decrypt = aes.CreateDecryptor())
                    return decrypt.TransformFinalBlock(block, 0, block.Length);
            }
        }

        public static bool ValidPadding(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0 || bytes.Length % 16 != 0)
                return false;

            int padding = bytes[bytes.Length - 1];
            if (padding < 1 || padding > 16)
                return false;

            for (int i = bytes.Length - padding; i < bytes.Length; i++)
            {
                if (bytes[i] != padding)
                    return false;
            }
            return true;
        }

        public static byte[] ParseKey(string hex)
        {
            byte[] key = ParseHex(hex);
            if (key.Length != 16)
                throw new ArgumentException("Enter the 32 hex digits of your 16-byte AES-128 key.");
            return key;
        }

        public static byte[] ParseHex(string text)
        {
            string hex = new string((text ?? "").Where(c => !char.IsWhiteSpace(c)).ToArray());
            if (hex.Length % 2 != 0 || hex.Any(c => !Uri.IsHexDigit(c)))
                throw new ArgumentException("Use complete hexadecimal bytes (0-9 and A-F).");
            var bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            return bytes;
        }

        public static string Hex(byte[] bytes) => BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();

        public static string Fingerprint(byte[] key)
        {
            using (var hash = SHA256.Create())
                return Hex(hash.ComputeHash(key)).Substring(0, 8);
        }

        private static byte[] AuthenticationKey(byte[] key)
        {
            using (var mac = new HMACSHA256(key))
                return mac.ComputeHash(Encoding.ASCII.GetBytes("CODEBREAKER-AES1-MAC"));
        }

        private static byte[] Authenticate(byte[] key, byte[] iv, byte[] ciphertext)
        {
            byte[] content = Encoding.ASCII.GetBytes(Prefix).Concat(iv).Concat(ciphertext).ToArray();
            using (var mac = new HMACSHA256(AuthenticationKey(key)))
                return mac.ComputeHash(content);
        }

        private static byte[] Transform(byte[] input, byte[] key, byte[] iv, bool decrypt)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.IV = iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                using (var transform = decrypt ? aes.CreateDecryptor() : aes.CreateEncryptor())
                    return transform.TransformFinalBlock(input, 0, input.Length);
            }
        }

        public static string Encrypt(string plaintext, byte[] key)
        {
            if (key == null || key.Length != 16)
                throw new ArgumentException("AES-128 requires 16 key bytes.");
            byte[] iv = new byte[16];
            using (var random = RandomNumberGenerator.Create())
                random.GetBytes(iv);
            byte[] ciphertext = Transform(Encoding.UTF8.GetBytes(plaintext), key, iv, false);
            return Prefix + ":" + Hex(iv) + ":" + Hex(ciphertext) + ":" + Hex(Authenticate(key, iv, ciphertext));
        }

        public static string Decrypt(string envelope, string keyHex)
        {
            byte[] key = ParseKey(keyHex);
            string[] fields = (envelope ?? "").Trim().Split(':');
            if (fields.Length != 4 || fields[0] != Prefix)
                throw new ArgumentException("Select an AES1 intercept: version : IV : ciphertext : authentication tag.");
            byte[] iv = ParseHex(fields[1]);
            byte[] ciphertext = ParseHex(fields[2]);
            byte[] tag = ParseHex(fields[3]);
            if (iv.Length != 16 || ciphertext.Length == 0 || ciphertext.Length % 16 != 0 || tag.Length != 32)
                throw new ArgumentException("The AES envelope has an invalid IV, block length or authentication tag.");
            byte[] expected = Authenticate(key, iv, ciphertext);
            int difference = 0;
            for (int i = 0; i < tag.Length; i++)
                difference |= tag[i] ^ expected[i];
            if (difference != 0)
                throw new ArgumentException("Authentication failed. Check your key and the complete intercept.");

            try
            {
                byte[] plaintext = Transform(ciphertext, key, iv, true);
                return new UTF8Encoding(false, true).GetString(plaintext);
            }
            catch (Exception ex) when (ex is CryptographicException || ex is DecoderFallbackException)
            {
                throw new ArgumentException("The AES message could not be decrypted. Check the key and intercept.");
            }
        }
    }
}
