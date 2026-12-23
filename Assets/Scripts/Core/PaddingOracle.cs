using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Codebreaker
{
    /// <summary>Endpoint-owned CBC intermediates. Only boolean padding results leave this class.</summary>
    public sealed class PaddingOracle
    {
        public const int QueryLimit=262144;
        private readonly Dictionary<string,byte[]> intermediates=new Dictionary<string,byte[]>();
        private readonly object gate=new object();
        public sealed class Observation
        {
            public int Number;
            public string Target, Previous;
            public bool Valid;
        }
        private readonly Queue<Observation> history=new Queue<Observation>();
        private int queries,pending,validCount;
        public int ValidCount { get { lock(gate)return validCount; } }
        public Observation[] History { get { lock(gate)return history.ToArray(); } }
        public int Queries => Volatile.Read(ref queries);
        public int TakePending() => Interlocked.Exchange(ref pending,0);
        public PaddingOracle(string envelope,Func<byte[],byte[]> decryptBlock)
        {
            foreach(var block in AesCipher.OracleBlocks(envelope).Skip(1))
                intermediates[AesCipher.Hex(block)]=decryptBlock(block);
        }
        public bool[] Query(string targetHex,string[] previousHex)
        {
            if(previousHex==null || previousHex.Length<1 || previousHex.Length>256)throw new ArgumentException("Send 1–256 forged previous blocks per query batch.");
            byte[] target=AesCipher.ParseHex(targetHex);
            if(target.Length!=16 || !intermediates.TryGetValue(AesCipher.Hex(target),out var intermediate))
                throw new ArgumentException("Target block is not in this captured intercept.");
            var previous=previousHex.Select(AesCipher.ParseHex).ToArray();
            if(previous.Any(b=>b.Length!=16))throw new ArgumentException("Every forged previous block must contain 16 bytes.");
            lock(gate)
            {
                if(queries+previous.Length>QueryLimit)throw new ArgumentException("Endpoint query budget exhausted for this intercept.");
                var results=new bool[previous.Length];
                for(int n=0;n<previous.Length;n++)
                {
                    results[n]=AesCipher.ValidPadding(previous[n].Select((b,i)=>(byte)(b^intermediate[i])).ToArray());
                    if(results[n])validCount++;
                    history.Enqueue(new Observation{Number=queries+n+1,Target=targetHex,Previous=AesCipher.Hex(previous[n]),Valid=results[n]});
                    if(history.Count>256)history.Dequeue();
                }
                Interlocked.Add(ref queries,previous.Length);Interlocked.Add(ref pending,previous.Length);
                return results;
            }
        }
    }
}
