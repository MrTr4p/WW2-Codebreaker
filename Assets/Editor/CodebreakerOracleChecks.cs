using System;
using System.Linq;
using UnityEngine;

namespace Codebreaker.Editor
{
    public static class CodebreakerOracleChecks
    {
        private static int checks;
        private static void Require(bool value,string name)
        {checks++;if(!value)throw new InvalidOperationException("Oracle check failed: "+name);}
        private static void Reject(Action action,string name)
        {bool rejected=false;try{action();}catch(ArgumentException){rejected=true;}Require(rejected,name);}
        public static void Run()
        {
            checks=0;
            var key=AesCipher.ParseKey("2b7e151628aed2a6abf7158809cf4f3c");
            var iv=AesCipher.ParseHex("000102030405060708090a0b0c0d0e0f");
            var intermediate=AesCipher.DecryptBlock(AesCipher.ParseHex("7649abac8119b246cee98e9b12e9197d"),key);
            Require(AesCipher.Hex(intermediate.Select((b,i)=>(byte)(b^iv[i])).ToArray())=="6bc1bee22e409f96e93d7e117393172a","NIST SP800-38A CBC vector");
            string envelope=AesCipher.EncryptOracle(new string('X',14),key);
            var endpoint=new PaddingOracle(envelope,b=>AesCipher.DecryptBlock(b,key));
            var work=new OracleWorkbench();work.Prepare(envelope);
            work.guess="01";work.Test(endpoint.Query);
            Require(work.valid,"Unmodified block ending 02 02 creates a valid but incorrect 01 guess");
            work.Keep(endpoint.Query);
            Require(!work.valid && work.Position==15 && work.response.Contains("FALSE POSITIVE"),"Confirmation rejects accidental longer padding");
            work.guess="02";work.Test(endpoint.Query);Require(work.valid,"True last byte tests valid");
            work.guess="03";Reject(()=>work.Keep(endpoint.Query),"Changed guess cannot reuse a valid response");
            work.guess="02";work.Test(endpoint.Query);work.Keep(endpoint.Query);
            Require(work.Position==14 && work.BlockDisplay().EndsWith("02"),"Genuine candidate survives confirmation");
            var saved=JsonUtility.FromJson<OracleWorkbench>(JsonUtility.ToJson(work));
            Require(saved.Position==14 && saved.BlockDisplay()==work.BlockDisplay(),"Confirmed bytes survive reopening");
            var blocks=AesCipher.OracleBlocks(envelope);string target=AesCipher.Hex(blocks[1]),previous=AesCipher.Hex(blocks[0]);
            int before=endpoint.Queries;
            Reject(()=>endpoint.Query("00",new[]{previous}),"Unknown targets rejected");
            Reject(()=>endpoint.Query(target,new[]{"00"}),"Short previous blocks rejected");
            Reject(()=>endpoint.Query(target,new string[0]),"Empty batches rejected");
            Reject(()=>endpoint.Query(target,Enumerable.Repeat(previous,257).ToArray()),"Oversized batches rejected");
            Reject(()=>AesCipher.OracleBlocks("CBC1:gg:00"),"Malformed envelope rejected");
            Require(endpoint.Queries==before,"Malformed requests do not consume probe budget");
            var batch=Enumerable.Repeat(previous,256).ToArray();
            while(endpoint.Queries+256<=PaddingOracle.QueryLimit)endpoint.Query(target,batch);
            endpoint.Query(target,Enumerable.Repeat(previous,PaddingOracle.QueryLimit-endpoint.Queries).ToArray());
            Reject(()=>endpoint.Query(target,new[]{previous}),"Probe budget enforced");
            Require(endpoint.History.Length==256 && endpoint.History.Last().Number==PaddingOracle.QueryLimit,"Bounded history preserves latest numbered observations");
            Require(endpoint.ValidCount>0 && endpoint.History.All(h=>h.Previous.Length==32 && h.Target.Length==32),"History contains only public probe data and booleans");
            var mission=new MissionSimulation(cipher:OperationCipher.Aes);
            mission.PlaceComputer();mission.ConnectCable();mission.SetEndpointTrust("falcon",true);mission.SetEndpointTrust("wolf",true);mission.EstablishRelay();mission.Advance(3);
            var packet=mission.Captured[0];var packetBlocks=AesCipher.OracleBlocks(packet.Ciphertext);
            Action query=()=>mission.QueryPadding(packet.Id,packet.SessionNumber,AesCipher.Hex(packetBlocks[1]),new[]{AesCipher.Hex(packetBlocks[0])});
            Reject(query,"Recording prevents oracle probes");mission.SetListening(false);
            mission.Paused=true;Reject(query,"Paused session prevents probes");mission.Paused=false;
            mission.RemoveRelay();Reject(query,"Removed proxy prevents probes");mission.EstablishRelay();mission.SetListening(false);
            mission.SetEndpointTrust("falcon",false);Reject(query,"Revoked trust prevents probes");
            mission.SetEndpointTrust("falcon",true);mission.EstablishRelay();mission.SetListening(false);
            float elapsed=mission.Elapsed;
            for(int i=0;i<2;i++)mission.QueryPadding(packet.Id,packet.SessionNumber,AesCipher.Hex(packetBlocks[1]),Enumerable.Repeat(AesCipher.Hex(packetBlocks[0]),256).ToArray());
            mission.SpendOracleTime();Require(Math.Abs(mission.Elapsed-elapsed-1)<.001f,"512 probes cost one mission second");
            mission.SpendOracleTime();Require(Math.Abs(mission.Elapsed-elapsed-1)<.001f,"Probe time is never charged twice");
            Require(mission.OracleHistory(packet.Id).Length==256 && mission.OracleQueries(packet.Id)==512 && mission.OracleValidCount(packet.Id)==0,"Mission shares actual endpoint history");
            mission.Advance(mission.SessionEndsAt-mission.Elapsed-.25f);
            for(int i=0;i<2;i++)mission.QueryPadding(packet.Id,packet.SessionNumber,AesCipher.Hex(packetBlocks[1]),Enumerable.Repeat(AesCipher.Hex(packetBlocks[0]),256).ToArray());
            mission.SpendOracleTime();
            Require(mission.SessionNumber==2 && mission.Elapsed==mission.SessionStartedAt,"Late probe costs expire only their own session");
            Reject(query,"New session rejects archived endpoint");
            var fresh=new OracleWorkbench();fresh.Prepare(envelope);fresh.guess="02";fresh.Test(new PaddingOracle(envelope,b=>AesCipher.DecryptBlock(b,key)).Query);
            fresh.Prepare(AesCipher.EncryptOracle("different session",key));
            Require(!fresh.valid && fresh.Position==15 && fresh.reading=="" && fresh.recovered.All(c=>c=='_'),"New envelope clears guesses and confirmation");
            Debug.Log("CODEBREAKER_ORACLE_OK: "+checks+" checks; CBC vector, false positives, stale confirmations, budgets, history, endpoint gating and time accounting.");
        }
    }
}
