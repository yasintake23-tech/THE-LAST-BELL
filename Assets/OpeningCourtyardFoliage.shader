Shader "TheLastBell/Opening Courtyard Foliage"
{
    Properties
    {
        _MainTex ("Leaf atlas", 2D) = "white" {}
        _BumpMap ("Leaf normal", 2D) = "bump" {}
        _MetallicGlossMap ("Leaf roughness and occlusion", 2D) = "white" {}
        _Color ("Leaf tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha threshold", Range(0,1)) = .5
        _Glossiness ("Wet leaf smoothness", Range(0,1)) = .36
        [Toggle] _UsePacked ("Use mapped occlusion and roughness", Float) = 0
        _WindStrength ("Wind sway metres", Float) = .06
        _WindSpeed ("Wind rate", Float) = .62
        _WindGround ("Wind base height", Float) = 0
        _WindHeight ("Wind full height", Float) = 11
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        LOD 170
        CGPROGRAM
        #pragma surface surf Standard vertex:vert alphatest:_Cutoff exclude_path:deferred addshadow
        #pragma target 3.0
        #pragma multi_compile_instancing

        sampler2D _MainTex, _BumpMap, _MetallicGlossMap;
        fixed4 _Color;
        half _Glossiness, _UsePacked;
        float _WindStrength, _WindSpeed, _WindGround, _WindHeight;
        struct Input { float2 uv_MainTex; };

        // Leaves flutter, trunks and street furniture keep their authored place: the
        // displacement is weighted by height above the plant's own base. Measuring the
        // weight from absolute world height made the same asset sway differently on the
        // descending road and gave 20 cm grass no movement at all.
        void vert(inout appdata_full v)
        {
            float3 world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
            float w = saturate((v.vertex.y - _WindGround) / max(_WindHeight, .01));
            w = w * w * (3 - 2 * w);
            float phase = dot(world.xz, float2(.31, .27)) + _Time.y * _WindSpeed;
            float gust = sin(phase) + .45 * sin(phase * 2.37 + 1.7) + .22 * sin(phase * 4.11 + 3.1);
            float3 offset = float3(.72 * gust, .18 * sin(phase * 1.61 + 2.2), .55 * sin(phase * .83 + .9));
            v.vertex.xyz += mul((float3x3)unity_WorldToObject, offset * (_WindStrength * w));
        }

        void surf(Input i, inout SurfaceOutputStandard o)
        {
            fixed4 leaf = tex2D(_MainTex,i.uv_MainTex);
            o.Albedo = leaf.rgb * _Color.rgb;
            o.Alpha = leaf.a;
            o.Normal = UnpackNormal(tex2D(_BumpMap,i.uv_MainTex));
            half4 surface = tex2D(_MetallicGlossMap,i.uv_MainTex);
            o.Occlusion = lerp(1,surface.g,_UsePacked);
            o.Smoothness = lerp(_Glossiness,surface.a*.77,_UsePacked);
            o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Transparent/Cutout/VertexLit"
}
