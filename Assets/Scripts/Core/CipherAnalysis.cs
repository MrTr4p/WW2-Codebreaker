using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Codebreaker
{
    public enum CipherVerdict { Unexamined, Possible, RuledOut }

    public sealed class CipherReference
    {
        public readonly string Id, Name, Family, Mechanism, Example, LookFor, Test, Against, Caution;
        public CipherReference(string id, string name, string family, string mechanism, string example,
            string lookFor, string test, string against, string caution)
        {
            Id=id; Name=name; Family=family; Mechanism=mechanism; Example=example;
            LookFor=lookFor; Test=test; Against=against; Caution=caution;
        }
    }

    /// <summary>Reference knowledge only. No mission keys or plaintext enter this catalogue.</summary>
    public static class CipherHandbook
    {
        public static readonly CipherReference[] Methods = CipherCatalogue.All.Select(d => d.Reference).ToArray();
    }

    /// <summary>Measurements from captured text, never a classifier or automatic solution.</summary>
    public sealed class CipherEvidence
    {
        public readonly string Letters;
        public readonly int[] Counts = new int[26];
        public readonly int Digits, Spaces;
        public readonly double Coincidence;
        public readonly string RepeatedGroups;
        public readonly double[] PeriodCoincidence = new double[9];
        public CipherEvidence(string text)
        {
            text=text??"";
            var letters=new StringBuilder();
            foreach(char raw in text)
            {
                char c=char.ToUpperInvariant(raw);
                if(c>='A'&&c<='Z'){ Counts[c-'A']++; letters.Append(c); }
                if(raw>='0'&&raw<='9')Digits++;
                if(char.IsWhiteSpace(raw))Spaces++;
            }
            Letters=letters.ToString();
            Coincidence=Index(Counts);
            for(int period=2;period<=8;period++)
            {
                double sum=0; int usable=0;
                for(int column=0;column<period;column++)
                {
                    var counts=new int[26];
                    for(int p=column;p<Letters.Length;p+=period)counts[Letters[p]-'A']++;
                    if(counts.Sum()<2)continue;
                    sum+=Index(counts); usable++;
                }
                PeriodCoincidence[period]=usable==0?0:sum/usable;
            }
            var groups=new Dictionary<string,List<int>>();
            for(int i=0;i+2<Letters.Length;i++)
            {
                string group=Letters.Substring(i,3);
                if(!groups.TryGetValue(group,out var positions))groups[group]=positions=new List<int>();
                positions.Add(i);
            }
            RepeatedGroups=string.Join("   /   ",groups.Where(g=>g.Value.Count>1)
                .OrderByDescending(g=>g.Value.Count).ThenBy(g=>g.Key,StringComparer.Ordinal).Take(3)
                .Select(g=>g.Key+" ×"+g.Value.Count+"  gap "+(g.Value[1]-g.Value[0])));
            if(RepeatedGroups.Length==0)RepeatedGroups="No repeated three-letter groups in this sample.";
        }
        private static double Index(int[] counts)
        {
            double n=counts.Sum();
            return n<2?0:counts.Sum(c=>(double)c*(c-1))/(n*(n-1));
        }
    }

    [Serializable] public sealed class CipherCaseNote
    {
        public int packetId;
        public string methodId, reason="";
        public CipherVerdict verdict;
    }
    [Serializable] public sealed class CipherNotebook
    {
        public List<CipherCaseNote> entries=new List<CipherCaseNote>();
        public List<PaperWorksheet> worksheets=new List<PaperWorksheet>();
        public PaperWorksheet Worksheet(int packetId)
        {
            if(worksheets==null)worksheets=new List<PaperWorksheet>();
            var sheet=worksheets.Find(s=>s.packetId==packetId);
            if(sheet==null){sheet=new PaperWorksheet{packetId=packetId};worksheets.Add(sheet);}
            return sheet;
        }
        public CipherCaseNote Entry(int packetId,string methodId)
        {
            var entry=entries.Find(e=>e.packetId==packetId&&e.methodId==methodId);
            if(entry!=null)return entry;
            entry=new CipherCaseNote{packetId=packetId,methodId=methodId};entries.Add(entry);return entry;
        }
        public CipherVerdict Verdict(int packetId,string methodId) =>
            entries.Find(e=>e.packetId==packetId&&e.methodId==methodId)?.verdict??CipherVerdict.Unexamined;
    }
}
