using System;
using System.Collections.Generic;
using System.Linq;

namespace Codebreaker
{
    public enum DesktopApp { Desktop, Bash, Caesar, Vigenere, Scripts, Packets, Training }

    /// <summary>One explicit key test per dedicated computer session.</summary>
    public sealed class ComputerDesktop
    {
        public DesktopApp App { get; private set; }
        public CrackingJob Job { get; private set; }
        public bool Locked => Job != null;
        private readonly PowerBudget power;
        private readonly int computer;
        public ComputerDesktop(PowerBudget power, int computer)
        { this.power = power; this.computer = computer; }
        public bool Open(DesktopApp app)
        {
            if (Locked) return false;
            App = app;
            return true;
        }
        public bool Start(int packetId, string ciphertext) => Start(packetId, ciphertext, out _);
        public bool Start(int packetId, string ciphertext, out string reason) => Start(packetId, ciphertext, "", out reason);
        public bool Start(int packetId, string ciphertext, string trialKey, out string reason)
        {
            reason = "Choose a cipher tool and an intercept with letters.";
            if (Locked || (App != DesktopApp.Caesar && App != DesktopApp.Vigenere) || !CrackingJob.HasLetters(ciphertext)) return false;
            if (!CrackingJob.ValidKey(App, trialKey, out reason)) return false;
            if (!power.TryStart(computer, PowerActivity.Cracking, out reason)) return false;
            Job = new CrackingJob(App, packetId, ciphertext, trialKey);
            return true;
        }
        public void Advance(float seconds)
        {
            if (!power.Powered(computer)) { PowerOff(); return; }
            Job?.Advance(seconds);
            if (Job != null && Job.Complete) power.Stop(computer, PowerActivity.Cracking);
        }
        public void PowerOff()
        { power.Stop(computer, PowerActivity.Cracking); Job = null; App = DesktopApp.Desktop; }
    }

    public sealed class CrackingCandidate
    {
        public readonly string Key, Plaintext;
        public readonly double Score;
        public CrackingCandidate(string key, string plaintext, double score)
        { Key = key; Plaintext = plaintext; Score = score; }
    }

    /// <summary>Applies only the player's key; never discovers, scores or ranks keys.</summary>
    public sealed class CrackingJob
    {
        public readonly DesktopApp Method;
        public readonly int PacketId, TotalSteps = 1;
        public readonly string Ciphertext, TrialKey;
        public readonly List<CrackingCandidate> Candidates = new List<CrackingCandidate>();
        public int Steps { get; private set; }
        public bool Complete => Steps == TotalSteps;
        public float Progress => Math.Min(1, accumulated / 2);
        public string Activity => Complete ? "Chosen key applied. Assess your reading." : "Applying your key: " + TrialKey;
        private float accumulated;
        public static bool HasLetters(string text) => !string.IsNullOrEmpty(text) && text.Any(c => c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z');
        public static bool ValidKey(DesktopApp method, string trialKey, out string reason)
        {
            string key = (trialKey ?? "").Trim();
            reason = method == DesktopApp.Caesar ? "Enter the shift you analyzed (0–25)." : "Enter the keyword you analyzed (1–12 letters).";
            return method == DesktopApp.Caesar ? int.TryParse(key, out int shift) && shift >= 0 && shift <= 25 :
                method == DesktopApp.Vigenere && key.Length >= 1 && key.Length <= 12 && key.All(c => c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z');
        }
        public CrackingJob(DesktopApp method, int packetId, string ciphertext, string trialKey = "")
        {
            if (!ValidKey(method, trialKey, out var reason)) throw new ArgumentException(reason);
            if (!HasLetters(ciphertext)) throw new ArgumentException("The intercept has no letters to test.");
            Method = method; PacketId = packetId; Ciphertext = ciphertext; TrialKey = trialKey.Trim().ToUpperInvariant();
        }
        public void Advance(float seconds)
        {
            if (seconds <= 0 || float.IsNaN(seconds) || float.IsInfinity(seconds) || Complete) return;
            accumulated += seconds;
            if (accumulated < 2) return;
            string reading = Method == DesktopApp.Caesar ? CaesarCipher.Transform(Ciphertext, -int.Parse(TrialKey)) : VigenereCipher.Transform(Ciphertext, TrialKey, true);
            Candidates.Add(new CrackingCandidate(TrialKey, reading, 0)); Steps = 1;
        }
    }
}
