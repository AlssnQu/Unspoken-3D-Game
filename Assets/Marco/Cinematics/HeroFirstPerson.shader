Shader "Unspoken/FirstPersonSurface"
{
    Properties
    {
        [MainTexture] _BaseMap("Surface texture", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Sheen("Soft sheen", Range(0,0.1)) = 0.012
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "FirstPersonSurface"
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Sheen;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                float3 view = normalize(GetCameraPositionWS() - input.positionWS);
                float3 fillOffset = mul((float3x3)UNITY_MATRIX_I_V, float3(-.35,.45,0));
                float3 light = normalize(GetCameraPositionWS() + fillOffset - input.positionWS);
                half diffuse = saturate(dot(normal, light));
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half3 shade = half3(.29,.31,.34) + diffuse * half3(.66,.61,.54);
                half sheen = pow(saturate(dot(normal, normalize(light + view))), 28) * _Sheen;
                return half4(albedo * shade + sheen, 1);
            }
            ENDHLSL
        }
    }
}
