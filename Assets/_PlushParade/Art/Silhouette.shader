Shader "Plush Parade/Silhouette"
{
    Properties
    {
        _MainTex ("Outer distances", 2D) = "white" {}
        _Ink ("Ink", Color) = (.26,.17,.35,1)
        _Width ("Width at 360 px", Range(.5,2)) = 1.3
        [PerRendererData] _Tile ("Species tile", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Ink;
                float _Tile, _Width;
            CBUFFER_END
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                o.pos=TransformObjectToHClip(positionOS);
                float row=floor(_Tile*.25);
                o.uv=(positionOS.xy+.5+float2(_Tile-row*4,row))*float2(.25,.5);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float d=(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).r-.5)*20;
                float pixel=max(.001,abs(ddx(i.uv.x))*512);
                float width=min(8.0,_Width*pixel*min(_ScreenParams.x/360,_ScreenParams.y/640));
                half edge=saturate(.5+min(d,width-d)/pixel);
                return half4(_Ink.rgb,_Ink.a*edge);
            }
            ENDHLSL
        }
    }
}
