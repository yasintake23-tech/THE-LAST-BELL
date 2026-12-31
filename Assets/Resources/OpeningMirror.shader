Shader "TheLastBell/Opening Mirror"
{
    Properties { _MainTex ("Live rear scene", 2D)="black" {} _Color ("Tint", Color)=(.78,.79,.78,1) }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Color;
            struct MirrorVaryings { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float side:TEXCOORD1; };
            MirrorVaryings vert(appdata_img v) {
                MirrorVaryings o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                // The door mirror is left of the driver. Both panes share a wide rear pass.
                o.side=step(UnityObjectToViewPos(v.vertex.xyz).x,0);
                return o;
            }
            fixed4 frag(MirrorVaryings i):SV_Target {
                float2 uv=i.uv;
                float2 centre=lerp(float2(.50,.48),float2(.715,.415),i.side);
                float2 span=lerp(float2(.77,.405),float2(.49,.52),i.side);
                fixed3 c=tex2D(_MainTex,centre+(float2(1-uv.x,uv.y)-.5)*span).rgb;
                float edge=smoothstep(.0,.045,min(min(uv.x,1-uv.x),min(uv.y,1-uv.y)));
                return fixed4(c*_Color.rgb*lerp(.58,1,edge),1);
            }
            ENDCG
        }
    }
}
