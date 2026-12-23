Shader "Codebreaker/CRTGlass"
{
    Properties
    {
        _Color ("Glass", Color) = (.008,.015,.012,1)
        _Tint ("Phosphor", Color) = (.3,1,.5,1)
        _Power ("Warmth", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard
        #pragma target 3.0
        fixed4 _Color, _Tint;
        half _Power;
        struct Input { float3 worldPos; float3 viewDir; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float scan=.93+.07*sin(IN.worldPos.y*1900);
            float sweep=pow(saturate(1-abs(frac(IN.worldPos.y*.55-_Time.y*.065)-.5)*2),22);
            o.Albedo=_Color.rgb;
            o.Metallic=.35;
            o.Smoothness=.68;
            o.Emission=_Tint.rgb*_Power*(.022*scan+.012*sweep);
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Standard"
}
