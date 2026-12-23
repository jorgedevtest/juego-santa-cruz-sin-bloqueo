Shader "SCZ/Horizonte"
{
    SubShader
    {
        Tags{"Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" "PreviewType"="Skybox"}
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _SczHorizon;
            float4 _SczWeather;
            struct Sky {float4 h:SV_POSITION;float3 dir:TEXCOORD0;};
            Sky vert(float4 p:POSITION)
            {
                Sky o;
                o.h=TransformObjectToHClip(p.xyz);
                o.dir=p.xyz;
                return o;
            }
            half4 frag(Sky i):SV_Target
            {
                float3 d=normalize(i.dir);
                half3 c=lerp(_SczHorizon.rgb,lerp(half3(.064,.455,.815), half3(.008,.014,.082),_SczWeather.y),smoothstep(-.12,.56,d.y));
                float sun=distance(d,normalize(float3(.48,.39,1)));
                c+=half3(1,.765,.364)*(.66*pow(saturate(1-sun),6)+1-smoothstep(.091,.094,sun))*(1-_SczWeather.y);
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
