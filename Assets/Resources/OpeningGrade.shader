Shader "TheLastBell/Opening Grade"
{
    Properties { _MainTex ("Scene",2D)="white" {} _Drive ("Drive",Float)=0 _Occlusion ("Contact strength",Float)=.4 }
    SubShader {
        Cull Off ZWrite Off ZTest Always
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex,_CameraDepthNormalsTexture;
            float4 _MainTex_TexelSize;
            float _Drive,_Occlusion;
            float contact(float2 uv, float2 offset,float depth,float3 normal){
                float d; float3 n;
                DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture,uv+offset),d,n);
                float delta=(depth-d)*_ProjectionParams.z;
                return smoothstep(.018,.065,delta)*(1-smoothstep(.17,.48,delta))*lerp(.55,1,1-saturate(dot(normal,n)));
            }
            fixed4 frag(v2f_img i):SV_Target {
                float3 c=tex2D(_MainTex,i.uv).rgb;
                float depth;float3 normal;
                float2 duv=i.uv;
                #if UNITY_UV_STARTS_AT_TOP
                if(_MainTex_TexelSize.y<0)duv.y=1-duv.y;
                #endif
                DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture,duv),depth,normal);
                float metres=depth*_ProjectionParams.z;
                float2 radius=abs(_MainTex_TexelSize.xy)*clamp(12/max(1,metres),2,7);
                float occ=contact(duv,float2(radius.x,0),depth,normal)+contact(duv,float2(-radius.x,0),depth,normal)
                    +contact(duv,float2(0,radius.y),depth,normal)+contact(duv,float2(0,-radius.y),depth,normal);
                #if !defined(SHADER_API_MOBILE)
                float2 diag=radius*1.28;
                float2 other=diag*float2(-1,1);
                occ=.5*(occ+contact(duv,diag,depth,normal)+contact(duv,-diag,depth,normal)
                         +contact(duv,other,depth,normal)+contact(duv,-other,depth,normal));
                #endif
                c*=1-occ*.25*_Occlusion*(1-smoothstep(10,28,metres));
                #if defined(UNITY_COLORSPACE_GAMMA)
                c=saturate(c);
                #endif
                float lum=dot(c,float3(.2126,.7152,.0722));
                c=lerp(lum.xxx,c,lerp(.92,.89,_Drive));
                c*=lerp(float3(1.02,1.00,.99),float3(.99,1.00,1.025),_Drive);
                // Restrained soft shadow contrast; calibration remains a separate effect.
                c=lerp(c,c*c*(3-2*saturate(c)),.11);
                return float4(c,1);
            }
            ENDCG
        }
    }
}
