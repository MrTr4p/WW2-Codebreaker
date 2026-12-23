using System;
using System.Linq;

namespace Codebreaker
{
    public enum CipherDifficulty { Easy, Medium, Hard }
    public sealed class CipherDefinition
    {
        public readonly OperationCipher Kind;
        public readonly CipherDifficulty Difficulty;
        public readonly string Id, Name, Tool;
        public readonly CipherReference Reference;
        public CipherDefinition(OperationCipher kind, CipherDifficulty difficulty, string id, string name, string tool,
            string mechanism, string example, string procedure, string caution)
        {
            Kind=kind; Difficulty=difficulty; Id=id; Name=name; Tool=tool;
            Reference=new CipherReference(id,name,difficulty.ToString().ToUpperInvariant()+" / FIELD METHOD",mechanism,
                "TRAINING / NOT A MISSION KEY\n"+example,kind==OperationCipher.Aes?"CBC1 has an IV and ciphertext blocks. Distinct padding errors leak one bit of information per chosen-ciphertext query.":"Compare repeated symbols, word shapes and the evidence slip for this session.",
                procedure,"A trial must explain the whole message and its time. Reject contradictory readings.",caution);
        }
    }
    public static class CipherCatalogue
    {
        public static readonly CipherDefinition[] All = {
            new CipherDefinition(OperationCipher.Caesar,CipherDifficulty.Easy,"caesar","Caesar","wheel",
                "Every letter rotates by one fixed amount. Spaces and digits stay in place.","Shift 3: ATTACK → DWWDFN",
                "Turn the inner alphabet ring. The fixed outer ring is the intercepted text. Record the shift and inspect the live reading.","The saved shift is modulo 26; turning back subtracts steps."),
            new CipherDefinition(OperationCipher.Atbash,CipherDifficulty.Easy,"atbash","Atbash","atbash",
                "The alphabet is mirrored: A becomes Z, B becomes Y. There is no secret key.","ATTACK → ZGGZXP",
                "Use the mirror-alphabet instrument and compare each outer letter to its reversed partner.","A fixed transformation is useful for recognition training."),
            new CipherDefinition(OperationCipher.RailFence,CipherDifficulty.Medium,"railfence","Rail Fence","rails",
                "Write the A-Z and digit symbols in a zigzag, then read each rail from top to bottom.","3 rails: ATTACKATDAWN → ACDTAKTANTAW",
                "Choose 3, 4 or 5 rails. Refill the rail rows and follow the zigzag. Digits take a position.","Spaces are removed. The zigzag always begins on the top rail moving down."),
            new CipherDefinition(OperationCipher.Affine,CipherDifficulty.Medium,"affine","Affine","affine",
                "Number letters A=0 to Z=25. Encrypt with (a × letter + b) modulo 26.","a=5, b=8: AFFINECIPHER → IHHWVCSWFRCP",
                "Use the calibration pairs to choose multiplier a and offset b. The bench shows your replacement alphabet and trial reading.","Only multipliers coprime to 26 have an inverse. Use the provided valid choices."),
            new CipherDefinition(OperationCipher.Substitution,CipherDifficulty.Medium,"substitution","Monoalphabetic Substitution","alphabets",
                "Each plaintext letter has one fixed replacement in a shuffled alphabet. Repeated-letter shapes survive.","Reversed alphabet: ATTACK → ZGGZXP",
                "Match the known calibration line to its intercepted copy. Pencil cipher-to-plain replacements in the alphabet tiles.","The calibration pangram contains every letter. The instrument never fills the secret map itself."),
            new CipherDefinition(OperationCipher.Transposition,CipherDifficulty.Medium,"columns","Columnar Transposition","columns",
                "Write A-Z and digits across rows, then read down columns in a chosen order.","Width 3 / order 3 1 2: ATTACKAT0600 → TK00AAA6TCT0",
                "Choose the width from the evidence slip. Swap column headings or enter a read order and inspect the rebuilt rows.","The last row can be short. There is no padding; every digit occupies a cell."),
            new CipherDefinition(OperationCipher.Vigenere,CipherDifficulty.Medium,"vigenere","Vigenère","periods",
                "A repeating keyword supplies a separate Caesar shift at each position of its period.","LEMON: ATTACKATDAWN → LXFOPVEFRNHR",
                "Compare period columns, enter a trial keyword or change each column shift, and read the result.","Only letters advance the keyword. Spaces, punctuation and digits do not."),
            new CipherDefinition(OperationCipher.Playfair,CipherDifficulty.Hard,"playfair","Playfair","playfair",
                "Letter pairs are encrypted using a keyed 5×5 square: same row, same column, or opposite rectangle corners.","MONARCHY: INSTRUMENTS → GATLMZCLRQXA",
                "Test the keywords on the evidence slip. Click each ciphertext pair to trace its two positions through your square.","I/J share a cell. X separates doubles (Q for XX). Times are spelled out. Keep fillers in your transcription."),
            new CipherDefinition(OperationCipher.Xor,CipherDifficulty.Hard,"xor","XOR / Reused Pad","xor",
                "Each message byte is XORed with a pad byte. This exercise deliberately reuses a pad from its first byte.","ASCII A (41 hex) XOR pad 01 → 40 hex",
                "Copy the intercepted calibration bytes and their known plaintext from the evidence slip. Recover the pad, then test it on the selected order.","A fresh random one-time pad cannot be solved from ciphertext alone. Only the documented pad reuse makes this mission solvable."),
            new CipherDefinition(OperationCipher.Aes,CipherDifficulty.Hard,"aes","AES-CBC / Padding Oracle","aes",
                "Modern offline exercise: CBC combines each decrypted 16-byte block with the previous ciphertext block (or IV). A vulnerable endpoint reveals padding validity.",
                "P = AES-decrypt(C) XOR previous. To test guess g for padding 01: previous byte XOR g XOR 01.",
                "Change the previous CBC block to force 01, then 02 02 padding. Confirm valid responses and recover bytes right to left. Complete the Python XOR formula to automate.",
                "Intentional unauthenticated CBC flaw. The oracle returns padding validity only. Authentication prevents this attack."),
        };
        public static CipherDefinition Get(OperationCipher kind) => All.First(d=>d.Kind==kind);
        public static bool TryParse(string text,out OperationCipher kind)
        {
            string id=(text??"").Trim().ToLowerInvariant().Replace("-","").Replace(" ","");
            if(id=="transposition" || id=="columnar")id="columns";
            if(id=="monoalphabetic" || id=="monoalph")id="substitution";
            if(id=="rail")id="railfence";
            var definition=All.FirstOrDefault(d=>d.Id==id);
            kind=definition?.Kind??OperationCipher.Caesar;return definition!=null;
        }
    }

