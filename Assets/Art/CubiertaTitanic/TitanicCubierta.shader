Shader "Titanic/Cubierta animada"
{
    Properties
    {
        [PerRendererData] _MainTex ("Cubierta", 2D) = "white" {}
        _FireAmount ("Fuego", Range(0, 1)) = 0.8
        _WaveAmount ("Olas", Range(0, 1)) = 0.85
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
            float _FireAmount, _WaveAmount;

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

            float Band(float x, float start, float end, float fade)
            {
                return smoothstep(start, start + fade, x) * (1.0 - smoothstep(end - fade, end, x));
            }

            fixed4 Frag(Fragment input) : SV_Target
            {
                float2 p = input.world;
                float time = _Time.y;
                fixed4 baseColor = tex2D(_MainTex, input.uv);
                float fireZone = saturate(Band(p.x, 7.0, 13.2, 1.2)
                    + Band(p.x, 28.0, 38.1, 1.3) + Band(p.x, 47.4, 52.1, 0.9));
                float warm = smoothstep(0.17, 0.44, baseColor.r - baseColor.b)
                    * smoothstep(0.4, 0.68, baseColor.r);
                float fire = warm * fireZone * smoothstep(0.95, 1.35, p.y) * _FireAmount;

                float seaZone = saturate(Band(p.x, -1.0, 6.1, 0.8)
                    + Band(p.x, 35.5, 62.5, 2.2));
                float cool = smoothstep(0.02, 0.18, baseColor.b - baseColor.r);
                float waves = seaZone * cool * Band(p.y, 0.03, 1.85, 0.2) * _WaveAmount;

                float2 shift;
                shift.x = fire * sin(p.y * 18.0 - time * 9.0 + p.x * 4.0) * 3.0
                        + waves * sin(p.y * 19.0 + time * 2.6 + p.x * 0.5) * 6.0;
                shift.y = fire * sin(p.x * 14.0 + time * 8.0) * 4.0
                        + waves * sin(p.x * 3.1 + time * 2.8 + p.y * 10.0) * 2.0;
                fixed4 displaced = tex2D(_MainTex, saturate(input.uv + shift * _MainTex_TexelSize.xy));
                fixed4 color = lerp(baseColor, displaced, saturate(fire + waves));
                float pulse = sin(time * 8.2 + p.x * 3.4 + p.y * 4.0)
                            + 0.45 * sin(time * 13.1 - p.x * 6.4);
                color.rgb += float3(0.22, 0.11, 0.025) * pulse * fire;
                float glint = pow(saturate(sin(p.y * 31.0 + p.x * 2.1 - time * 3.8)), 6.0);
                color.rgb += float3(0.045, 0.14, 0.22) * glint * waves;

                return saturate(color);
            }
            ENDCG
        }
    }
}
