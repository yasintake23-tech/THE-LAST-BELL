Shader "TheLastBell/Opening Mirror"
{
    Properties { _MainTex ("Live rear scene", 2D)="black" {} _Color ("Tint", Color)=(.78,.79,.78,1) }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Color;
            fixed4 frag(v2f_img i):SV_Target {
                float2 uv=i.uv;
                fixed3 c=tex2D(_MainTex,float2(1-uv.x,uv.y)).rgb;
                float edge=smoothstep(.0,.045,min(min(uv.x,1-uv.x),min(uv.y,1-uv.y)));
                return fixed4(c*_Color.rgb*lerp(.58,1,edge),1);
            }
            ENDCG
        }
    }
}
