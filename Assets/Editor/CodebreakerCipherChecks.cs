using System;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Codebreaker.Editor
{
    public static class CodebreakerCipherChecks
    {
        private static void Check(bool condition,string message)
        { if(!condition)throw new InvalidOperationException("Cipher check failed: "+message); }
        private static void AesChecks()
        {
            var key=AesCipher.ParseKey("000102030405060708090a0b0c0d0e0f");
            // Published AES-128 primitive test, independent of message padding/mode.
            using(var aes=System.Security.Cryptography.Aes.Create())
            {
                aes.Key=key;aes.Mode=System.Security.Cryptography.CipherMode.ECB;aes.Padding=System.Security.Cryptography.PaddingMode.None;
                using(var encrypt=aes.CreateEncryptor())
                    Check(AesCipher.Hex(encrypt.TransformFinalBlock(AesCipher.ParseHex("00112233445566778899aabbccddeeff"),0,16))==
                        "69c4e0d86a7b0430d8cdb78070b4c55a","AES NIST block vector");
            }
            foreach(string message in new[]{"","A","ATTACK AT DAWN!!",MissionSimulation.OrderText,"Unicode: مرحبا"})
            {
                string envelope=AesCipher.Encrypt(message,key);
                Check(AesCipher.Decrypt(envelope,AesCipher.Hex(key))==message,"AES authenticated round trip");
                Check(envelope!=AesCipher.Encrypt(message,key),"AES messages receive fresh random IVs");
                foreach(int field in new[]{1,2,3})
                {
                    var parts=envelope.Split(':');parts[field]=(parts[field][0]=='0'?"1":"0")+parts[field].Substring(1);
                    bool rejected=false;try{AesCipher.Decrypt(string.Join(":",parts),AesCipher.Hex(key));}catch(ArgumentException){rejected=true;}
                    Check(rejected,"AES rejects tampered envelope field "+field);
                }
                bool wrong=false;try{AesCipher.Decrypt(envelope,new string('0',32));}catch(ArgumentException){wrong=true;}
                Check(wrong,"AES rejects wrong key before decryption");
            }
            foreach(string invalid in new[]{"","abc","not a key",new string('a',30),new string('g',32)})
            {bool rejected=false;try{AesCipher.ParseKey(invalid);}catch(ArgumentException){rejected=true;}Check(rejected,"AES rejects malformed key");}
            var first=new CipherPuzzle(OperationCipher.Aes,101);var next=new CipherPuzzle(OperationCipher.Aes,102);
            Check(!first.Evidence.Contains("FRAGMENT") && !first.Evidence.Contains("FINGERPRINT"),"AES evidence contains attack instructions, not key material");
            for(int padding=1;padding<=16;padding++)
            {
                string sample=new string('X',16-padding);
                string envelope=AesCipher.EncryptOracle(sample,key);
                var endpoint=new PaddingOracle(envelope,block=>AesCipher.DecryptBlock(block,key));
                var work=new OracleWorkbench();work.Prepare(envelope);
                Solve(work,(target,previous)=>endpoint.Query(target,previous));
                Check(work.reading==sample,"Padding oracle recovers every PKCS#7 ending: "+padding);
            }
        }
        private static void Solve(OracleWorkbench work,Func<string,string[],bool[]> query)
        {
            int count=AesCipher.OracleBlocks(work.source).Length-1;
            for(int block=1;block<=count;block++)
            {
                work.block=block;
                while(work.Position>=0)
                {
                    int position=work.Position;
                    for(int guess=0;guess<256;guess++)
                    {
                        work.guess=guess.ToString("x2");work.Test(query);
                        if(work.valid)work.Keep(query);
                        if(work.Position!=position)break;
                    }
                    Check(work.Position!=position,"Oracle discloses one confirmed byte");
                }
            }
        }
        public static void Run()
        {
            Check(CipherCatalogue.All.Length==10 && CipherCatalogue.All.Count(d=>d.Difficulty==CipherDifficulty.Easy)==2 &&
                CipherCatalogue.All.Count(d=>d.Difficulty==CipherDifficulty.Medium)==5 && CipherCatalogue.All.Count(d=>d.Difficulty==CipherDifficulty.Hard)==3,"2 / 5 / 3 distribution");
            Check(!CipherCatalogue.TryParse("rot13",out _) && !CipherCatalogue.TryParse("ecdsa",out _),
                "Retired operations cannot be selected by ID");
            Check(CipherCatalogue.All.Select(d=>d.Tool).OrderBy(id=>id).SequenceEqual(CipherBenchTools.All.Select(t=>t.Id).OrderBy(id=>id)),
                "Every operation has one matching bench instrument");
            Check(AtbashCipher.Transform("Abc XYZ 123!")=="Zyx CBA 123!","Atbash independent vector");
            Check(RailFenceCipher.Transform("WE ARE DISCOVERED FLEE AT ONCE",3)=="WECRLTEERDSOEEFEAOCAIVDEN","Rail Fence published vector");
            Check(AffineCipher.Transform("AFFINECIPHER",5,8)=="IHHWVCSWFRCP","Affine independent vector");
            Check(PlayfairCipher.Transform("INSTRUMENTS","MONARCHY")=="GATLMZCLRQXA","Playfair independent vector");
            Check(XorCipher.Transform("ABC",new byte[]{1,2,3})=="40 40 40","XOR byte vector");
            foreach(int a in AffineCipher.Multipliers)
                for(int b=0;b<26;b++)Check(AffineCipher.Transform(AffineCipher.Transform("Abc xyz 0600",a,b),a,b,true)=="Abc xyz 0600","Affine inverse "+a+"/"+b);
            const string symbols="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            for(int rails=2;rails<=8;rails++)
                for(int length=0;length<=symbols.Length;length++)
                {string sample=symbols.Substring(0,length);Check(RailFenceCipher.Transform(RailFenceCipher.Transform(sample,rails),rails,true)==sample,"Uneven rails "+rails+"/"+length);}
            foreach(string sample in new[]{"","X","XX","XXX","JIGGLE AT 0600","BALLOON","ATTACK AT 2359","XQXQ"})
            {
                string prepared=PlayfairCipher.Prepare(sample),cipher=PlayfairCipher.Transform(sample,"MONARCHY");
                Check(PlayfairCipher.Transform(cipher,"MONARCHY",true)==prepared,"Playfair preparation "+sample);
                Check(PlayfairCipher.Prepare(prepared)==prepared,"Playfair prepared transcript is stable "+sample);
            }
            bool rejected=false;try{AffineCipher.Transform("A",2,3);}catch(ArgumentException){rejected=true;}Check(rejected,"Noninvertible affine multiplier rejected");
            rejected=false;try{XorCipher.Transform("ABC",new byte[]{1});}catch(ArgumentException){rejected=true;}Check(rejected,"Short pad rejected");
            AesChecks();
            CodebreakerOracleChecks.Run();
            var wheel=new CipherBenchState();wheel.TurnWheel(33);wheel.TurnWheel(-26);
            Check(wheel.WheelShift==7 && wheel.wheelSteps==7,"Wheel direction and wrapping");wheel.TurnWheel(-10);
            Check(wheel.WheelShift==23 && wheel.wheelSteps==-3,"Wheel counts reverse movement");
            var restored=JsonUtility.FromJson<CipherBenchState>(JsonUtility.ToJson(wheel));
            Check(restored.WheelShift==23 && restored.wheelSteps==-3,"Wheel persistence");

            foreach(var definition in CipherCatalogue.All)
            {
                var mission=new MissionSimulation(cipher:definition.Kind,randomSeed:731);
                mission.PlaceComputer();mission.ConnectCable();
                mission.SetEndpointTrust("falcon",true);mission.SetEndpointTrust("wolf",true);mission.EstablishRelay();mission.Advance(3);
                var packet=mission.Captured.First();
                Check(packet.Cipher==definition.Kind && packet.Evidence==mission.CipherEvidence,"Capture retains its method and evidence: "+definition.Id);
                Check(mission.VerifyDecryption(packet.Id,MissionSimulation.OrderText).Correct,"Original reading verified: "+definition.Id);
                Check(!mission.VerifyDecryption(packet.Id,"ATTACK ALDER BRIDGE").Correct,"Incomplete meaning rejected: "+definition.Id);
                var bench=new CipherBenchState{tool=definition.Tool};
                switch(definition.Kind)
                {
                    case OperationCipher.Aes:
                        mission.SetListening(false);bench.oracle.Prepare(packet.Ciphertext);
                        Solve(bench.oracle,(target,previous)=>mission.QueryPadding(packet.Id,packet.SessionNumber,target,previous));
                        Check(mission.OracleQueries(packet.Id)>16,"Recovering AES requires actual endpoint probes");
                        mission.SpendOracleTime();break;
                    case OperationCipher.Caesar:bench.TurnWheel(7);break;
                    case OperationCipher.RailFence:
                        bench.rails=Enumerable.Range(3,3).First(r=>RailFenceCipher.Transform(packet.Ciphertext,r,true)==CipherText.Alphanumeric(MissionSimulation.OrderText));break;
                    case OperationCipher.Affine:
                        var calibration=Regex.Match(packet.Evidence,@"AB → ([A-Z]{2})").Groups[1].Value;
                        bench.offset=calibration[0]-'A';bench.multiplier=CipherText.Mod(calibration[1]-calibration[0]);break;
                    case OperationCipher.Substitution:
                        var map=Enumerable.Repeat('_',26).ToArray();
                        for(int i=0;i<packet.KnownText.Length;i++)
                            if(packet.KnownText[i]>='A'&&packet.KnownText[i]<='Z')map[packet.KnownCipher[i]-'A']=packet.KnownText[i];
                        bench.alphabet=new string(map);Check(!bench.alphabet.Contains('_'),"Public substitution pangram covers entire map");break;
                    case OperationCipher.Transposition:bench.order="3 1 4 2";break;
                    case OperationCipher.Vigenere:bench.keyword="OAK";break;
                    case OperationCipher.Playfair:bench.playfairKeyword="OAK";break;
                    case OperationCipher.Xor:bench.xorKnown=packet.KnownText;bench.xorReference=packet.KnownCipher;break;
                }
                Check(bench.TryReading(packet.Ciphertext,out var reading,out var reason),"Instrument produces a reading: "+definition.Id+" / "+reason);
                Check(mission.VerifyDecryption(packet.Id,reading).Correct,"Instrument's actual output is accepted: "+definition.Id);
                var report=new IntelligenceReport{Plaintext=reading,Target=MissionSimulation.TargetName,EnemyAction="Attack",Time=mission.SessionTime,Recommendation="Reinforce"};
                Check(mission.AssessReport(report).Accepted,"Instrument reading reaches dispatch: "+definition.Id);
                var saved=JsonUtility.FromJson<CipherBenchState>(JsonUtility.ToJson(bench));
                Check(saved.TryReading(packet.Ciphertext,out var again,out _) && again==reading,"Instrument survives serialization: "+definition.Id);
                Check(mission.Submit(report).Accepted && mission.SessionNumber==2,"Mission resolves: "+definition.Id);
                Check(mission.VerifyDecryption(packet.Id,reading).Verdict==ReadingVerdict.Archived,"Old evidence rejected: "+definition.Id);
                if(definition.Kind==OperationCipher.Aes)
                {
                    bool stale=false;try{mission.QueryPadding(packet.Id,packet.SessionNumber,AesCipher.Hex(AesCipher.OracleBlocks(packet.Ciphertext)[1]),new[]{new string('0',32)});}catch(ArgumentException){stale=true;}
                    Check(stale,"Archived oracle cannot be queried after session transition");
                }
            }
            var mixed=new MissionSimulation(rotateCiphers:true);mixed.PlaceComputer();mixed.ConnectCable();mixed.SetEndpointTrust("falcon",true);mixed.SetEndpointTrust("wolf",true);mixed.EstablishRelay();
            foreach(var definition in CipherCatalogue.All)
            { Check(mixed.CurrentCipher==definition.Kind,"Mixed campaign reaches "+definition.Id);mixed.Advance(mixed.SessionDuration); }
            Debug.Log("CODEBREAKER_TEN_CIPHERS_OK: vectors, inverses, evidence solvability, all instruments, serialization, dispatch, archives and campaign rotation.");
        }
    }
}
