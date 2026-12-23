using System;
using System.Linq;

namespace Codebreaker
{
    public static class ColumnarCipher
    {
        public static string Transform(string text, int[] order, bool decrypt = false)
        {
            if (order == null || order.Length < 2 || order.Length > 12 ||
                !order.OrderBy(column => column).SequenceEqual(Enumerable.Range(0, order.Length)))
                throw new ArgumentException("Use every column exactly once (2–12 columns).");

            string symbols = CipherText.Alphanumeric(text);
            var result = new char[symbols.Length];
            int cursor = 0;

            foreach (int column in order)
            {
                for (int position = column; position < symbols.Length; position += order.Length)
                {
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
