using System;

namespace Codebreaker
{
    /// <summary>Physical placement and electrical continuity, independent of the rendering.</summary>
    public sealed class EquipmentLayout
    {
        public const int BayCount = 3;
        public const int ComputerCount = 2;
        private readonly int[] bays = { 0, -1 };
        private readonly int[] storage = { 0, 1 };
        private readonly bool[] plugs = new bool[ComputerCount];
        private readonly bool[] switches = new bool[ComputerCount];
        private readonly PowerBudget power;
        public EquipmentLayout(PowerBudget power = null) { this.power = power ?? new PowerBudget(); }
        public int Bay(int computer) => bays[computer];
        public int Storage(int computer) => storage[computer];
        public bool Plugged(int computer) => plugs[computer];
        public bool Powered(int computer) => switches[computer] && plugs[computer] && bays[computer] >= 0;
        public int Occupant(int bay) => Array.IndexOf(bays, bay);
        public event Action<int, bool> PowerChanged;

        public bool Place(int computer, int bay, out string reason)
        {
            reason = "";
            if (bay < 0 || bay >= BayCount) { reason = "Choose one of the three desk bays."; return false; }
            if (plugs[computer]) { reason = "Unplug this computer before lifting it."; return false; }
            int occupant = Occupant(bay);
            if (occupant >= 0 && occupant != computer) { reason = "That bay already contains a computer."; return false; }
            bays[computer] = bay;
            return true;
        }
        public bool Store(int computer, out string reason) => Store(computer, storage[computer], out reason);
        public bool Store(int computer, int trolley, out string reason)
        {
            reason = "";
            if (plugs[computer]) { reason = "Unplug this computer before returning it to storage."; return false; }
            if (trolley < 0 || trolley >= ComputerCount) { reason = "Choose an equipment trolley."; return false; }
            for (int i = 0; i < ComputerCount; i++)
                if (i != computer && bays[i] < 0 && storage[i] == trolley)
                { reason = "That trolley already holds a computer."; return false; }
            storage[computer] = trolley;
            bays[computer] = -1;
            return true;
        }
        public bool PlugIn(int computer, int bay, out string reason)
        {
            reason = "";
            if (bays[computer] < 0 || bays[computer] != bay)
            { reason = "Connect the lead to the outlet of the bay holding this computer."; return false; }
            plugs[computer] = true;
            return true;
        }
        public void Unplug(int computer)
        {
            bool wasOn = Powered(computer);
            switches[computer] = false;
            plugs[computer] = false;
            power.TrySetPowered(computer, false, out _);
            if (wasOn) PowerChanged?.Invoke(computer, false);
        }
        public bool FlipSwitch(int computer, out string reason)
        {
            reason = "";
            if (bays[computer] < 0) { reason = "Place the computer in a desk bay first."; return false; }
            if (!plugs[computer]) { reason = "No power. Pick up its loose plug and connect it to this bay's outlet."; return false; }
            if (!power.TrySetPowered(computer, !switches[computer], out reason)) return false;
            switches[computer] = !switches[computer];
            PowerChanged?.Invoke(computer, switches[computer]);
            return true;
        }
    }
}
