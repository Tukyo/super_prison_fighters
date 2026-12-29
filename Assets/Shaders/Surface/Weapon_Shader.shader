Shader "Custom/Weapon_Shader"
{
    Properties
    {
        _WeaponColor ("Weapon Color", Color) = (1, 1, 1, 1)
        _GripColor ("Grip Color", Color) = (0.5, 0.5, 0.5, 1)
        _FlashColor ("Flash Color", Color) = (1, 0.8, 0.2, 1)
        _BarrelSize ("Barrel Size", Vector) = (0.625, 0.1875, 0, 0)
        _GripSize ("Grip Size", Vector) = (0.1875, 0.25, 0, 0)
        [HideInInspector] _Flash ("Flash", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _WeaponColor;
                half4 _GripColor;
                half4 _FlashColor;
                float4 _BarrelSize;
                float4 _GripSize;
                float _Flash;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1; // Units from the centre, before rotation
            };

            Varyings Vertex(Attributes input)
            {
                float2 size = float2(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21));

                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.local = (input.uv - 0.5) * size;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 local = input.local;
                bool isBarrel = local.x >= 0 && local.x < _BarrelSize.x && abs(local.y) < _BarrelSize.y * 0.5;
                bool isGrip = local.x >= 0 && local.x < _GripSize.x && local.y < 0 && local.y > -_GripSize.y;

                float2 fromMuzzle = local - float2(_BarrelSize.x, 0);
                float flashShape = fromMuzzle.x * 0.8 + abs(fromMuzzle.y) * 2.2;
                bool isFlash = _Flash > 0 && fromMuzzle.x >= 0 && flashShape < 0.5;
                bool isFlashCore = isFlash && flashShape < 0.22;

                clip(isBarrel || isGrip || isFlash ? 1 : -1);

                if (isFlashCore) return 1;
                if (isFlash) return _FlashColor;
                if (isBarrel) return _WeaponColor;
                return _GripColor;
            }
            ENDHLSL
        }
    }
}
