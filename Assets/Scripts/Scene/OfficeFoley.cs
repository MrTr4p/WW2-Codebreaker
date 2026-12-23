using System;
using UnityEngine;

namespace Codebreaker
{
    /// <summary>Deterministic, filtered-noise foley. No oscillator beeps or mains-hum loop.</summary>
    public static class OfficeFoley
    {
        public const int SampleRate=44100;
        private struct Resonator
        {
            private float previous,older;
            private readonly float feedback,decay,input;
            public Resonator(float frequency,float damping)
            {
                previous=older=0;
                float radius=Mathf.Exp(-damping/SampleRate);
                feedback=2*radius*Mathf.Cos(2*Mathf.PI*frequency/SampleRate);decay=radius*radius;
                input=(1-radius)*4;
            }
            public float Tick(float excitation)
            {float value=excitation*input+feedback*previous-decay*older;older=previous;previous=value;return value;}
        }
        private static float Window(float t,float start,float length)
        {
            float u=(t-start)/length;
            return u<=0 || u>=1?0:Mathf.Pow(Mathf.Sin(u*Mathf.PI),1.6f);
        }
        private static float Contact(float t,float start,float decay)
        {float age=t-start;return age<0?0:Mathf.Min(1,age/.0015f)*Mathf.Exp(-age*decay);}
        public static float[] Samples(OfficeSound kind,int variation)
        {
            float duration=kind==OfficeSound.Paper?.66f:kind==OfficeSound.Pencil?.14f:
                kind==OfficeSound.Lift?.34f:kind==OfficeSound.SetDown?.32f:kind==OfficeSound.Plug?.19f:kind==OfficeSound.Receive?.17f:.11f;
            var samples=new float[(int)(SampleRate*duration)];
            var random=new System.Random(5213+(int)kind*173+variation*739);
            bool heavy=kind==OfficeSound.Lift || kind==OfficeSound.SetDown;
            float frequency=heavy?175:kind==OfficeSound.Plug?420:kind==OfficeSound.Key?740:580;
            float detune=1+variation*.045f;
            var body=new Resonator(frequency*detune,heavy?45:110);
            var shell=new Resonator(frequency*2.37f*detune,heavy?85:190);
            float low=0,air=0,texture=0,peak=0;
            float cutoff=heavy?.06f:kind==OfficeSound.Pencil?.26f:kind==OfficeSound.Paper?.21f:.22f;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)SampleRate,noise=(float)random.NextDouble()*2-1;
                low+=cutoff*(noise-low);air+=.017f*(low-air);texture+=.0008f*(noise-texture);
                float band=low-air;
                float value;
                if(kind==OfficeSound.Paper)
                {
                    // A broad slide followed by a lighter settling flutter, with irregular crinkles.
                    float motion=Window(t,.018f,.47f)*.7f+Window(t,.32f,.28f)*.32f;
                    float crinkle=1+Mathf.Clamp(texture*18,-.5f,.8f);
                    value=band*motion*crinkle+air*motion*.3f;
                }
                else if(kind==OfficeSound.Pencil)
                    value=band*(Window(t,.006f,.075f)+.32f*Window(t,.071f,.06f));
                else
                {
                    float contact=Contact(t,.006f,heavy?150:330);
                    float release=Contact(t,kind==OfficeSound.Key?.048f:.036f,heavy?90:270);
                    float excitation=band*(contact+release*(kind==OfficeSound.Switch?.62f:.3f));
                    float rub=kind==OfficeSound.Lift?Window(t,.018f,.24f)*.17f:
                        kind==OfficeSound.Plug?Window(t,.015f,.13f)*.10f:0;
                    value=body.Tick(excitation)*.75f+shell.Tick(excitation)*.23f+excitation*.6f+low*rub;
                }
                // Every sound starts/ends at zero; no hard-edged truncation clicks.
                value*=Mathf.Clamp01(t/.004f)*Mathf.Clamp01((duration-t-1f/SampleRate)/.018f);
                samples[i]=value;peak=Mathf.Max(peak,Mathf.Abs(value));
            }
            float gain=peak>.000001f?.52f/peak:0;
            for(int i=0;i<samples.Length;i++)samples[i]*=gain;
            return samples;
        }
        public static AudioClip Clip(OfficeSound kind,int variation=0)
        {
            var samples=Samples(kind,variation);
            var clip=AudioClip.Create("Foley / "+kind+" / "+variation,samples.Length,1,SampleRate,false);
            clip.SetData(samples,0);return clip;
        }
        public static AudioClip RoomAir()
        {
            const int length=SampleRate*6,fade=SampleRate/4;
            var source=new float[length+fade];var samples=new float[length];
            var random=new System.Random(419);float low=0,bass=0;
            for(int i=-SampleRate;i<source.Length;i++)
            {
                float noise=(float)random.NextDouble()*2-1;
                low+=.035f*(noise-low);bass+=.004f*(low-bass);
                if(i>=0)source[i]=(low-bass)*.4f;
            }
            for(int i=0;i<length;i++)
                samples[i]=i<fade?Mathf.Lerp(source[length+i],source[i],i/(float)fade):source[i];
            var clip=AudioClip.Create("Soft room air / seamless",length,1,SampleRate,false);
            clip.SetData(samples,0);return clip;
        }
    }
}
