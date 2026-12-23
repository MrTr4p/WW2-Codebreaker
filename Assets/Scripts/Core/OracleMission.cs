using System;
using System.Collections.Generic;
using System.Linq;

namespace Codebreaker
{
    public sealed partial class MissionSimulation
    {
        private sealed class OracleCapture
        {
            public int Session;
            public RadioChannel Channel;
            public PaddingOracle Endpoint;
        }
        private readonly object oracleGate=new object();
        private readonly Dictionary<int,OracleCapture> oracleCaptures=new Dictionary<int,OracleCapture>();
        private void RegisterOracle(Transmission packet)
        {
            if(packet.Cipher!=OperationCipher.Aes)return;
            lock(oracleGate)oracleCaptures[packet.Id]=new OracleCapture{
                Session=packet.SessionNumber,Channel=packet.Channel,Endpoint=puzzle.CreateOracle(packet.Ciphertext)};
        }
        public bool[] QueryPadding(int packetId,int session,string target,string[] forgedPrevious)
        {
            lock(oracleGate)
            {
                if(!oracleCaptures.TryGetValue(packetId,out var capture) || capture.Session!=session || session!=SessionNumber)
                    throw new ArgumentException("Archived or missing intercept. Select a captured order from the current session.");
                if(Outcome!=MissionOutcome.Active || Paused || !Started || !Powered || !CableConnected ||
                    !RelayEstablished || TunedChannel!=capture.Channel || Listening)
                    throw new ArgumentException("Oracle offline: resume the session, power T-02, install the proxy on this circuit and stop recording.");
                return capture.Endpoint.Query(target,forgedPrevious);
            }
        }
        public string OracleRequest(string request)
        {
            try
            {
                var fields=(request??"").Trim().Split(' ');
                if(fields.Length!=4 || !int.TryParse(fields[0],out int packet) || !int.TryParse(fields[1],out int session))
                    throw new ArgumentException("Malformed oracle query.");
                return string.Concat(QueryPadding(packet,session,fields[2],fields[3].Split(',')).Select(valid=>valid?"1":"0"));
            }
            catch(ArgumentException ex){return "ERROR "+ex.Message;}
        }
        public int OracleQueries(int packetId)
        {
            lock(oracleGate)return oracleCaptures.TryGetValue(packetId,out var capture)?capture.Endpoint.Queries:0;
        }
        public PaddingOracle.Observation[] OracleHistory(int packetId)
        {
            lock(oracleGate)return oracleCaptures.TryGetValue(packetId,out var capture)?capture.Endpoint.History:new PaddingOracle.Observation[0];
        }
        public int OracleValidCount(int packetId)
        {
            lock(oracleGate)return oracleCaptures.TryGetValue(packetId,out var capture)?capture.Endpoint.ValidCount:0;
        }
        public void SpendOracleTime()
        {
            if(Paused)return;
            int pending=0;
            lock(oracleGate)
                foreach(var capture in oracleCaptures.Values)
                {
                    int count=capture.Endpoint.TakePending();
                    if(capture.Session==SessionNumber)pending+=count;
                }
            if(pending>0 && Outcome==MissionOutcome.Active)Advance(Math.Min(pending/512f,SessionEndsAt-Elapsed));
        }
    }
}
