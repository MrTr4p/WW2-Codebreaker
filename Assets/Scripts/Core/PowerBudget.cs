using System;
using System.Collections.Generic;

namespace Codebreaker
{
    [Flags]
    public enum PowerActivity { None = 0, Listening = 1, Relay = 2, Cracking = 4, Shell = 8 }

    /// <summary>Shared instantaneous load, not a battery. Changes are admitted atomically.</summary>
    public sealed class PowerBudget
    {
        public const int Capacity = 10, ComputerCost = 1, ListeningCost = 7,
            CrackingCost = 5, ShellCost = 5, RelayCost = 1;
        private readonly bool[] powered = new bool[EquipmentLayout.ComputerCount];
        private readonly PowerActivity[] activities = new PowerActivity[EquipmentLayout.ComputerCount];
        public int Used
        {
            get { int total = 0; for (int i = 0; i < powered.Length; i++) total += Usage(i); return total; }
        }
        public int Available => Capacity - Used;
        public string Status => "POWER " + Used + " / " + Capacity + "  |  " + Available + " free";
        public bool Powered(int computer) => powered[computer];
        public int Usage(int computer) => powered[computer] ? ComputerCost + Cost(activities[computer]) : 0;
        public static int Cost(PowerActivity activity) =>
            ((activity & PowerActivity.Listening) != 0 ? ListeningCost : 0) +
            ((activity & PowerActivity.Relay) != 0 ? RelayCost : 0) +
            ((activity & PowerActivity.Cracking) != 0 ? CrackingCost : 0) +
            ((activity & PowerActivity.Shell) != 0 ? ShellCost : 0);
        public static string ComputerName(int computer) => computer == 0 ? "R-01" : "T-02";

        private bool Fits(int additional, out string reason)
        {
            reason = additional <= Available ? "" : "Not enough power: needs " + additional +
                " more; " + Available + " free (" + Used + "/" + Capacity + " used). Stop listening with sniff stop, wait for a job to finish, or switch off a computer.";
            return reason.Length == 0;
        }
        public bool TrySetPowered(int computer, bool on, out string reason)
        {
            reason = "";
            if (on && !powered[computer] && !Fits(ComputerCost, out reason)) return false;
            powered[computer] = on;
            if (!on) activities[computer] = PowerActivity.None;
            return true;
        }
        public bool CanStart(int computer, PowerActivity activity, out string reason)
        {
            if (!powered[computer]) { reason = "Computer offline. Connect power and use its switch."; return false; }
            return Fits(Cost(activities[computer] | activity) - Cost(activities[computer]), out reason);
        }
        public bool TryStart(int computer, PowerActivity activity, out string reason)
        {
            if (!CanStart(computer, activity, out reason)) return false;
            activities[computer] |= activity;
            return true;
        }
        public void Stop(int computer, PowerActivity activity) { activities[computer] &= ~activity; }
        public string ComputerStatus(int computer)
        {
            string name = ComputerName(computer);
            if (!powered[computer]) return name + ": off / 0";
            var loads = new List<string> { "computer " + ComputerCost };
            foreach (var item in new[] { PowerActivity.Listening, PowerActivity.Relay, PowerActivity.Cracking, PowerActivity.Shell })
                if ((activities[computer] & item) != 0) loads.Add(item.ToString().ToLowerInvariant() + " " + Cost(item));
            return name + ": " + string.Join(" + ", loads) + " = " + Usage(computer);
        }
        public string Report => Status + "\n" + ComputerStatus(0) + "\n" + ComputerStatus(1) +
            "\nCosts: computer 1; listening 7; Python 5; Bash/Python 5; proxy 1." +
            "\nEach computer and action adds to the shared load.\nStop listening before running code. Finished jobs release their action power.\nUse sniff stop, mitm stop, or the physical power switches to free power.";
    }
}
