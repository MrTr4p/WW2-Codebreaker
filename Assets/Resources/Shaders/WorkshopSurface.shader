Shader "Codebreaker/WorkshopSurface"
{
    Properties
    {
        _Color ("Paint", Color) = (0.4,0.4,0.4,1)
        _Metallic ("Metal", Range(0,1)) = 0
        _Glossiness ("Polish", Range(0,1)) = 0.3
        _EmissionColor ("Emission", Color) = (0,0,0,1)
        _Finish ("Finish: paint / wood / plaster / rubber", Float) = 0
        _Wear ("Edge wear", Range(0,1)) = 0.18
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        fixed4 _Color, _EmissionColor;
        half _Metallic, _Glossiness, _Finish, _Wear;
        struct Input { float3 worldPos; float3 worldNormal; };
        float hash(float3 p) { p=frac(p*.1031); p+=dot(p,p.yzx+33.33); return frac((p.x+p.y)*p.z); }
        float noise(float3 p)
        {
            float3 i=floor(p), f=frac(p); f=f*f*(3-2*f);
            return lerp(lerp(lerp(hash(i),hash(i+float3(1,0,0)),f.x),lerp(hash(i+float3(0,1,0)),hash(i+float3(1,1,0)),f.x),f.y),
                        lerp(lerp(hash(i+float3(0,0,1)),hash(i+float3(1,0,1)),f.x),lerp(hash(i+float3(0,1,1)),hash(i+1),f.x),f.y),f.z);
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 p=IN.worldPos;
            float fine=noise(p*110);
            float variation=0.94+fine*.09;
            float roughness=1;
            if (_Finish>.5 && _Finish<1.5)
            {
                float grain=sin(p.z*160+p.y*110+noise(p*float3(1.5,8,9))*9);
                variation=.80+.17*noise(p*float3(2,35,42))+.10*grain;
                roughness=.85+fine*.2;
            }
            else if (_Finish>1.5 && _Finish<2.5)
            { variation=.82+.15*noise(p*7)+.08*fine; roughness=.45; }
            float3 n=abs(normalize(IN.worldNormal));
            float edge=saturate((1-max(n.x,max(n.y,n.z)))*4)*_Wear;
            o.Albedo=lerp(_Color.rgb*variation,_Color.rgb*1.35+float3(.06,.05,.025),edge);
            o.Metallic=saturate(_Metallic+edge*.2);
            o.Smoothness=_Glossiness*roughness;
            o.Occlusion=.9+fine*.1;
            o.Emission=_EmissionColor.rgb;
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Standard"
}
