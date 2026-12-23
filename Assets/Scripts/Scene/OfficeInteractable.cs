using UnityEngine;
namespace Codebreaker
{
    public enum OfficeAction { Handle, Screen, PowerSwitch, Plug, Bay, Outlet, Storage, Printer, Dispatch, Cipher, Manual, Map, Fan, Clock, Lamp, Analysis }
    public sealed class OfficeInteractable : MonoBehaviour
    {
        public OfficeAction action;
        public int index;
        public string label;
    }
}
