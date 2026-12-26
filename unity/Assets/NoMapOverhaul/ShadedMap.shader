Shader "NoMapOverhaul/ShadedMap"
{
    Properties
    {
        [PerRendererData] _MainTex ("Map", 2D) = "white" {}
        _Relief ("Hill shading", 2D) = "black" {}
        _Roads ("Roads", 2D) = "black" {}
        _StencilComp ("Comparison", Float) = 8
        _Stencil ("Stencil", Float) = 0
        _StencilOp ("Operation", Float) = 0
        _StencilReadMask ("Read mask", Float) = 255
        _StencilWriteMask ("Write mask", Float) = 255
        _ColorMask ("Colour mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha One
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            sampler2D _Relief;
            sampler2D _Roads;
            float4 _ClipRect;

            struct MapVertex
            {
                float4 position : SV_POSITION;
                float2 local : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half4 tint : COLOR;
            };

            MapVertex vert(appdata_full input)
            {
                MapVertex output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.local = input.vertex.xy;
                output.uv = input.texcoord.xy;
                output.tint = input.color;
                return output;
            }

            half4 frag(MapVertex input) : SV_Target
            {
                half4 stock = tex2D(_MainTex, input.uv);
                half shade = tex2D(_Relief, input.uv).r;
                half land = saturate(127.5h * shade);
                half road = smoothstep(0.015h, 0.19h, tex2D(_Roads, input.uv).r);
                half ink = max(road, smoothstep(0.26h, 0.34h, stock.r));
                half3 lit = GammaToLinearSpace(shade.xxx);
                half roadInk = road * smoothstep(0.012h, 0.055h, stock.r);
                lit += roadInk * min(stock.rgb, 1.35h * lit);
                stock.rgb = lerp(stock.rgb, max(stock.rgb * ink, lit), land);
                #ifdef UNITY_UI_CLIP_RECT
                    stock.a *= UnityGet2DClipping(input.local, _ClipRect);
                #endif
                return stock * input.tint;
            }
            ENDCG
        }
    }
}