    /// <summary>Private mission keys and deliberately public, sufficient field evidence.</summary>
    public sealed class CipherPuzzle
    {
        public readonly OperationCipher Kind;
        private readonly int shift, rails, a, b;
        private readonly string keyword, map;
        private readonly int[] columns;
        private readonly byte[] pad, aesKey;
        public readonly string Evidence;
        public readonly string KnownText="", KnownCipher="";
        private const string Calibration="PACK MY BOX WITH FIVE DOZEN LIQUOR JUGS. SIGNAL CHECK 0123456789.";
        private static readonly string[] Keywords={"OAK","FIR","ELM","ASH","BEECH","MAPLE"};
        public CipherPuzzle(OperationCipher kind,int seed,int shift=7,string keyword="OAK",int[] columns=null,bool chooseKeyword=false)
        {
            Kind=kind;this.shift=shift;var random=new Random(seed);
            this.keyword=chooseKeyword?Keywords[random.Next(Keywords.Length)]:keyword;
            this.columns=(int[])(columns??new[]{2,0,3,1}).Clone();
            rails=random.Next(3,6);a=AffineCipher.Multipliers[random.Next(1,AffineCipher.Multipliers.Length)];b=random.Next(26);
            var shuffled=CipherText.Alphabet.ToCharArray();
            for(int i=25;i>0;i--){int j=random.Next(i+1);char saved=shuffled[i];shuffled[i]=shuffled[j];shuffled[j]=saved;}
            map=new string(shuffled);pad=new byte[2048];random.NextBytes(pad);
            // Fresh process-only key, independent of the reproducible campaign seed.
            aesKey=new byte[16];
            using(var rng=System.Security.Cryptography.RandomNumberGenerator.Create())rng.GetBytes(aesKey);
            string clue;
            switch(kind)
            {
                case OperationCipher.Aes:
                    clue="CBC PADDING ORACLE / MODERN TRAINING\n\n"+
                        "The endpoint decrypts unauthenticated CBC and reports VALID PADDING or INVALID PADDING. No key is exposed.\n"+
                        "CBC relation: plaintext = AES-decrypt(target block) XOR previous block (IV for block 1).\n"+
                        "PKCS#7 endings: 01; 02 02; 03 03 03; ... sixteen 10 bytes (hex).\n\n"+
                        "Choose a target block. Start at byte 15 and force padding 01. For plaintext guess g, forge previous[pos] = originalPrevious[pos] XOR g XOR padding.\n"+
                        "For each recovered suffix byte, forge previous[j] = originalPrevious[j] XOR recovered[j] XOR padding.\n"+
                        "A valid response suggests a byte; flip the preceding byte to reject accidental longer padding. Keep only confirmed bytes, then work left.\n\n"+
                        "Use the AES bench to test and retain individual guesses. Export to Python and complete the missing XOR term to automate the same experiment.\n"+
                        "Budget: 262144 probes per intercept. Every 512 probes spend one mission second, plus the normal Python run cost.\n"+
                        "The proxy must be installed on the captured circuit, T-02 powered, recording stopped, and the session active.\n"+
                        "An authenticated endpoint would reject changes before padding; this lab deliberately omits that protection.";break;
                case OperationCipher.Caesar: clue="The operator uses one shift, 1–25. Turn the inner ring and check every word. Digits remain visible."; break;
                case OperationCipher.Atbash: clue="A mirrored alphabet was found on the operator's desk. Match A with Z, B with Y, and continue inward."; break;
                case OperationCipher.RailFence: clue="The damaged rail diagram has 3, 4 or 5 rows. It starts at the top, going down. Spaces were removed; digits remain in the zigzag."; break;
                case OperationCipher.Affine: clue="A=0 through Z=25. The calibration reads AB → "+Encrypt("AB")+". Solve for multiplier a and offset b, then test the message."; break;
                case OperationCipher.Substitution:
                    KnownText=Calibration;KnownCipher=Encrypt(Calibration);
                    clue="A maintenance pangram was sent using the same substitution alphabet. Match the letters to build your cipher-to-plain map.\nKNOWN: "+KnownText+"\nINTERCEPT: "+KnownCipher; break;
                case OperationCipher.Transposition: clue="The routing card has "+this.columns.Length+" columns, read once each. The final row may be short. Calibration: FIELDTEST1234 → "+Encrypt("FIELDTEST1234")+". Rearrange your board to match."; break;
                case OperationCipher.Vigenere:
                case OperationCipher.Playfair:
                    string candidates=string.Join(" / ",Keywords.Concat(new[]{this.keyword}).Distinct());
                    clue="The keyword is one of the words on this captured tree-code card:\n"+candidates+".\n"+
                        (kind==OperationCipher.Vigenere?"Keyword length: "+this.keyword.Length+". Only letters advance the repeating key.":"I and J share a cell. Read pairs, reversing row/column shifts or swapping rectangle columns. Digits are spelled out individually; keep X/Q fillers.");break;
                default:
                    string known=string.Concat(Enumerable.Repeat(Calibration,10));
                    KnownText=known;KnownCipher=Encrypt(known);
                    clue="FAULT REPORT: this circuit restarts the SAME pad at byte zero for calibration and orders. The known calibration covers 500+ bytes. Copy BOTH fields into the XOR instrument. A-Z and digits only; spaces are removed before XOR.\n\nKNOWN TEXT:\n"+known+"\n\nREFERENCE HEX:\n"+Encrypt(known);break;
            }
            Evidence=CipherCatalogue.Get(kind).Name+" / "+CipherCatalogue.Get(kind).Difficulty+"\n\n"+clue;
        }
        public PaddingOracle CreateOracle(string envelope)
        {
            if(Kind!=OperationCipher.Aes)throw new ArgumentException("This circuit does not use the vulnerable CBC endpoint.");
            return new PaddingOracle(envelope,block=>AesCipher.DecryptBlock(block,aesKey));
        }
        public bool Matches(string reading,string ciphertext)
        {
            // AES uses a fresh IV for every message; re-encrypting cannot compare ciphertexts.
            if(Kind==OperationCipher.Aes)
                return CipherText.Alphanumeric(reading)==CipherText.Alphanumeric(AesCipher.DecryptOracle(ciphertext,aesKey));
            return string.Equals(CipherText.Alphanumeric(Encrypt(reading)),CipherText.Alphanumeric(ciphertext),StringComparison.OrdinalIgnoreCase);
        }
        public string Encrypt(string text)
        {
            switch(Kind)
            {
                case OperationCipher.Caesar:return CaesarCipher.Transform(text,shift);
                case OperationCipher.Atbash:return AtbashCipher.Transform(text);
                case OperationCipher.RailFence:return RailFenceCipher.Transform(text,rails);
                case OperationCipher.Affine:return AffineCipher.Transform(text,a,b);
                case OperationCipher.Substitution:return SubstitutionCipher.Transform(text,map);
                case OperationCipher.Transposition:return ColumnarCipher.Transform(text,columns);
                case OperationCipher.Vigenere:return VigenereCipher.Transform(text,keyword);
                case OperationCipher.Playfair:return PlayfairCipher.Transform(text,keyword);
                case OperationCipher.Xor:return XorCipher.Transform(text,pad);
                case OperationCipher.Aes:return AesCipher.EncryptOracle(text,aesKey);
                default:throw new ArgumentOutOfRangeException();
            }
        }
    }
}
