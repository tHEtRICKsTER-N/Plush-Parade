Shader "Plush Parade/Silhouette"
{
    Properties
    {
        _MainTex ("Outer distances", 2D) = "white" {}
        _Ink ("Ink", Color) = (.26,.17,.35,1)
        _Width ("Width at 360 px", Range(.5,2)) = 1.3
        [PerRendererData] _Tile ("Species tile", Float) = 0
        _Cols ("Atlas columns", Float) = 4
        _Rows ("Atlas rows", Float) = 2
        _AtlasWidth ("Atlas pixel width", Float) = 512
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
                float _Tile, _Width, _Cols, _Rows, _AtlasWidth;
            CBUFFER_END
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(positionOS);
                float cols = max(1.0, _Cols);
                float rows = max(1.0, _Rows);
                float row = floor(_Tile / cols);
                float col = _Tile - row * cols;
                o.uv = (positionOS.xy + .5 + float2(col, row)) / float2(cols, rows);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float d = (SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).r - .5) * 20;
                float pixel = max(.001, abs(ddx(i.uv.x)) * max(1.0, _AtlasWidth));
                float width = min(8.0, _Width * pixel * min(_ScreenParams.x / 360, _ScreenParams.y / 640));
                half edge = saturate(.5 + min(d, width - d) / pixel);
                return half4(_Ink.rgb, _Ink.a * edge);
            }
            ENDHLSL
        }
    }
}
