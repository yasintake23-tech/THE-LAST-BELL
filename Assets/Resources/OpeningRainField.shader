Shader "TheLastBell/Opening Rain Field"
{
    // Billboard rain ribbons. Sub-millimetre quads used to rasterise to single
    // bright pixels, which is what made the drive shot look like it was covered
    // in white salt. The ribbons are now wider, longer and far more translucent,
    // with the alpha and brightness falling off across their width.
    Properties { _RainTime ("Time", Float)=0 }
    SubShader {
        Tags { "Queue"="Transparent+1" "RenderType"="Transparent" }
        ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _RainTime;
            struct app { float4 vertex:POSITION; float2 uv:TEXCOORD0; float2 seed:TEXCOORD1; };
            struct varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float seed:TEXCOORD1; };
            varying vert(app v){
                varying o;
                float seed=v.seed.x;
                float t=frac(_RainTime*(.62+seed*.41)+seed);
                // Cycle inside the visible air volume above the road instead of
                // sweeping the ribbon through the asphalt.
                v.vertex.y-=t*2.4;
                v.vertex.x+=t*.10;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                o.seed=seed;
                return o;
            }
            fixed4 frag(varying i):SV_Target {
                // Soft edges across the ribbon: a hairline quad would alias into
                // a dot, a feathered one reads as falling water.
                float across=sin(saturate(i.uv.x)*3.14159);
                float along=sin(saturate(i.uv.y)*3.14159);
                float alpha=along*across*(.085+.055*i.seed);
                fixed3 c=lerp(fixed3(.60,.68,.75),fixed3(.72,.79,.84),i.seed);
                return fixed4(c,alpha);
            }
            ENDCG
        }
    }
}
