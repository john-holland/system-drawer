Shader "Locomotion/Rendering/SemiGlossSlipLayer"
{
    Properties
    {
        _MainTex ("Layer A", 2D) = "white" {}
        _LayerB ("Layer B", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Opacity ("Opacity", Range(0,1)) = 0.65
        _Glossiness ("Smoothness", Range(0,1)) = 0.82
        _Coat ("Clear Coat", Range(0,1)) = 0.45
        _Scatter ("Scatter Radius", Range(0,0.2)) = 0.04
        _Slip ("Slip", Range(0,0.05)) = 0.01
        _SlipLimit ("Slip Limit", Range(0.001,0.2)) = 0.04
        _TranslucencyLimit ("Translucency Limit", Range(0,1)) = 0.35
        _Density ("Manifold Density", Range(0.1,4)) = 1.2
        _RadialCache ("Radial Cache", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _LayerB;
            sampler2D _RadialCache;
            sampler2D _CameraDepthTexture;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Opacity;
            float _Glossiness;
            float _Coat;
            float _Scatter;
            float _Slip;
            float _SlipLimit;
            float _TranslucencyLimit;
            float _Density;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                float4 screen : TEXCOORD3;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 slipped = v.vertex.xyz + v.normal * _Slip;
                o.pos = UnityObjectToClipPos(float4(slipped, 1));
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            float Gauss(float x, float sigma)
            {
                float s = max(sigma, 0.0001);
                return exp(-(x * x) / (2 * s * s));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.screen.xy / max(i.screen.w, 0.0001);
                float depthTrace = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv));
                float selfDepth = LinearEyeDepth(i.pos.z);
                fixed4 a = tex2D(_MainTex, i.uv) * _Color;
                fixed4 b = tex2D(_LayerB, i.uv + float2(_Slip, 0));
                float depthA = selfDepth;
                float depthB = selfDepth + _Slip * 10;
                float nearer = depthA <= depthB ? a.a : b.a;
                float delta = abs(depthA - depthB);
                float translucency = abs(a.a - b.a);
                float merged;
                if (delta > _SlipLimit || translucency > _TranslucencyLimit)
                    merged = nearer;
                else
                {
                    float w = Gauss(delta, _SlipLimit * 0.5);
                    merged = lerp(nearer, (a.a + b.a) * 0.5, w);
                }
                float scatter = _Scatter * _Density * _Opacity;
                fixed4 blur = (
                    tex2D(_MainTex, i.uv + float2(scatter, 0)) +
                    tex2D(_MainTex, i.uv - float2(scatter, 0)) +
                    tex2D(_MainTex, i.uv + float2(0, scatter)) +
                    tex2D(_MainTex, i.uv - float2(0, scatter))) * 0.25;
                fixed4 radial = tex2D(_RadialCache, float2(atan2(i.worldPos.z, i.worldPos.x) / 6.28318 + 0.5, saturate(depthTrace * 0.01)));
                float3 n = normalize(i.worldNormal);
                float3 v = normalize(_WorldSpaceCameraPos - i.worldPos);
                float spec = pow(saturate(dot(n, v)), lerp(8, 64, _Glossiness)) * _Coat;
                fixed4 col = lerp(a, blur, saturate(scatter * 8));
                col.rgb = lerp(col.rgb, b.rgb, (1 - merged) * b.a);
                col.rgb += spec + radial.rgb * 0.08;
                col.a = saturate(merged * _Opacity);
                if (selfDepth > depthTrace + _SlipLimit)
                    col.a *= 0.15;
                return col;
            }
            ENDCG
        }
    }
}
