Shader "Titanic/Interior animado"
{
    Properties
    {
        [PerRendererData] _MainTex ("Interior", 2D) = "white" {}
        _FireAmount ("Fuego", Range(0, 1)) = 0.8
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _FireAmount;

            struct Vertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Fragment
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
            };

            Fragment Vert(Vertex input)
            {
                Fragment output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.world = mul(unity_ObjectToWorld, input.position).xy;
                return output;
            }

            fixed4 Frag(Fragment input) : SV_Target
            {
                float2 p = input.world;
                float time = _Time.y;
                fixed4 baseColor = tex2D(_MainTex, input.uv);
                float warm = smoothstep(0.17, 0.44, baseColor.r - baseColor.b)
                    * smoothstep(0.4, 0.68, baseColor.r);
                float fire = warm * smoothstep(0.25, 0.6, p.y) * _FireAmount;

                float2 shift;
                shift.x = fire * sin(p.y * 18.0 - time * 9.0 + p.x * 4.0) * 3.0;
                shift.y = fire * sin(p.x * 14.0 + time * 8.0) * 4.0;
                fixed4 displaced = tex2D(_MainTex, saturate(input.uv + shift * _MainTex_TexelSize.xy));
                fixed4 color = lerp(baseColor, displaced, fire);
                float pulse = sin(time * 8.2 + p.x * 3.4 + p.y * 4.0)
                            + 0.45 * sin(time * 13.1 - p.x * 6.4);
                color.rgb += float3(0.22, 0.11, 0.025) * pulse * fire;

                return saturate(color);
            }
            ENDCG
        }
    }
}
