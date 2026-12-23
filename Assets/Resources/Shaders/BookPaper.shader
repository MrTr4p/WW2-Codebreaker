Shader "Codebreaker/BookPaper"
{
    Properties
    {
        _MainTex("Live printed page",2D)="white"{}
        _BackTex("Reverse side",2D)="white"{}
        _Color("Paper tint",Color)=(1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0
        sampler2D _MainTex,_BackTex;fixed4 _Color;
        struct Input{float2 uv_MainTex;float2 backUV;float face:VFACE;};
        void vert(inout appdata_full v,out Input o){UNITY_INITIALIZE_OUTPUT(Input,o);o.backUV=v.texcoord1.xy;}
        void surf(Input IN,inout SurfaceOutputStandard o)
        {
            fixed3 printed=IN.face>0?tex2D(_MainTex,IN.uv_MainTex).rgb:tex2D(_BackTex,IN.backUV).rgb;
            float fiber=frac(sin(dot(IN.uv_MainTex*5000,float2(12.9898,78.233)))*43758.5453);
            o.Albedo=printed*_Color.rgb*(.97+.035*fiber);
            o.Emission=printed*_Color.rgb*.30;
            o.Smoothness=.035;o.Metallic=0;o.Alpha=1;
            if(IN.face<0)o.Normal=float3(0,0,-1);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
