Shader "Hidden/Custom/LutPostProcess"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 100
        ZTest Always ZWrite Off Cull Off

        Pass
        {
            Name "LutPostProcess"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            TEXTURE2D(_Lut2D);
            TEXTURE3D(_Lut3D);

            float _Contribution;
            float _LutSize;
            float _Use3D;

            float3 ApplyLut2D(float3 color)
            {
                float size = _LutSize;
                float tile = color.b * (size - 1.0);
                float tileIndex = floor(tile);
                float t = frac(tile);

                float2 uv1 = float2(
                    (tileIndex * size + color.r * (size - 1.0) + 0.5) / (size * size),
                    (color.g * (size - 1.0) + 0.5) / size
                );
                float2 uv2 = float2(
                    ((tileIndex + 1.0) * size + color.r * (size - 1.0) + 0.5) / (size * size),
                    (color.g * (size - 1.0) + 0.5) / size
                );

                float3 c1 = SAMPLE_TEXTURE2D(_Lut2D, sampler_LinearClamp, uv1).rgb;
                float3 c2 = SAMPLE_TEXTURE2D(_Lut2D, sampler_LinearClamp, uv2).rgb;
                return lerp(c1, c2, t);
            }

            float3 ApplyLut3D(float3 color)
            {
                return SAMPLE_TEXTURE3D(_Lut3D, sampler_LinearClamp, color).rgb;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 col = SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, input.texcoord);
                float3 mapped = _Use3D > 0.5 ? ApplyLut3D(col.rgb) : ApplyLut2D(col.rgb);
                col.rgb = lerp(col.rgb, mapped, _Contribution);
                return col;
            }
            ENDHLSL
        }
    }
}