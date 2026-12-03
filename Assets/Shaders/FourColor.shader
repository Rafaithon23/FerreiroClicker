Shader "ForgeDefense/FourColor"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Backdrop ("Quiet background", Float) = 0
        [PerRendererData] _Occlusion ("Dither occlusion", Float) = 0
        [PerRendererData] _Flash ("Palette hit flash", Float) = 0
        // Values are already linearized by the palette controller. Vector avoids a second color conversion.
        _Color0 ("Outline", Vector) = (0.1,0.05,0.15,1)
        _Color1 ("Shadow", Vector) = (0.35,0.15,0.4,1)
        _Color2 ("Main", Vector) = (0.7,0.4,0.7,1)
        _Color3 ("Highlight", Vector) = (1,0.95,0.8,1)
        _Source0 ("Source Outline", Vector) = (0.13,0.08,0.18,1)
        _Source1 ("Source Shadow", Vector) = (0.4,0.22,0.47,1)
        _Source2 ("Source Main", Vector) = (0.73,0.53,0.74,1)
        _Source3 ("Source Highlight", Vector) = (1,0.94,0.81,1)
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; UNITY_SKINNED_VERTEX_INPUTS };
            struct Varyings { COMMON_2D_OUTPUTS half4 color : COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color0, _Color1, _Color2, _Color3, _Color;
                float4 _Source0, _Source1, _Source2, _Source3;
                float _Backdrop, _Occlusion, _Flash;
            CBUFFER_END
            Varyings vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonUnlitVertex(input);
                output.color = input.color * unity_SpriteColor;
                return output;
            }
            float4 frag(Varyings i) : SV_Target
            {
                float4 s = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(s.a - .5);
                if(_Occlusion>.5)clip(fmod(floor(i.positionCS.x/2)+floor(i.positionCS.y/2),2)-.5);
                float best = dot(s.rgb-_Source0.rgb,s.rgb-_Source0.rgb);
                float index = 0;
                float d = dot(s.rgb-_Source1.rgb,s.rgb-_Source1.rgb); if(d < best) {best=d;index=1;}
                d = dot(s.rgb-_Source2.rgb,s.rgb-_Source2.rgb); if(d < best) {best=d;index=2;}
                d = dot(s.rgb-_Source3.rgb,s.rgb-_Source3.rgb); if(d < best) {index=3;}
                // Reserve the brightest swatch for actors and warnings, retaining readable floor values.
                if(_Backdrop>.5&&index>2.5)index=2;
                if(_Flash>.5)index=3;
                float4 c = index < .5 ? _Color0 : index < 1.5 ? _Color1 : index < 2.5 ? _Color2 : _Color3;
                c.a = i.color.a;
                return c;
            }
            ENDHLSL
        }
    }
}
