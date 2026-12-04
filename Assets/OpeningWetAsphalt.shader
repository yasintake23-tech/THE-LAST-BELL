Shader "TheLastBell/Opening Wet Asphalt"
{
    Properties
    {
        _MainTex ("Asphalt albedo", 2D) = "white" {}
        _BumpMap ("Asphalt normal", 2D) = "bump" {}
        _Roughness ("Scanned wetness", 2D) = "white" {}
        _OcclusionMap ("Asphalt occlusion", 2D) = "white" {}
        _Color ("Surface tint", Color) = (0.64,0.65,0.67,1)
        [HideInInspector] _YardReflection ("Courtyard reflection", 2D) = "black" {}
        [HideInInspector] _YardReflectionWeight ("Reflection availability", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 220
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows exclude_path:deferred
        #pragma target 3.0
        #include "UnityCG.cginc"

        sampler2D _MainTex, _BumpMap, _Roughness, _OcclusionMap, _YardReflection;
        fixed4 _Color;
        float4x4 _YardReflectionVP;
        float _YardReflectionWeight;

        struct Input { float2 uv_MainTex; float3 worldPos; };

        half2 RainRipple(float2 yard, float cameraDistance)
        {
            // Offset the starting point and timing per puddle cell. Normals only, with no ripple geometry.
            float2 cell = floor(yard*2.1);
            float seed = frac(sin(dot(cell,float2(127.1,311.7)))*43758.5453);
            float2 origin = .25 + .50*frac(float2(seed,seed*7.13));
            float2 delta = frac(yard*2.1)-origin;
            float radius = length(delta);
            float age = frac(_Time.y*.93+seed);
            half crest = 1-smoothstep(.008,.041,abs(radius-age*.34));
            return delta * (crest*(1-age)*.18*(1-smoothstep(5,14,cameraDistance)));
        }

        void surf(Input i, inout SurfaceOutputStandard o)
        {
            half rough = tex2D(_Roughness, i.uv_MainTex).r;
            half wide = tex2D(_Roughness, i.worldPos.xz * float2(.105, .083) + float2(.2,.41)).r;
            half pool = smoothstep(.563,.622, 1-wide + (.43-rough)*.19);
            fixed3 gravel = tex2D(_MainTex, i.uv_MainTex).rgb * _Color.rgb;
            half dampMargin = smoothstep(.39,.57,1-wide);
            o.Albedo = gravel * lerp(.98,.65,max(pool,dampMargin*.62));
            o.Occlusion = lerp(.65,1,tex2D(_OcclusionMap, i.uv_MainTex).g);
            o.Smoothness = saturate(1-rough*.85 + pool*.27);
            o.Metallic = 0;
            o.Normal = normalize(lerp(UnpackNormal(tex2D(_BumpMap,i.uv_MainTex)),
                half3(0,0,1), pool*.80));
            o.Alpha = 1;
            o.Emission = 0;

            UNITY_BRANCH
            if (_YardReflectionWeight > .001)
            {
                float3 toEye = _WorldSpaceCameraPos-i.worldPos;
                half2 ripple = RainRipple(i.worldPos.xz,length(toEye))*pool;
                o.Normal = normalize(o.Normal+half3(ripple,0));
                float4 clip = mul(_YardReflectionVP, float4(i.worldPos,1));
                float2 uv = clip.xy / max(clip.w,.001) * .5 + .5;
                uv += o.Normal.xy * .008 * (1-pool*.78);
                float2 margins = min(uv,1-uv);
                half edge = saturate(min(margins.x,margins.y)*16) * step(.001,clip.w);
                half eyeAngle = abs(normalize(toEye).y);
                half fresnel = (1-eyeAngle)*(1-eyeAngle);
                fixed3 mirror = tex2D(_YardReflection,saturate(uv)).rgb;
                o.Emission = mirror * (_YardReflectionWeight*edge*pool*fresnel*.69);
            }
        }
        ENDCG
    }
    FallBack "Standard"
}
