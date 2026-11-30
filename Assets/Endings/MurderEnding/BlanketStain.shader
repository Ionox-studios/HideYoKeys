Shader "HideYoKeys/Blanket Stain"
{
    Properties
    {
        _StainColor ("Stain Color", Color) = (0.43, 0.008, 0.026, 0.92)
        _StainOrigin ("Impact Point", Vector) = (0, 0, 0, 0)
        _StainSpread ("Spread", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-10" "RenderType" = "Transparent" }
        ZWrite Off
        Offset -1, -1
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            fixed4 _StainColor;
            float3 _StainOrigin;
            float _StainSpread;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 worldPosition : TEXCOORD0;
            };

            Varyings Vert(appdata_base input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.worldPosition = mul(unity_ObjectToWorld, input.vertex).xyz;
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                // The bed runs along world Z. Keep its folds and silhouette by drawing on the mesh.
                float3 offset = input.worldPosition - _StainOrigin;
                float2 cloth = offset.xz;
                float ripple = sin(cloth.x * 31.0 + sin(cloth.y * 19.0) * 1.8)
                    * sin(cloth.y * 25.0) * 0.037;
                float distance = length(offset / float3(0.84, 0.75, 1.5)) + ripple;
                float radius = lerp(0.07, 1.0, _StainSpread);
                float edge = 1.0 - smoothstep(radius * 0.76, radius, distance);
                return fixed4(_StainColor.rgb, _StainColor.a * edge);
            }
            ENDCG
        }
    }
}
