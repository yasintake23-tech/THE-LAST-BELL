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
        float wetness(float2 p) {
            float2 a=floor(p),f=frac(p);
            f=f*f*(3-2*f);
            return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),
                        lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);
        }
        void surf(Input i,inout SurfaceOutputStandard o) {
            half4 arm=tex2D(_MetallicGlossMap,i.uv_MainTex);
            float2 road=i.worldPos.xz;
            half basin=.72*wetness(road*float2(.64,.32))+.28*wetness(road*2.9);
            #if !defined(SHADER_API_MOBILE)
            basin+=.085*(wetness(road*9.3)-.5);
            #endif
            half pool=smoothstep(.53,.65,basin+.12*(arm.a-.5));
            float2 p=i.worldPos.xz*2.3;
            float seed=hash(floor(p));
            float2 delta=frac(p)-(.25+.5*frac(float2(seed,seed*7.13)));
            float age=frac(_RainTime*.92+seed);
            half ripple=(1-smoothstep(.008,.035,abs(length(delta)-age*.31)))*(1-age);
            half3 n=UnpackNormal(tex2D(_BumpMap,i.uv_MainTex));
            o.Normal=normalize(lerp(n,half3(0,0,1),pool*.80)+half3(delta*ripple*pool*.17,0));
            half3 baseColor=tex2D(_MainTex,i.uv_MainTex).rgb*_Color.rgb;
            half luma=dot(baseColor,half3(.2126,.7152,.0722));
            o.Albedo=lerp(baseColor,luma.xxx,.78)*lerp(.94,.70,pool);
            o.Occlusion=lerp(.72,1,arm.g);
            o.Smoothness=lerp(.22+.28*arm.a,.82,pool);
            o.Metallic=0;
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Standard"
}
