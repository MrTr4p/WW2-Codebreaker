using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Codebreaker
{
    public enum PaperMethod { Pencil, Shift, Vigenere, Substitution, Columns }

    [Serializable] public sealed class PaperAttempt
    {
        public PaperMethod method;
        public string key = "", guesses = "", notes = "", pattern = "", transcription = "";
        public PaperDrawing drawing = new PaperDrawing();
        public PaperDrawing blankDrawing = new PaperDrawing();
        public int width = 4, column, page, gridPage;

        public string Symbols(string ciphertext) => method == PaperMethod.Columns ? CipherText.Alphanumeric(ciphertext) :
            new string((ciphertext ?? "").ToUpperInvariant().Where(c => c >= 'A' && c <= 'Z').ToArray());

        public string Guesses(string ciphertext)
        {
            int length = Symbols(ciphertext).Length;
            return (guesses ?? "").PadRight(length, '_').Substring(0, length);
        }

        public void SetGuess(string ciphertext, int position, char value)
        {
            string symbols = Symbols(ciphertext);
            if (position < 0 || position >= symbols.Length) return;
            value = char.ToUpperInvariant(value);
            if (!(value >= 'A' && value <= 'Z') && !(method == PaperMethod.Columns && value >= '0' && value <= '9')) value = '_';
            var draft = Guesses(ciphertext).ToCharArray();
            int shift = value == '_' ? 0 : (symbols[position] - value + 26) % 26;
            for (int i = 0; i < draft.Length; i++)
            {
                bool applies = i == position || method == PaperMethod.Shift ||
                    (method == PaperMethod.Substitution && symbols[i] == symbols[position]) ||
                    (method == PaperMethod.Vigenere && i % width == position % width);
                if (applies) draft[i] = value == '_' ? '_' : method == PaperMethod.Shift || method == PaperMethod.Vigenere ?
                    (char)('A' + (symbols[i] - 'A' - shift + 26) % 26) : value;
            }
            guesses = new string(draft);
            if (method == PaperMethod.Shift) key = value == '_' ? "" : shift.ToString();
        }

        public int? TrialShift(string ciphertext)
        {
            if (method != PaperMethod.Shift) return null;
            string symbols = Symbols(ciphertext), draft = Guesses(ciphertext);
            // Older pencil drafts predate the wheel and may have no recorded key.
            for (int i = 0; i < symbols.Length; i++)
                if (draft[i] >= 'A' && draft[i] <= 'Z') return (symbols[i] - draft[i] + 26) % 26;
            return int.TryParse(key, out int shift) && shift >= 0 && shift <= 25 ? shift : (int?)null;
        }

        public void SetShift(string ciphertext, int shift)
        {
            method = PaperMethod.Shift;
            key = ((shift % 26 + 26) % 26).ToString();
            Apply(ciphertext, out _);
        }

        public static bool TryOrder(string key, int width, out int[] order)
        {
            string[] parts = (key ?? "").Split(new[] { ' ', ',', '-', ';' }, StringSplitOptions.RemoveEmptyEntries);
            order = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            { if (!int.TryParse(parts[i], out int value)) return false; order[i] = value - 1; }
            return order.Length == width && order.OrderBy(x => x).SequenceEqual(Enumerable.Range(0, width));
        }

        public bool Apply(string ciphertext, out string message)
        {
            message = "Test applied. Check the whole reading.";
            string reading;
            switch (method)
            {
                case PaperMethod.Shift:
                    if (!int.TryParse(key, out int shift) || shift < 0 || shift > 25)
                    { message = "Write a shift from 0 to 25."; return false; }
                    reading = CaesarCipher.Transform(ciphertext, -shift); break;
                case PaperMethod.Vigenere:
                    string keyword = (key ?? "").Trim().ToUpperInvariant();
                    if (keyword.Length < 1 || keyword.Length > 12 || keyword.Any(c => c < 'A' || c > 'Z'))
                    { message = "Write a keyword of 1–12 letters."; return false; }
                    reading = VigenereCipher.Transform(ciphertext, keyword, true);
                    width = keyword.Length; column = Math.Min(column, width - 1); break;
                case PaperMethod.Columns:
                    if (!TryOrder(key, width, out var order))
                    { message = "Use each column once: e.g. 3 1 4 2."; return false; }
                    reading = ColumnarCipher.Transform(ciphertext, order, true); break;
                default: message = "Pencil a guess beneath a cipher letter."; return false;
            }
            guesses = Symbols(reading);
            return true;
        }

        public string Reading(string ciphertext)
        {
            if (!string.IsNullOrWhiteSpace(transcription)) return transcription;
            string draft = Guesses(ciphertext);
            if (method == PaperMethod.Columns) return draft;
            var output = new StringBuilder(); int index = 0;
            foreach (char c in (ciphertext ?? "").ToUpperInvariant())
                output.Append(c >= 'A' && c <= 'Z' ? draft[index++] : c);
            return output.ToString();
        }

        public int[] Matches(string ciphertext)
        {
            string symbols = Symbols(ciphertext), search = Symbols(pattern);
            if (search.Length == 0) return new int[0];
            return Enumerable.Range(0, Math.Max(0, symbols.Length - search.Length + 1))
                .Where(i => string.CompareOrdinal(symbols, i, search, 0, search.Length) == 0).ToArray();
        }

        public string Grid(string ciphertext)
        {
            if (method == PaperMethod.Columns && TryOrder(key, width, out var order))
                return ColumnarCipher.Transform(ciphertext, order, true);
            return Symbols(ciphertext);
        }

        public PaperAttempt Copy() => new PaperAttempt { method = method, key = key, guesses = guesses,
            notes = notes, pattern = pattern, transcription=transcription, drawing=drawing.Copy(),blankDrawing=blankDrawing.Copy(),
            width = width, column = column, page = page, gridPage = gridPage };
    }

    [Serializable] public sealed class PaperWorksheet
    {
        public CipherBenchState bench = new CipherBenchState();
        public int packetId, active;
        public List<PaperAttempt> attempts = new List<PaperAttempt> { new PaperAttempt() };
        public PaperAttempt Current => attempts[active];
        public void NewDraft()
        {
            if (attempts.Count >= 12) return;
            attempts.Add(Current.Copy()); active = attempts.Count - 1;
        }
    }
}
