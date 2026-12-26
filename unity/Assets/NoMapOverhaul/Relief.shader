Shader "NoMapOverhaul/Relief"
{
    Properties
    {
        _MainTex ("Terrain height", 2D) = "black" {}
        _Map ("Map markings", 2D) = "black" {}
        _WorldSize ("World size", Vector) = (1,1,0,0)
        _SunVector ("Light direction", Vector) = (0,0,1,0)
        _Spacing ("Sample spacing", Float) = 20
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            Blend One One
            BlendOp Max
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float2 _WorldSize;

            struct Sample
            {
                float4 position : SV_POSITION;
                float height : TEXCOORD0;
            };

            Sample vert(float4 vertex : POSITION)
            {
                float3 world = mul(unity_ObjectToWorld, vertex).xyz;
                Sample output;
                output.position = float4(2 * world.xz / _WorldSize, 0.5, 1);
                #if UNITY_UV_STARTS_AT_TOP
                    output.position.y = -output.position.y;
                #endif
                output.height = world.y / 6553.5;
                return output;
            }

            float frag(Sample input) : SV_Target
            {
                return saturate(input.height);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _Map;
            float4 _MainTex_TexelSize;
            float4 _SunVector;
            float _Spacing;

            float metres(float2 uv, float mip)
            {
                return tex2Dlod(_MainTex, float4(uv, 0, mip)).r * 6553.5;
            }

            float3 normal(float2 uv, float stepSize, float exaggeration)
            {
                float2 delta = abs(_MainTex_TexelSize.xy) * stepSize;
                float mip = log2(stepSize) + 0.6;
                float east = metres(uv + float2(delta.x, 0), mip) - metres(uv - float2(delta.x, 0), mip);
                float north = metres(uv + float2(0, delta.y), mip) - metres(uv - float2(0, delta.y), mip);
                float2 gradient = float2(east, north) * (exaggeration / (2 * stepSize * _Spacing));
                return normalize(float3(-gradient, 1));
            }

            float frag(v2f_img input) : SV_Target
            {
                float2 uv = input.uv;
                float h = metres(uv, 0);
                float3 fine = normal(uv, 1.5, 1.95);
                float3 broad = normal(uv, 6, 2.65);
                float slope = dot(lerp(fine, broad, 0.38), _SunVector.xyz) - _SunVector.z;
                float detail = clamp(h - metres(uv, 5), -70, 70);
                float value = 15 + pow(saturate(h / 1300), 0.77) * 78 + slope * 117 + detail * 0.14;
                float stock = tex2Dlod(_Map, float4(uv, 0, 0)).r;
                float ink = max(smoothstep(0.26, 0.34, stock), smoothstep(0.984, 0.999, fine.z));
                float relief = max(2, value * 0.82727) / 255;
                return h > 0 ? max(relief, ink * LinearToGammaSpace(stock.xxx).r) : 0;
            }
            ENDCG
        }
    }
}
