Shader "HideYoKeys/Key Item Glow"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _SpriteRect ("Sprite UV Bounds", Vector) = (0, 0, 1, 1)
        _Feather ("Feather UV Width", Vector) = (0.1, 0.1, 0, 0)
        _GlowColor ("Glow Color", Color) = (1, 0.86, 0.25, 0.9)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _SpriteRect;
            float4 _Feather;
            fixed4 _GlowColor;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(appdata_base input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord.xy * (1.0 + 2.0 * _Feather.xy) - _Feather.xy;
                return output;
            }

            float SpriteAlpha(float2 uv)
            {
                float2 clamped = saturate(uv);
                float inBounds = all(uv == clamped) ? 1.0 : 0.0;
                return tex2D(_MainTex, _SpriteRect.xy + clamped * _SpriteRect.zw).a * inBounds;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                // Apply a feather to the sprite's alpha without sampling its colors.
                const float weights[5] = { 1.0, 4.0, 6.0, 4.0, 1.0 };
                float alpha = 0.0;
                [unroll] for (int y = 0; y < 5; y++)
                {
                    [unroll] for (int x = 0; x < 5; x++)
                    {
                        float2 offset = float2(x - 2, y - 2) * _Feather.xy * 0.5;
                        alpha += SpriteAlpha(input.uv + offset) * weights[x] * weights[y];
                    }
                }
                return fixed4(_GlowColor.rgb, _GlowColor.a * saturate(alpha / 112.0));
            }
            ENDCG
        }
    }
}
