Shader "TheLastBell/Cinematic Rain Glass"
{
    Properties {
        _Color ("Frost tint", Color) = (.23,.34,.43,.40)
        _RainTime ("Authored timeline", Float) = 0
    }
    SubShader {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" }
        ZWrite Off
        Cull Back
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            fixed4 _Color;
            float _RainTime;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex);o.uv=mul(unity_ObjectToWorld,v.vertex).xy;return o; }
            float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float runoff(float2 uv, float scale) {
                float2 grid=uv*float2(scale,scale*.19);
                float column=floor(grid.x);
                float seed=hash(float2(column,scale));
                // Each channel accumulates, accelerates, then stalls independently.
                float phase=_RainTime*(.52+seed*.78)+6.28*seed;
                grid.y+=phase-.77*sin(phase)+seed*7;
                grid.x+=.045*sin(uv.y*24+seed*83);
                float2 cell=floor(grid);
                float2 local=frac(grid);
                float r=hash(cell+scale);
                float dx=abs(local.x-.22-.56*r-.048*sin(local.y*8+seed*13));
                float trail=(1-smoothstep(.025,.11,dx))*smoothstep(.05,.22,local.y)*(1-smoothstep(.7,.97,local.y));
                float bead=1-smoothstep(.07,.19,length(float2(dx,(local.y-.21)*1.5)));
                return max(trail*.48,bead)*step(.28,r);
            }
            fixed4 frag(v2f i):SV_Target {
                float r=runoff(i.uv,48)+runoff(i.uv+float2(.17,.31),83)*.52;
                float2 uv=i.uv;
                float2 micro=uv*132;
                float2 offset=frac(micro)-.23-.54*float2(hash(floor(micro)),hash(floor(micro)+.47));
                float seed=hash(floor(micro)+31);
                float bead=(1-smoothstep(.035,.18,length(offset)))*step(.69,seed);
                float frost=.46+.23*sin(9*uv.y+3*sin(4*uv.x))+.15*sin(14*uv.x+5*uv.y);
                #if !defined(SHADER_API_MOBILE)
                r+=.31*runoff(uv+float2(.04,.75),121);
                frost+=.16*hash(floor(uv*390));
                #endif
                r+=bead*.44;
                // World-space variation avoids repeating one sheet of rain on every pane.
                float fog=.44+.35*frost-.19*saturate(r);
                float2 haze=(uv-float2(0,1.96))*float2(.6,1.3);
                float scatter=exp2(-dot(haze,haze));
                fixed3 c=lerp(_Color.rgb*.66,float3(.66,.79,.86),saturate(r)*.79);
                return fixed4(c+float3(.045,.079,.115)*scatter*frost,saturate(_Color.a*fog/.4+r*.38));
            }
            ENDCG
        }
    }
    Fallback Off
}
