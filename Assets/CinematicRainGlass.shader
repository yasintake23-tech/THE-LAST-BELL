Shader "TheLastBell/Cinematic Rain Glass"
{
    // Rain-soaked glazing. The previous build sampled a 132 cells/metre bead
    // field plus three runoff octaves; at 1080p that rasterises to 1-2 px white
    // salt-and-pepper over the whole windscreen and hid the world behind it.
    // This version keeps the pane clear: coarse translucent drops with vertical
    // tails, slow condensation bands and a restrained optical highlight.
    Properties {
        _Color ("Frost tint", Color) = (.23,.34,.43,.40)
        _MainTex ("Condensation scan", 2D) = "white" {}
        _RainTime ("Authored timeline", Float) = 0
        _DropDensity ("Drop density", Range(0,1)) = .55
        _WiperPeriod ("Authored wiper period", Float) = 1.8
        _Haze ("Grazing haze", Range(0,1)) = .55
        // 0 on fixed windows, 1 on glass an articulated wiper actually sweeps.
        _WipeStrength ("Wiper sweep", Range(0,1)) = 0
        // Sweep coordinates are normalised viewport fractions: the driving
        // camera is fixed to the car, so the pane keeps a stable screen region.
        _WipeCenter ("Sweep centre (viewport)", Float) = .5
        _WipeSpan ("Sweep width (viewport)", Float) = .76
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
            sampler2D _MainTex;
            float _RainTime, _DropDensity, _WiperPeriod, _Haze;
            float _WipeStrength, _WipeCenter, _WipeSpan;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct v2f {
                float4 pos:SV_POSITION;
                float2 uv:TEXCOORD0;
                float2 tile:TEXCOORD1;
                float3 normal:TEXCOORD2;
                float3 view:TEXCOORD3;
            };

            float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }

            v2f vert(appdata v) {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
                float3 n=normalize(UnityObjectToWorldNormal(v.normal));
                // The pane is a vertical plane in this project (Z up in the
                // authoring scene, so a pane normal lies in Unity's XZ plane).
                // Pick the horizontal tangent from the dominant normal axis so
                // runoff always runs downward in world metres.
                o.uv=abs(n.x)>abs(n.z)?float2(w.z,w.y):float2(w.x,w.y);
                o.tile=v.uv;
                o.normal=n;
                o.view=normalize(WorldSpaceViewDir(v.vertex));
                return o;
            }

            // One runoff layer: ~11 cm columns, so a trail covers 6-14 px at
            // windscreen distance instead of a single pixel.
            float runoff(float2 uv, float columns) {
                float2 grid=uv*float2(columns,columns*.14);
                float column=floor(grid.x);
                float seed=hash(float2(column,columns));
                float phase=_RainTime*(.38+seed*.52)+6.28*seed;
                grid.y+=phase-.77*sin(phase)+seed*7;
                grid.x+=.03*sin(uv.y*13+seed*41);
                float2 cell=floor(grid);
                float2 local=frac(grid);
                float r=hash(cell+columns);
                float dx=abs(local.x-.5-.09*sin(local.y*5.2+seed*11));
                float trail=(1-smoothstep(.02,.075,dx))*smoothstep(.04,.30,local.y)*(1-smoothstep(.62,.95,local.y));
                float bead=1-smoothstep(.13,.30,length(float2(dx,(local.y-.17)*.85)));
                return max(trail*.55,bead)*step(_DropDensity,r);
            }

            // Small, staggered drops and narrow irregular rivulets on fixed panes.
            // World metre UVs keep their apparent scale coherent through each mullion.
            float2 paneDrops(float2 uv,float2 density,float speed) {
                float2 g=uv*density;
                float col=floor(g.x);
                float seed=hash(float2(col,density.y));
                g.y+=_RainTime*speed*(.65+.70*seed)+seed*13.;
                float2 cell=floor(g);
                float2 p=frac(g);
                float rand=hash(cell+float2(31.7,19.2));
                float x=p.x-(.30+.40*hash(cell+7.13));
                x+=.035*sin(12.*p.y+rand*6.28);
                float bead=1.-smoothstep(.075,.17,length(float2(x,(p.y-.18)*1.6)));
                float tailLength=.30+.52*rand;
                float trail=(1.-smoothstep(.013,.037,abs(x)))*smoothstep(.18,.28,p.y)
                    *(1.-smoothstep(tailLength,tailLength+.12,p.y));
                float presence=step(.42,rand);
                return float2(bead,trail)*presence;
            }

            // How much water is left at sweep position x, given the cycle phase p.
            // Blades run out and back over the first 68% of the authored 1.8 s
            // cycle (build_opening.py drives the same sine), then park. Each
            // point of the pane is therefore wiped twice per stroke, and the film
            // regrows between passes instead of the whole screen flashing clear.
            float wipeWater(float x, float p) {
                const float stroke=.68;
                float u1=asin(clamp(x,0.,1.))/3.14159;
                float u2=1.-u1;
                float u=p<stroke?p/stroke:1.;
                float dt;
                if(p>=stroke)      dt=(1.-u2)*stroke+(p-stroke);
                else if(u>=u2)     dt=(u-u2)*stroke;
                else if(u>=u1)     dt=(u-u1)*stroke;
                else               dt=(u+1.-u2)*stroke+(1.-stroke);
                return saturate(1.-exp(-dt*2.6));
            }

            fixed4 frag(v2f i):SV_Target {
                float2 uv=i.uv;
                float scan=tex2D(_MainTex,i.tile).r;
                float frost=.44+.16*sin(6.5*uv.y+2.1*sin(2.4*uv.x))+.10*sin(9*uv.x+3.1*uv.y);
                frost=lerp(frost,saturate(frost*.75+scan*.35),.55);
                float r=runoff(uv,9)+runoff(uv+float2(.37,.61),17)*.45;
                #if !defined(SHADER_API_MOBILE)
                r+=.28*runoff(uv+float2(.11,.29),29);
                #endif
                // Grazing view angle is what fogs real glass; deriving it from
                // the surface normal keeps the effect on the pane and off the
                // world behind it.
                float fres=pow(1-saturate(abs(dot(normalize(i.normal),normalize(i.view)))),3.0);
                fixed3 cool=float3(.55,.66,.74);
                fixed3 c=_Color.rgb*.72+cool*(saturate(r)*.34+fres*.16*_Haze)*frost;
                // The two blades sweep together for the first 68% of the
                // authored 1.8 s cycle, so the water film clears and regrows in
                // step with the arms, sector by sector rather than all at once.
                float phase=frac(_RainTime/max(.1,_WiperPeriod));
                float sweep=saturate((i.pos.x/_ScreenParams.x-_WipeCenter+_WipeSpan*.5)/max(.05,_WipeSpan));
                sweep=lerp(1.,sweep,_WipeStrength);
                float water=lerp(1.,wipeWater(sweep,phase),_WipeStrength);
                float sweeping=step(phase,.6795);
                float blade=sin(3.14159*min(1.0,phase/.68))*sweeping;
                float under=(1.-smoothstep(.004,.026,abs(sweep-blade)))*sweeping;
                water*=(1.-under*_WipeStrength);
                r*=water;
                float alpha=(_Color.a*(.48+.28*frost+fres*.18*_Haze)+r*.16)*lerp(1.,water,.72);
                c*=lerp(1.,.90+.10*water,_WipeStrength);
                // A freshly wiped strip is optically flat, so the world behind it
                // reads sharper; the trailing edge of each blade catches the sky.
                c+=cool*(under*.10*_WipeStrength);
                // Fixed archive panes are frosted, unlike the swept windscreen.
                // The opaque-looking mist is local to glass, not a full-screen overlay.
                if(_WipeStrength<.5){
                    float2 drops=paneDrops(uv,float2(25,9),.28);
                    drops+=paneDrops(uv+float2(.37,.61),float2(43,15),.46)*.45;
                    float condensation=saturate(.34+.22*sin(uv.y*5.1+sin(uv.x*3.4))
                        +.12*sin(uv.x*8.1+uv.y*6.7)+.10*scan);
                    float beads=saturate(drops.x);
                    float rivulets=saturate(drops.y);
                    c=_Color.rgb*(.57+.16*condensation)+cool*(.04+.065*condensation+
                        .065*beads+.035*rivulets+.06*fres);
                    alpha=_Color.a*(.53+.36*condensation)+.10*beads+.045*rivulets;
                }
                return fixed4(c,saturate(alpha));
            }
            ENDCG
        }
    }
    Fallback Off
}
