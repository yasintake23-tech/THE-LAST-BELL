Shader "TheLastBell/Opening Mossed Plaster"
{
    Properties
    {
        _MainTex ("Plaster albedo", 2D) = "white" {}
        _BumpMap ("Plaster normal", 2D) = "bump" {}
        _MetallicGlossMap ("Plaster smoothness", 2D) = "black" {}
        _Color ("Plaster tint", Color) = (0.63,0.66,0.66,1)
        _MossColor ("Moss scan albedo", 2D) = "white" {}
        _MossNormal ("Moss scan normal", 2D) = "bump" {}
        _MossRoughness ("Moss scan roughness", 2D) = "white" {}
        _MossOcclusion ("Moss scan occlusion", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 210

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows exclude_path:deferred
        #pragma target 3.0

        sampler2D _MainTex, _BumpMap, _MetallicGlossMap;
        sampler2D _MossColor, _MossNormal, _MossRoughness, _MossOcclusion;
        fixed4 _Color;

        struct Input { float2 uv_MainTex; float3 worldPos; };

        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float x = i.worldPos.x;
            float height = i.worldPos.y;
            half exteriorFace = step(i.worldPos.z,-.20);
            fixed3 plaster = tex2D(_MainTex,i.uv_MainTex).rgb * _Color.rgb;
            float2 mossUv = i.worldPos.xy * .53 + float2(.17,.43);
            fixed3 scan = tex2D(_MossColor,mossUv).rgb;
            half ao = tex2D(_MossOcclusion,mossUv).r;

            // Corners, drainpipes and rooting points carry the wet band higher than dry bays.
            float seep = max(saturate(1-abs(abs(x)-13.55)*.83),saturate(1-abs(abs(x)-2.30)*.88)*.67);
            float dampHeight = .36 + seep*.82 + (scan.g-.14)*1.54;
            half moss = exteriorFace * (1-smoothstep(dampHeight-.17,dampHeight+.24,height)) *
                saturate(.48+scan.g*1.65);
            float runoffWidth = .09 + (1-ao)*.28;
            half runoff = (1-smoothstep(.035,runoffWidth,abs(abs(x)-13.49))) *
                smoothstep(.37,1.05,height) * (.23 + (1-ao)*.37);
            float bay = clamp(round(abs(x)/3.57),1,3)*3.57;
            float sillEdge = abs(abs(abs(x)-bay)-.94);
            half sillRunoff = (1-smoothstep(.04,.20+(1-ao)*.21,sillEdge)) *
                step(height,1.50) * smoothstep(.39,1.24,height) * (.12+(1-ao)*.35);

            o.Albedo = lerp(plaster * (1-exteriorFace*max(runoff,sillRunoff)),scan * fixed3(.64,.75,.66),moss);
            o.Normal = normalize(lerp(UnpackNormal(tex2D(_BumpMap,i.uv_MainTex)),
                UnpackNormal(tex2D(_MossNormal,mossUv)),moss));
            half plasterGloss = tex2D(_MetallicGlossMap,i.uv_MainTex).a * .71;
            o.Smoothness = lerp(plasterGloss,(1-tex2D(_MossRoughness,mossUv).r)*.73,moss);
            o.Occlusion = lerp(1,ao,moss);
            o.Metallic = 0;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Standard"
}
