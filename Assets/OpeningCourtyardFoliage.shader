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
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        LOD 170
        CGPROGRAM
        #pragma surface surf Standard alphatest:_Cutoff exclude_path:deferred
        #pragma target 3.0

        sampler2D _MainTex, _BumpMap, _MetallicGlossMap;
        fixed4 _Color;
        half _Glossiness, _UsePacked;
        struct Input { float2 uv_MainTex; };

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
