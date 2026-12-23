using System;
using System.Linq;
using System.Text;

namespace Codebreaker
{
    [Serializable] public sealed class OracleWorkbench
    {
        public int block=1;
        public string guess="00", recovered="", source="", response="No probe sent.", reading="";
        public bool valid;
        // Bind confirmation to the exact tested experiment, even across serialized drafts.
        public string testedProbe="", testedTarget="", testedGuess="";
        public int testedPosition=-1;

        public void Prepare(string envelope)
        {
            var blocks=AesCipher.OracleBlocks(envelope);
            if(source!=envelope)
            {source=envelope;recovered=new string('_',(blocks.Length-1)*32);reading="";block=1;valid=false;response="No probe sent.";}
            block=Math.Max(1,Math.Min(block,blocks.Length-1));
        }
        public int Position
        {
            get { for(int p=15;p>=0;p--)if(recovered[(block-1)*32+p*2]=='_')return p;return -1; }
        }
        public byte Guess()
        {
            byte[] bytes=AesCipher.ParseHex(guess);
            if(bytes.Length!=1)throw new ArgumentException("Enter one plaintext-byte guess: 00 through ff.");
            return bytes[0];
        }
        public byte[] Probe()
        {
            int position=Position;
            if(position<0)throw new ArgumentException("This block is complete. Choose another block.");
            byte[] previous=(byte[])AesCipher.OracleBlocks(source)[block-1].Clone();
            int padding=16-position;
            for(int p=position+1;p<16;p++)previous[p]^=(byte)(Convert.ToByte(recovered.Substring((block-1)*32+p*2,2),16)^padding);
            previous[position]^=(byte)(Guess()^padding);
            return previous;
        }
        public void Test(Func<string,string[],bool[]> query)
        {
            valid=false;
            bool answer=query(AesCipher.Hex(AesCipher.OracleBlocks(source)[block]),new[]{AesCipher.Hex(Probe())})[0];
            testedProbe=AesCipher.Hex(Probe());testedTarget=AesCipher.Hex(AesCipher.OracleBlocks(source)[block]);
            testedGuess=guess;testedPosition=Position;
            valid=answer;response=answer?"VALID PADDING / confirm before keeping this guess.":"INVALID PADDING / reject this guess.";
        }
        public void Keep(Func<string,string[],bool[]> query)
        {
            if(!valid)throw new ArgumentException("Test this guess and obtain valid padding first.");
            var changed=Probe();int position=Position;
            string target=AesCipher.Hex(AesCipher.OracleBlocks(source)[block]);
            if(testedProbe!=AesCipher.Hex(changed) || testedTarget!=target || testedGuess!=guess || testedPosition!=position)
            {valid=false;throw new ArgumentException("The experiment changed. Test this exact guess again before confirming.");}
            // Flip the byte before the forced suffix: genuine desired padding survives.
            if(position>0)
            {
                changed[position-1]^=1;
                if(!query(AesCipher.Hex(AesCipher.OracleBlocks(source)[block]),new[]{AesCipher.Hex(changed)})[0])
                {valid=false;response="FALSE POSITIVE / longer padding was disrupted. Reject this guess.";return;}
            }
            else if(!query(target,new[]{AesCipher.Hex(changed)})[0])
            {valid=false;response="Confirmation failed. Test again.";return;}
            int index=(block-1)*32+position*2;
            recovered=recovered.Substring(0,index)+Guess().ToString("x2")+recovered.Substring(index+2);
            valid=false;response="Byte confirmed. Increase padding and work one position left.";
            if(!recovered.Contains('_'))reading=CompleteReading();
        }
        public string CompleteReading()
        {
            if(recovered.Contains('_'))throw new ArgumentException("Recover every byte of every block first.");
            var padded=AesCipher.ParseHex(recovered);
            if(!AesCipher.ValidPadding(padded))throw new ArgumentException("Recovered bytes do not have valid final padding.");
            return new UTF8Encoding(false,true).GetString(padded,0,padded.Length-padded[padded.Length-1]);
        }
        public string BlockDisplay() => string.Join(" ",Enumerable.Range(0,16).Select(p=>recovered.Substring((block-1)*32+p*2,2)));
    }
}
