Shader "SCZ/Color de barrio"
{
    Properties
    {
        _Glow ("Luz propia", Range(0,1)) = 0
        _City ("Maqueta", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half _Glow;
            half _City;
        CBUFFER_END
        float4 _SczWeather; // distancia de bruma, noche, mapa, saturación
        float4 _SczHorizon;
        float3 _LightDirection;
        float4 _SczCut;
        float4 _SczFollow;
        void Cut(float3 pos)
        {
            if(pos.y<.32)return;
            if(_City>.5)
            {
                float2 off=pos.xz-_SczCut.xy;
                float d=dot(off,_SczCut.zw);
                float side=abs(dot(off,float2(-_SczCut.w,_SczCut.z)));
                if(d < -5.74 && d > -120 && side < 76)clip(-1);
            }
            // Ventana entre cámara y protagonista al doblar una esquina.
            if(_SczFollow.w>.01)
            {
                float3 v=_SczFollow.xyz-_WorldSpaceCameraPos;
                float3 p=pos-_WorldSpaceCameraPos;
                float k=dot(v,p)/max(.01,dot(v,v));
                float3 h=p-k*v;
                if(k>0 && k<(_SczFollow.w>3.5?.65:.84) && dot(h,h)<_SczFollow.w)clip(-1);
            }
        }
        struct In
        {
            float4 vertex:POSITION;
            half4 color:COLOR;
            float2 uv:TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Out
        {
            float4 positionCS:SV_POSITION;
            float3 pos:TEXCOORD0;
            half4 color:COLOR;
            float2 uv:TEXCOORD1;
        };
        Out Vert(In v)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            Out o;
            o.pos=TransformObjectToWorld(v.vertex.xyz);
            o.positionCS=TransformWorldToHClip(o.pos);
            o.color=v.color;
            o.uv=v.uv;
            return o;
        }
        float3 Normal(float3 p)
        {
            float3 n=cross(ddy(p),ddx(p));
            n*=rsqrt(max(1e-20,dot(n,n)));
            return dot(n,GetWorldSpaceViewDir(p))<0?-n:n;
        }
        ENDHLSL

        Pass
        {
            Name "Barrio"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            half4 Frag(Out i):SV_Target
            {
                Cut(i.pos);
                float3 n=Normal(i.pos);
                float dist=distance(_WorldSpaceCameraPos.xyz,i.pos);
                half night=_SczWeather.y;
                half atlas=_SczWeather.z;
                half3 paint=SRGBToLinear(i.color.rgb);
                float2 cell=frac(i.uv);
                float aperture=(1-smoothstep(.28,.31,abs(cell.x-.5)))*(1-smoothstep(.27,.3,abs(cell.y-.54)));
                float sash=step(.03,abs(cell.x-.5))*step(.02,abs(cell.y-.63));
                float rand=frac(sin(dot(floor(i.uv),float2(13.13,7.93)))*307.3);
                float glass=aperture*(1-smoothstep(80,240,dist));
                half3 pane=lerp(half3(.013,.048,.074),half3(.07,.195,.23),sash*(.33+.67*cell.y));
                paint=lerp(paint,pane,glass);
                Light sun=GetMainLight();
                half visibility=1;
                if(dist<55)visibility=lerp(MainLightRealtimeShadow(TransformWorldToShadowCoord(i.pos)),1,smoothstep(39,49,dist));
                half ndl=saturate(dot(n,sun.direction));
                half up=saturate(.5+.5*n.y);
                half3 ambient=lerp(half3(.22,.16,.20),half3(.52,.65,.81),up);
                half3 light=ambient+half3(1.05,.865,.56)*visibility*ndl;
                half rim=pow(1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.pos))),3);
                half3 rgb=paint*light+rim*half3(.11,.098,.066)*(.15+ndl);
                if(_City>.5)
                {
                    rgb*=lerp(.87,1,smoothstep(.0,2.8,i.pos.y));
                    // Grano fino del pavimento sin texturas externas.
                    float2 p=floor(i.pos.xz*19);
                    float grain=frac(52.982*frac(dot(p,float2(.06711056,.00583715))));
                    rgb*=1+(grain-.5)*.11*(1-smoothstep(8,39,dist))*(1-step(.34,i.pos.y));
                    rgb=lerp(rgb,rgb*half3(.22,.32,.57)+half3(.006,.011,.034),night);
                    rgb+=half3(.96,.57,.17)*glass*night*step(.4,rand)*sash;
                    half3 tint=lerp(half3(.11,.23,.27),half3(.45,.56,.48),saturate(i.pos.y*.047));
                    rgb=lerp(rgb,rgb*half3(.55,.78,.86)*.64+tint*.38,atlas);
                }
                else rgb*=lerp(half3(1,1,1),half3(.72,.8,1.1),night);
                rgb=lerp(rgb,paint*1.12,_Glow);
                rgb=lerp(Luminance(rgb).xxx,rgb,1.08);
                half fog=_SczWeather.x>1?smoothstep(_SczWeather.x*.13,_SczWeather.x,dist)*(1-atlas):0;
                return half4(lerp(max(0,rgb),_SczHorizon.rgb,fog*.96),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Sombra"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Shade
            #pragma fragment Blank
            #pragma multi_compile_instancing
            Out Shade(In v)
            {
                Out o=Vert(v);
                o.positionCS=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.pos,_LightDirection,_LightDirection)));
                return o;
            }
            half4 Blank(Out i):SV_Target {Cut(i.pos);return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "Profundidad"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            #pragma multi_compile_instancing
            half4 Depth(Out i):SV_Target {Cut(i.pos);return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "Relieve"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Normals
            #pragma multi_compile_instancing
            half4 Normals(Out i):SV_Target {Cut(i.pos);return half4(Normal(i.pos),0);}
            ENDHLSL
        }
    }
}
