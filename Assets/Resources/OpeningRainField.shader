Shader "TheLastBell/Opening Rain Field"
{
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
            struct app { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct varying { float4 pos:SV_POSITION; float alpha:TEXCOORD0; };
            varying vert(app v){
                varying o;
                float seed=v.uv.x;
                float t=frac(_RainTime*(.68+seed*.47)+seed);
                v.vertex.y-=t*5.5;
                v.vertex.x+=t*.32;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.alpha=v.uv.y*.24*smoothstep(0,.08,t)*(1-smoothstep(.91,1,t));
                return o;
            }
            fixed4 frag(varying i):SV_Target { return fixed4(.65,.73,.78,i.alpha); }
            ENDCG
        }
    }
}
