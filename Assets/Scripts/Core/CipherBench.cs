using System;
using System.Linq;
using System.Text;

namespace Codebreaker
{
    public sealed class BenchTool
    {
        public readonly string Id, Name, Purpose;
        public BenchTool(string id,string name,string purpose) { Id=id;Name=name;Purpose=purpose; }
    }

    /// <summary>Reusable analysis instruments, independent of the mission's cipher catalogue.</summary>
    public static class CipherBenchTools
    {
        public static readonly BenchTool[] All =
        {
            new BenchTool("wheel","Caesar / rotary dial","Outer alphabet stays fixed. Drag the inner ring, scroll, or use the arrow keys to test a shift. Your shift and net steps are saved with this intercept."),
            new BenchTool("atbash","Atbash / mirror","Match each intercepted letter with its mirror in the reversed alphabet. A ↔ Z, B ↔ Y. Digits and spaces stay in place."),
            new BenchTool("alphabets","Alphabet strips","Read the top letter as the bottom letter. Rotate to try a Caesar shift, or type individual replacements for substitution."),
            new BenchTool("periods","Repeating-key grid","Period means keyword length. Try a length, then click a column: letters in that column share one shift in a repeating-key cipher."),
            new BenchTool("columns","Rearrange columns","Width means the number of columns. Enter the order they were read, or click two headings to swap. Inspect the rebuilt message on the right."),
            new BenchTool("rails","Rail Fence / zigzag","Choose a rail count. Refill each row of the zigzag, then follow its path to read the message. A-Z and digits each occupy one cell."),
            new BenchTool("affine","Affine / two settings","With A=0 to Z=25, encryption is (a × letter + b) mod 26. Choose a valid multiplier and offset using your calibration pairs."),
            new BenchTool("playfair","Playfair / pair square","Enter a keyword to construct your square. Click a pair to trace decryption: left in a row, up in a column, opposite corners in a rectangle."),
            new BenchTool("xor","XOR / compare bytes","Use the known calibration and its intercepted bytes to recover the reused pad. Both messages must start at byte zero of that same pad."),
            new BenchTool("aes","AES / padding oracle","Change the previous CBC block and test a plaintext-byte guess. The enemy reveals padding validity only. Recover bytes right to left, or complete the Python attack formula."),
        };
    }

    [Serializable] public sealed class CipherBenchState
    {
        public string tool="wheel", alphabet="ABCDEFGHIJKLMNOPQRSTUVWXYZ", order="1 2 3 4";
        public OracleWorkbench oracle=new OracleWorkbench();
        public string keyword="", playfairKeyword="", xorReference="", xorKnown="";
        public int wheelSteps, rails=3, multiplier=5, offset, pair;
        public int WheelShift => CipherText.Mod(wheelSteps);
        public void TurnWheel(int delta) { wheelSteps+=delta; }
        public int period=3,width=4,column,page;
        public const string Alphabet="ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        public int? TrialShift
        {
            get
            {
                if(alphabet==null || alphabet.Length!=26)return null;
                int shift=(26-(alphabet[0]-'A'))%26;
                for(int i=0;i<26;i++)
                    if(alphabet[i]!=Alphabet[(i-shift+26)%26])return null;
                return shift;
            }
        }

        public void Rotate(int distance)
        {
            if(alphabet.Length!=26)return;
            distance=((distance%26)+26)%26;
            alphabet=alphabet.Substring(distance)+alphabet.Substring(0,distance);
        }
        public bool TryMapping(string ciphertext,out string reading,out string reason)
        {
            reading="";reason="Use 26 letters or pencil blanks. Each replacement letter can appear once.";
            string map=(alphabet??"").ToUpperInvariant();
            if(map.Length!=26 || map.Any(c=>c!='_' && (c<'A'||c>'Z')) ||
                map.Where(c=>c!='_').Distinct().Count()!=map.Count(c=>c!='_'))return false;
            var output=new StringBuilder();
            foreach(char c in (ciphertext??"").ToUpperInvariant())output.Append(c>='A'&&c<='Z'?map[c-'A']:c);
            reading=output.ToString();reason=map.Contains('_')?"Pencil blanks are unassigned letters. Complete the mapping before filing a reading.":"Your chosen alphabet only. Judge the whole reading.";
            return true;
        }
        public string Letters(string text) => new string((text??"").ToUpperInvariant().Where(c=>c>='A'&&c<='Z').ToArray());
        public string ColumnSample(string text) => new string(Letters(text).Where((c,i)=>i%Math.Max(1,period)==column).ToArray());
        public void SetWidth(int value)
        {
            width=Math.Max(2,Math.Min(12,value));
            order=string.Join(" ",Enumerable.Range(1,width));page=0;
        }
        public bool Swap(int first,int second)
        {
            if(!PaperAttempt.TryOrder(order,width,out var values) || first<0 || second<0 || first>=width || second>=width)return false;
            int firstStrip=Array.IndexOf(values,first),secondStrip=Array.IndexOf(values,second);
            int saved=values[firstStrip];values[firstStrip]=values[secondStrip];values[secondStrip]=saved;
            order=string.Join(" ",values.Select(v=>v+1));return true;
        }
        public bool TryColumns(string ciphertext,out string reading,out string reason)
        {
            reading="";reason="Write each column number once, for example 3 1 4 2 for a width of four.";
            if(!PaperAttempt.TryOrder(order,width,out var values))return false;
            reading=ColumnarCipher.Transform(ciphertext,values,true);
            reason="Your trial arrangement. Digits occupy cells; an uneven final row has no padding.";
            return true;
        }
        public bool TryReading(string ciphertext,out string reading,out string reason)
        {
            reading="";reason="Your trial only. Check the complete order before dispatch.";
            try
            {
                switch(tool)
                {
                    case "aes":
                        oracle.Prepare(ciphertext);
                        reading=oracle.reading;
                        reason=string.IsNullOrEmpty(reading)?"Recover all blocks, or import your Python attack result. No key is supplied.":"Recovered through chosen-ciphertext probes. Verify the complete order on paper.";
                        return !string.IsNullOrEmpty(reading);
                    case "wheel":reading=CaesarCipher.Transform(ciphertext??"",-WheelShift);break;
                    case "atbash":reading=AtbashCipher.Transform(ciphertext);break;
                    case "alphabets":return TryMapping(ciphertext,out reading,out reason);
                    case "columns":return TryColumns(ciphertext,out reading,out reason);
                    case "rails":reading=RailFenceCipher.Transform(ciphertext,rails,true);break;
                    case "affine":reading=AffineCipher.Transform(ciphertext,multiplier,offset,true);break;
                    case "periods":reading=VigenereCipher.Transform(ciphertext??"",keyword,true);break;
                    case "playfair":reading=PlayfairCipher.Transform(ciphertext,playfairKeyword,true);reason="Keep X/Q fillers and I for J. Times are spelled digit by digit. The dispatch accepts this prepared reading.";break;
                    case "xor":reading=XorCipher.Transform(ciphertext,XorCipher.RecoverPad(xorReference,xorKnown),true);break;
                    default:reason="Choose an instrument.";return false;
                }
                return true;
            }
            catch(ArgumentException ex){reason=ex.Message;return false;}
        }
    }
}
