using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace Codebreaker
{
    public enum ReadingVerdict { Unchecked, Incomplete, Incorrect, Verified, Archived, Missing }

    public sealed class ReadingAssessment
    {
        public ReadingVerdict Verdict;
        public bool IsOrder;
        public string Message;
        public bool Correct => Verdict == ReadingVerdict.Verified;
    }

    public sealed partial class MissionSimulation
    {
        // Verification is an explicit player action. It checks their complete
        // transcription and never proposes a key or supplies missing plaintext.
        public ReadingAssessment VerifyDecryption(int packetId, string reading)
        {
            var packet = Captured.FirstOrDefault(p => p.Id == packetId);
            if (packet == null) return Reading(ReadingVerdict.Missing, "Capture and select an intercept first.");
            if (packet.SessionNumber != SessionNumber || Outcome != MissionOutcome.Active)
                return Reading(ReadingVerdict.Archived, "Archived intercept. Select an order from mission " + SessionNumber + ".");
            if (string.IsNullOrWhiteSpace(reading) || reading.Contains("_"))
                return Reading(ReadingVerdict.Incomplete, "Reading incomplete. Fill the remaining blanks before checking.");
            // Check the complete reading without revealing an answer. Randomized
            // AES envelopes are authenticated and decrypted instead of re-encrypted.
            bool correct = MatchesCiphertext(reading,packet.Ciphertext);
            if(!correct && Regex.IsMatch(reading,@"^\s*KEY\s+\d{1,2}[:\s]+",RegexOptions.IgnoreCase))
            {
                string transcription=Regex.Replace(reading,@"^\s*KEY\s+\d{1,2}[:\s]+","",RegexOptions.IgnoreCase);
                correct=MatchesCiphertext(transcription,packet.Ciphertext);
            }
            if (!correct) return Reading(ReadingVerdict.Incorrect, "DECRYPTION INCORRECT. Recheck your trial settings, evidence and complete transcription.");
            bool order = IsCurrentOrder(packet);
            return new ReadingAssessment { Verdict = ReadingVerdict.Verified, IsOrder = order,
                Message = order ? "DECRYPTION VERIFIED. File and stamp the dispatch to complete this mission." :
                    "DECRYPTION VERIFIED. This is supporting traffic; you still need the current command order." };
        }

        public ReadingAssessment VerifyOrderReading(string reading)
        {
            var order = Captured.FirstOrDefault(IsCurrentOrder);
            if (order == null) return Reading(ReadingVerdict.Missing, "Awaiting a captured command order for mission " + SessionNumber + ".");
            var result=VerifyDecryption(order.Id, reading);
            if(result.Verdict==ReadingVerdict.Incorrect)
                result.Message="CURRENT COMMAND ORDER NOT VERIFIED. Check the reading and its source intercept.";
            return result;
        }

        public ReadingAssessment VerifyCapturedReading(string reading)
        {
            ReadingAssessment first=null;
            foreach(var packet in Captured.Where(p=>p.SessionNumber==SessionNumber))
            {
                var result=VerifyDecryption(packet.Id,reading);
                if(result.Correct)return result;
                if(first==null)first=result;
            }
            return first??Reading(ReadingVerdict.Missing,"Capture a current intercept before checking a reading.");
        }

        private static ReadingAssessment Reading(ReadingVerdict verdict, string message) =>
            new ReadingAssessment { Verdict = verdict, Message = message };
        private bool MatchesCiphertext(string reading,string ciphertext)
        {
            try { return puzzle.Matches(reading,ciphertext); }
            catch(ArgumentException) { return false; }
        }
    }
}
