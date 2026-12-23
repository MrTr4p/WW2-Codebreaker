using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Codebreaker.Editor
{
    public static partial class CodebreakerModeling
    {
        // Upgrade only the map annotations; preserve the player's modeled room.
        private static void EnsureNetworkMap(ModeledOffice office)
        {
            var prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                if (UpdateMapAnnotations(prefab.GetComponent<ModeledOffice>()))
                    PrefabUtility.SaveAsPrefabAsset(prefab, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            UpdateMapAnnotations(office);
        }

        private static bool UpdateMapAnnotations(ModeledOffice office)
        {
            var map = office.Find(OfficeAction.Map);
            if (map == null) return false;
            var board = map.transform;
            string[] objects = { "WESTHAVEN", "EAST RIDGE", "NORTH DEPOT" };
            var nodes = new[] { NetworkMap.Hub, NetworkMap.Wolf, NetworkMap.Supply };
            bool changed = false;
            for (int i=0; i<objects.Length; i++)
            {
                var label = board.Find(objects[i])?.GetComponent<TextMesh>();
                if (label == null) continue;
                string content = objects[i] + "\n" + nodes[i].Callsign + "\n" + nodes[i].Address;
                if (label.text == content && Mathf.Approximately(label.characterSize,.026f*.2f)) continue;
                label.text = content; label.characterSize = .026f*.2f; changed = true;
            }
            var falcon = board.Find("Falcon network pin");
            if (falcon == null)
            {
                var source = board.Cast<Transform>().FirstOrDefault(t=>t.name=="Map pin");
                if (source != null)
                {
                    var pin = UnityEngine.Object.Instantiate(source.gameObject, board);
                    pin.name = "Falcon network pin";
                    pin.transform.localPosition = new Vector3(-.45f,.28f,-.09f);
                    pin.GetComponent<MeshRenderer>().sharedMaterial = amber;
                    changed = true;
                }
            }
            var commandLabel = board.Find("Falcon network label")?.GetComponent<TextMesh>();
            if (commandLabel == null)
            {
                commandLabel = Text(board,"FALCON COMMAND\n"+NetworkMap.FalconAddress,
                    new Vector3(-.45f,.185f,-.11f),.026f,new Color(.2f,.22f,.17f));
                commandLabel.name = "Falcon network label";
                changed = true;
            }
            if (board.Find("Command network string") == null)
            {
                var source = board.Cast<Transform>().FirstOrDefault(t=>t.name=="Route string");
                if (source != null)
                {
                    var line = UnityEngine.Object.Instantiate(source.gameObject, board);
                    line.name = "Command network string";
                    line.transform.localPosition = new Vector3(-.005f,.28f,-.09f);
                    line.transform.localRotation = Quaternion.identity;
                    float length = line.GetComponent<MeshFilter>().sharedMesh.bounds.size.x;
                    line.transform.localScale = new Vector3(.89f / length,1,1);
                    changed = true;
                }
            }
            var harborLabel = board.Find("Harbor network label")?.GetComponent<TextMesh>();
            if (harborLabel == null)
            {
                harborLabel = Text(board,"IRONPORT / HARBOR\n"+NetworkMap.HarborAddress,
                    new Vector3(.45f,-.33f,-.11f),.026f,new Color(.2f,.22f,.17f));
                harborLabel.name = "Harbor network label"; changed = true;
                var source = board.Cast<Transform>().FirstOrDefault(t=>t.name=="Map pin");
                if (source != null)
                {
                    var pin = UnityEngine.Object.Instantiate(source.gameObject,board);
                    pin.name = "Harbor network pin"; pin.transform.localPosition = new Vector3(.45f,-.24f,-.09f);
                    pin.GetComponent<MeshRenderer>().sharedMaterial = amber;
                }
            }
            if (board.Find("Proxy address label") == null)
            {
                var label = Text(board,"SIGNALS DESK / LOCAL PROXY\n"+NetworkMap.CodebreakerAddress,
                    new Vector3(0,-.51f,-.11f),.026f,new Color(.2f,.22f,.17f));
                label.name = "Proxy address label"; changed = true;
            }
            return changed;
        }
    }
}
