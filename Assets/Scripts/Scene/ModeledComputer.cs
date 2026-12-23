using UnityEngine;
namespace Codebreaker
{
    public sealed class ModeledComputer : MonoBehaviour
    {
        public int index;
        public Transform screenCenter, switchLever, cableStart, loosePlug, signalNeedle;
        public Transform[] keys;
        public MeshRenderer powerLamp, glass;
        public TextMesh terminal;
        public LineRenderer cable;
        public Light screenLight;
        public string LastText { get; private set; }
        private Material pilotMaterial,glassMaterial;
        private MeshRenderer textRenderer;
        private Vector3[] keyRest;
        private float[] keyPress;
        private float warmth,activity,signal,needle;
        private bool connected,recording;
        private void Awake()
        {
            pilotMaterial=powerLamp.material;glassMaterial=glass.material;
            textRenderer=terminal.GetComponent<MeshRenderer>();
            if(keys==null)keys=new Transform[0];
            keyRest=new Vector3[keys.Length];keyPress=new float[keys.Length];
            for(int i=0;i<keys.Length;i++)keyRest[i]=keys[i].localPosition;
        }
        public void SetSignal(bool linked,bool listening,bool packet)
        {connected=linked;recording=listening;if(packet)activity=1;}
        public void PressKey(char character)
        {
            if(keys.Length==0)return;
            string layout="1234567890-+=QWERTYUIOP[]\\ASDFGHJKL;'  ZXCVBNM,./   ";
            int key=character==' '?keys.Length-1:layout.IndexOf(char.ToUpperInvariant(character));
            if(key<0)key=keys.Length-2;
            keyPress[Mathf.Min(key,keys.Length-1)]=1;
        }
        public void SetDisplay(string text,bool power,bool showTerminal=true)
        {
            bool changed=text!=LastText;
            if(changed){terminal.text=text;LastText=text;}
            terminal.gameObject.SetActive(power&&showTerminal);
            if(power && changed && showTerminal)
            {
                Vector3 bounds=textRenderer.localBounds.size;
                if(bounds.x>.001f && bounds.y>.001f)
                    terminal.transform.localScale=Vector3.one*Mathf.Min(.77f/bounds.x,.47f/bounds.y);
            }
            float dt=Time.unscaledDeltaTime;
            warmth=Mathf.MoveTowards(warmth,power?1:0,dt*(power?1.8f:7));
            activity=Mathf.MoveTowards(activity,0,dt*1.8f);
            Color color=index==0?new Color(.22f,.85f,.39f):new Color(1,.53f,.15f);
            pilotMaterial.color=power?color:new Color(.05f,.06f,.045f);
            pilotMaterial.SetColor("_EmissionColor",power?color*(.8f+activity*.8f):Color.black);
            glassMaterial.SetFloat("_Power",warmth);
            switchLever.localRotation=Quaternion.Slerp(switchLever.localRotation,Quaternion.Euler(power?-28:28,0,0),1-Mathf.Exp(-dt*24));
            signal=power&&connected?(recording?.45f:.16f)+activity*.38f:0;
            needle=Mathf.Lerp(needle,signal+(power&&recording?Mathf.Sin(Time.unscaledTime*7)*.045f:0),1-Mathf.Exp(-dt*13));
            if(signalNeedle!=null)signalNeedle.localRotation=Quaternion.Euler(0,0,45-needle*90);
            if(screenLight!=null)screenLight.intensity=warmth*(.35f+activity*.15f);
            for(int i=0;i<keys.Length;i++)
            {
                keyPress[i]=Mathf.MoveTowards(keyPress[i],0,dt*7);
                keys[i].localPosition=keyRest[i]-Vector3.up*(Mathf.Sin(keyPress[i]*Mathf.PI*.5f)*.014f);
            }
        }
        private void OnDestroy()
        {if(pilotMaterial!=null)Destroy(pilotMaterial);if(glassMaterial!=null)Destroy(glassMaterial);}
    }
}
