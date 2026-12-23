Shader "Hidden/TLB/DisplayGamma" {
    Properties { _MainTex ("Source", 2D) = "white" {} _Gamma ("Gamma", Float) = 1 }
    SubShader {
        Cull Off ZWrite Off ZTest Always
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Gamma;
            float4 frag(v2f_img i) : SV_Target {
                float4 c = tex2D(_MainTex, i.uv);
                // Exposure is a display-referred power curve, preserving black and white.
                float3 rgb = max(c.rgb, 0);
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb = LinearToGammaSpace(rgb);
                #endif
                rgb = pow(rgb, 1.0 / max(_Gamma, 0.01));
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb = GammaToLinearSpace(rgb);
                #endif
                return float4(rgb, c.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
