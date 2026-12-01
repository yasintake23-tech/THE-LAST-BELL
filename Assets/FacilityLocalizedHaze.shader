Shader "TheLastBell/Mobile/LocalizedPracticalHaze"
{
    Properties { _Tint ("Scattered light", Color) = (0.03,0.03,0.03,1) _Dust ("Dust billboard mode", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite Off ZTest LEqual Cull Off
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; half2 uv : TEXCOORD0; };
            fixed4 _Tint;
            half _Dust;
            v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                half edge=saturate(1-abs(i.uv.x*2-1));
                half fade=smoothstep(0,.18,i.uv.y)*(1-smoothstep(.30,1,i.uv.y));
                half radial=saturate(1-length(i.uv*2-1));
                return fixed4(_Tint.rgb*lerp(edge*edge*fade,radial*radial,saturate(_Dust)),0);
            }
            ENDCG
        }
    }
    Fallback Off
}
