Shader "TheLastBell/ElevatorGas"
{
    Properties { _MainTex ("Smoke density (alpha)", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 2.0
            #pragma vertex vertex
            #pragma fragment fragment
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            struct Particle { float4 position : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Pixel { float4 position : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; half nearFade : TEXCOORD1; };
            Pixel vertex(Particle particle)
            {
                Pixel output;
                output.position = UnityObjectToClipPos(particle.position);
                output.uv = particle.uv;
                output.color = particle.color;
                output.nearFade = saturate((-UnityObjectToViewPos(particle.position).z - 0.09) * 4.2);
                return output;
            }
            fixed4 fragment(Pixel input) : SV_Target
            {
                // A radial guard keeps the entire footprint inside the billboard even if hardware filtering changes.
                half2 radialOffset = input.uv * 2.0 - 1.0;
                half edge = 1.0 - smoothstep(0.62, 0.98, dot(radialOffset, radialOffset));
                half alpha = tex2D(_MainTex, input.uv).a * input.color.a * edge * input.nearFade;
                return fixed4(input.color.rgb * alpha, alpha);
            }
            ENDCG
        }
    }
}
