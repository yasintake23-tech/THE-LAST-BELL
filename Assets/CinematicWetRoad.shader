Shader "TheLastBell/Cinematic Wet Road"
{
    Properties {
        _MainTex ("Scanned asphalt", 2D) = "white" {}
        _BumpMap ("Scanned normal", 2D) = "bump" {}
        _MetallicGlossMap ("AO and smoothness", 2D) = "white" {}
        _Color ("Asphalt tint", Color) = (1,1,1,1)
        _RainTime ("Authored timeline", Float) = 0
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows exclude_path:deferred
        #pragma target 3.0
        sampler2D _MainTex,_BumpMap,_MetallicGlossMap;
        fixed4 _Color;
        float _RainTime;
        struct Input { float2 uv_MainTex; float3 worldPos; };
        float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
        void surf(Input i,inout SurfaceOutputStandard o) {
            half4 arm=tex2D(_MetallicGlossMap,i.uv_MainTex);
            half patch=tex2D(_MetallicGlossMap,i.worldPos.xz*.095).a;
            half pool=smoothstep(.50,.76,patch+.13*sin(i.worldPos.x*.8)*sin(i.worldPos.z*.34));
            float2 p=i.worldPos.xz*2.3;
            float seed=hash(floor(p));
            float2 delta=frac(p)-(.25+.5*frac(float2(seed,seed*7.13)));
            float age=frac(_RainTime*.92+seed);
            half ripple=(1-smoothstep(.008,.035,abs(length(delta)-age*.31)))*(1-age);
            half3 n=UnpackNormal(tex2D(_BumpMap,i.uv_MainTex));
            o.Normal=normalize(lerp(n,half3(0,0,1),pool*.80)+half3(delta*ripple*pool*.17,0));
            o.Albedo=tex2D(_MainTex,i.uv_MainTex).rgb*_Color.rgb*lerp(.73,.39,pool);
            o.Occlusion=lerp(.72,1,arm.g);
            o.Smoothness=lerp(saturate(arm.a*.90),.96,pool);
            o.Metallic=0;
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Standard"
}
