Shader "Codebreaker/RainWindow"
{
    Properties { _Color ("Night", Color) = (.012,.035,.06,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard
        #pragma target 3.0
        fixed4 _Color;
        struct Input { float3 worldPos; };
        float hash(float n) { return frac(sin(n*127.1)*43758.5453); }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 p=IN.worldPos.xy;
            float column=floor(p.x*95);
            float trail=saturate(1-abs(frac(p.x*95)-.5)*12);
            float drop=pow(saturate(1-frac(p.y*.9+_Time.y*(.23+hash(column)*.25)+hash(column)*8)),24);
            float rain=trail*drop*step(.38,hash(column));
            o.Albedo=_Color.rgb+rain*.025;
            o.Emission=_Color.rgb*.65+rain*float3(.055,.085,.11);
            o.Metallic=.2;o.Smoothness=.76;o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Standard"
}
