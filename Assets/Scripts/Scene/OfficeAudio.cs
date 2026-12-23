using UnityEngine;

namespace Codebreaker
{
    public enum OfficeSound { Lift, SetDown, Plug, Switch, Key, Paper, Pencil, Receive }
    public sealed class OfficeAudio : MonoBehaviour
    {
        private const int Variations=3;
        private AudioSource[] voices;
        private AudioClip[,] clips;
        private float[] nextSound;
        private int[] variants;
        private static readonly float[] Levels={.24f,.29f,.19f,.19f,.085f,.14f,.045f,.085f};
        private static readonly float[] Spacing={.18f,.18f,.10f,.08f,.052f,.16f,.10f,.30f};
        private void Awake()
        {
            voices=new AudioSource[10];
            for(int i=0;i<voices.Length;i++)
            {
                var emitter=new GameObject("Foley voice "+i);emitter.transform.SetParent(transform,false);
                var source=voices[i]=emitter.AddComponent<AudioSource>();
                source.playOnAwake=false;source.spatialBlend=.25f;source.minDistance=1.5f;source.maxDistance=10;
                source.rolloffMode=AudioRolloffMode.Linear;source.dopplerLevel=0;
            }
            int count=System.Enum.GetValues(typeof(OfficeSound)).Length;
            clips=new AudioClip[count,Variations];nextSound=new float[count];variants=new int[count];
            for(int kind=0;kind<count;kind++)for(int variant=0;variant<Variations;variant++)
                clips[kind,variant]=OfficeFoley.Clip((OfficeSound)kind,variant);
        }
        public void Play(OfficeSound kind,Vector3 position)
        {
            int index=(int)kind;
            if(Time.unscaledTime<nextSound[index])return;
            // Never stack one-shots on a busy emitter or cut off a paper tail.
            AudioSource source=null;
            foreach(var candidate in voices)if(!candidate.isPlaying){source=candidate;break;}
            if(source==null)return;
            nextSound[index]=Time.unscaledTime+Spacing[index];
            source.transform.position=position;source.pitch=1;
            source.clip=clips[index,variants[index]++%Variations];source.volume=Levels[index];source.Play();
        }
        private void OnDestroy(){if(clips!=null)foreach(var clip in clips)if(clip!=null)Destroy(clip);}
    }
}
