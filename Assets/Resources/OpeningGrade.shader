Shader "TheLastBell/Opening Grade"
{
    // Multi-pass cinematic finishing chain for the realtime opening.
    //
    // 0  surface setup       linear depth, view normal, wetness and luminance
    // 1  screen reflections  depth-marched reflection on wet ground and glazing
    // 2  atmosphere          height fog with sun in-scattering, marched at 1/4 res
    // 3  bloom prefilter     soft-knee threshold with Karis average
    // 4  bloom downsample    4-tap box chain
    // 5  bloom upsample      tent filter, additive
    // 6  anamorphic streak   wide horizontal glare on the brightest mips
    // 7  composite           reflections, wet specular, haze, tonemap, grade
    //
    // Every stage is separable so the driver can drop stages on mobile without
    // changing the look of the ones that remain.
    Properties
    {
        _MainTex ("Scene", 2D) = "white" {}
        _BloomTex ("Bloom", 2D) = "black" {}
        _SsrTex ("Reflections", 2D) = "black" {}
        _FogTex ("Atmosphere", 2D) = "black" {}
        _SetupTex ("Surface", 2D) = "black" {}
        _Drive ("Drive", Float) = 0
        _Occlusion ("Contact strength", Float) = .4
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"

        sampler2D _MainTex, _BloomTex, _SsrTex, _FogTex, _SetupTex;
        sampler2D _CameraDepthTexture, _CameraDepthNormalsTexture;
        float4 _MainTex_TexelSize;
        float4 _SunDir;
        float4 _SunColor;
        float4 _HazeColor;
        float _Drive, _Occlusion, _BloomThreshold, _BloomKnee, _BloomIntensity;
        float _Exposure, _Tonemap, _Saturation, _Contrast;
        float _Vignette, _Grain, _Aberration, _HazeStrength, _WarmShift;
        float _ReflectionStrength, _ReflectionThickness, _Wetness, _WetGloss;
        float _FogDensity, _FogHeight, _FogFalloff, _SunScatter, _Atmosphere;

        float hash12 (float2 p)
        {
            float3 p3 = frac(float3(p.xyx) * .1031);
            p3 += dot(p3, p3.yzx + 33.33);
            return frac((p3.x + p3.y) * p3.z);
        }

        float valueNoise (float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            f = f * f * (3 - 2 * f);
            float a = hash12(i);
            float b = hash12(i + float2(1, 0));
            float c = hash12(i + float2(0, 1));
            float d = hash12(i + float2(1, 1));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }

        float fbm (float2 p)
        {
            return valueNoise(p) * .55 + valueNoise(p * 2.03) * .28 + valueNoise(p * 4.11) * .17;
        }

        // Depth buffers are stored bottom-up on some platforms while the colour
        // target is top-down; sampling them with the colour UV shifts the whole
        // grade by one row and breaks contact darkening on Windows.
        float2 depthUv (float2 uv)
        {
            #if UNITY_UV_STARTS_AT_TOP
            if (_MainTex_TexelSize.y < 0) uv.y = 1 - uv.y;
            #endif
            return uv;
        }

        float3 viewPosition (float2 uv, float eye)
        {
            float2 ndc = uv * 2 - 1;
            float tanHalf = 1.0 / max(unity_CameraProjection[1][1], 1e-4);
            float aspect = unity_CameraProjection[1][1] / max(unity_CameraProjection[0][0], 1e-4);
            return float3(ndc.x * tanHalf * aspect * eye, ndc.y * tanHalf * eye, -eye);
        }

        float3 aces (float3 x)
        {
            const float a = 2.51, b = .03, c = 2.43, d = .59, e = .14;
            return saturate((x * (a * x + b)) / (x * (c * x + d) + e));
        }
        ENDCG

        // ---------------------------------------------------------------- setup
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            half4 frag (v2f_img i) : SV_Target
            {
                float depth; float3 normal;
                DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, depthUv(i.uv)), depth, normal);
                float eye = depth * _ProjectionParams.z;
                float up = saturate(normal.y);
                // Large-scale puddling on flat ground, fine speckle on everything
                // else: the mask the composite and the reflections both read.
                float basin = fbm(i.uv * float2(5.0, 2.4) + float2(3.1, 7.7));
                float wet = saturate(up * up * (basin * 1.35 - .18)) * _Wetness;
                float lum = dot(tex2D(_MainTex, i.uv).rgb, float3(.2126, .7152, .0722));
                return half4(saturate(eye / max(_ProjectionParams.z, 1)), up, wet, saturate(lum));
            }
            ENDCG
        }

        // ---------------------------------------------------------- reflections
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            half4 frag (v2f_img i) : SV_Target
            {
                float4 setup = tex2D(_SetupTex, i.uv);
                float wet = setup.b;
                if (wet < .02) return half4(0, 0, 0, 0);

                float eye = setup.r * _ProjectionParams.z;
                float depth; float3 normal;
                DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, depthUv(i.uv)), depth, normal);
                normal = normalize(normal);

                float3 origin = viewPosition(i.uv, eye) + normal * .02;
                float3 incident = normalize(origin);
                float3 ray = reflect(incident, normal);
                float3 stride = ray * .55;
                float3 pos = origin;
                float thickness = _ReflectionThickness;

                for (int tap = 0; tap < 24; tap++)
                {
                    pos += stride * (1.0 + tap * .085);
                    float4 clip = mul(unity_CameraProjection, float4(pos, 1));
                    if (clip.w <= .01) break;
                    float2 suv = clip.xy / clip.w * .5 + .5;
                    // Colour and depth are flipped together, so the hit test stays
                    // consistent whichever orientation the platform reports.
                    suv = depthUv(suv);
                    if (suv.x < 0 || suv.x > 1 || suv.y < 0 || suv.y > 1) break;
                    float sceneEye = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, suv));
                    float delta = sceneEye + pos.z;
                    if (delta > .02 && delta < thickness)
                    {
                        // Fade at the screen edge and with distance so the march
                        // cannot paint a hard line where it gave up.
                        float2 edge = smoothstep(0, .12, suv) * smoothstep(0, .12, 1 - suv);
                        float fade = edge.x * edge.y * saturate(1 - tap / 24.0);
                        float3 hit = tex2D(_MainTex, suv).rgb;
                        return half4(hit * fade * wet * _ReflectionStrength, fade * wet);
                    }
                }
                return half4(0, 0, 0, 0);
            }
            ENDCG
        }

        // ------------------------------------------------------------ atmosphere
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            half4 frag (v2f_img i) : SV_Target
            {
                float eye = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, depthUv(i.uv)));
                float3 view = viewPosition(i.uv, min(eye, 260));
                float3 world = mul(unity_CameraToWorld, float4(view, 1)).xyz;
                float3 cameraPos = _WorldSpaceCameraPos;
                float3 toSurface = world - cameraPos;
                float span = length(toSurface);
                float3 dir = toSurface / max(span, 1e-4);
                float3 sun = normalize(_SunDir.xyz);

                // Henyey-Greenstein stand-in: forward scatter keeps the sun side
                // of the rain brighter without a second light pass.
                float phase = .35 + .65 * pow(saturate(dot(dir, sun) * .5 + .5), 2.4);
                float3 scattering = _SunColor.rgb * phase * _SunScatter + _HazeColor.rgb * .55;

                float optical = 0;
                float travelled = 0;
                float stepSize = span / 10.0;
                for (int step = 0; step < 10; step++)
                {
                    float3 samplePos = cameraPos + dir * (travelled + stepSize * .5);
                    float height = max(samplePos.y - _FogHeight, 0);
                    float density = _FogDensity * exp(-height * _FogFalloff);
                    density *= .72 + .56 * fbm(samplePos.xz * .035 + _Time.y * .01);
                    // Thicken toward the horizon so the panorama and the ground
                    // meet in haze instead of a hard, visibly distorted seam.
                    density *= 1.0 + 1.45 * saturate(1.0 - abs(dir.y));
                    optical += density * stepSize;
                    travelled += stepSize;
                }

                float transmittance = exp(-optical);
                return half4(scattering * (1 - transmittance), saturate(transmittance));
            }
            ENDCG
        }

        // -------------------------------------------------------- bloom prefilter
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            half4 frag (v2f_img i) : SV_Target
            {
                float2 texel = _MainTex_TexelSize.xy;
                float3 c = 0;
                float weight = 0;
                // Karis average stops a single specular pixel from flickering the
                // whole bloom pyramid.
                for (int y = -1; y <= 1; y += 2)
                {
                    for (int x = -1; x <= 1; x += 2)
                    {
                        float3 s = tex2D(_MainTex, i.uv + float2(x, y) * texel * .5).rgb;
                        float l = max(dot(s, float3(.2126, .7152, .0722)), 1e-4);
                        c += s * (1.0 / l);
                        weight += 1.0 / l;
                    }
                }
                c /= max(weight, 1e-4);
                float lum = dot(c, float3(.2126, .7152, .0722));
                float soft = saturate((lum - _BloomThreshold + _BloomKnee) / max(2 * _BloomKnee, 1e-4));
                float contribution = max(soft * soft * _BloomKnee, max(lum - _BloomThreshold, 0)) / max(lum, 1e-4);
                return half4(c * contribution, 1);
            }
            ENDCG
        }

        // ----------------------------------------------------- bloom downsample
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            half4 frag (v2f_img i) : SV_Target
            {
                float2 t = _MainTex_TexelSize.xy;
                float3 sum = tex2D(_MainTex, i.uv + float2(-t.x, -t.y)).rgb;
                sum += tex2D(_MainTex, i.uv + float2(t.x, -t.y)).rgb;
                sum += tex2D(_MainTex, i.uv + float2(-t.x, t.y)).rgb;
                sum += tex2D(_MainTex, i.uv + float2(t.x, t.y)).rgb;
                return half4(sum * .25, 1);
            }
            ENDCG
        }

        // ------------------------------------------------------- bloom upsample
        Pass
        {
            Blend One One
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            half4 frag (v2f_img i) : SV_Target
            {
                float2 t = _MainTex_TexelSize.xy * 1.15;
                float3 sum = tex2D(_MainTex, i.uv).rgb * .25;
                sum += tex2D(_MainTex, i.uv + float2(-t.x, 0)).rgb * .125;
                sum += tex2D(_MainTex, i.uv + float2(t.x, 0)).rgb * .125;
                sum += tex2D(_MainTex, i.uv + float2(0, -t.y)).rgb * .125;
                sum += tex2D(_MainTex, i.uv + float2(0, t.y)).rgb * .125;
                sum += tex2D(_MainTex, i.uv + float2(-t.x, -t.y)).rgb * .0625;
                sum += tex2D(_MainTex, i.uv + float2(t.x, -t.y)).rgb * .0625;
                sum += tex2D(_MainTex, i.uv + float2(-t.x, t.y)).rgb * .0625;
                sum += tex2D(_MainTex, i.uv + float2(t.x, t.y)).rgb * .0625;
                return half4(sum, 1);
            }
            ENDCG
        }

        // ------------------------------------------------------ anamorphic streak
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            half4 frag (v2f_img i) : SV_Target
            {
                float2 t = float2(_MainTex_TexelSize.x, 0);
                float3 sum = tex2D(_MainTex, i.uv).rgb * .28;
                sum += (tex2D(_MainTex, i.uv + t * 4).rgb + tex2D(_MainTex, i.uv - t * 4).rgb) * .18;
                sum += (tex2D(_MainTex, i.uv + t * 12).rgb + tex2D(_MainTex, i.uv - t * 12).rgb) * .09;
                sum += (tex2D(_MainTex, i.uv + t * 26).rgb + tex2D(_MainTex, i.uv - t * 26).rgb) * .04;
                return half4(sum, 1);
            }
            ENDCG
        }

        // -------------------------------------------------------------- composite
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            half4 frag (v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float2 centred = uv - .5;
                float edge = dot(centred, centred);

                float4 setup = tex2D(_SetupTex, uv);
                float eye = setup.r * _ProjectionParams.z;
                float wet = setup.b;

                float depth; float3 normal;
                DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, depthUv(uv)), depth, normal);

                // Lateral chromatic fringing only grows towards the frame edge.
                float2 fringe = centred * edge * _Aberration;
                float3 c;
                c.r = tex2D(_MainTex, uv + fringe).r;
                c.g = tex2D(_MainTex, uv).g;
                c.b = tex2D(_MainTex, uv - fringe).b;

                // ---- wet ground: ripple normal, puddle darkening, sun glint ----
                if (wet > .001)
                {
                    float2 rippleUv = uv * float2(7.0, 26.0) + float2(0, _Time.y * 1.7);
                    float2 ripple = float2(fbm(rippleUv), fbm(rippleUv + 19.3)) * 2 - 1;
                    float3 surfaceNormal = normalize(normal + float3(ripple.x, 0, ripple.y) * wet * .42);
                    float3 viewPos = viewPosition(uv, eye);
                    float3 worldPos = mul(unity_CameraToWorld, float4(viewPos, 1)).xyz;
                    float3 toEye = normalize(_WorldSpaceCameraPos - worldPos);
                    float3 halfVector = normalize(normalize(_SunDir.xyz) + toEye);
                    float glint = pow(saturate(dot(surfaceNormal, halfVector)), _WetGloss) * wet;
                    c *= lerp(1.0, .70, wet * .55);
                    c += _SunColor.rgb * glint * .9;
                }

                // ---- reflections ----
                float4 reflection = tex2D(_SsrTex, uv);
                c = lerp(c, c * .55 + reflection.rgb, saturate(reflection.a));

                // ---- atmosphere ----
                float4 fog = tex2D(_FogTex, uv);
                c = c * lerp(1.0, fog.a, _Atmosphere) + fog.rgb * _Atmosphere;

                // ---- bloom and glare ----
                c += tex2D(_BloomTex, uv).rgb * _BloomIntensity;

                // ---- interior depth of field ----
                // The room shot racks focus on the phone receiver; the window and
                // the street behind it fall into a soft bokeh. Zero when driving.
                if (_Dof > .001)
                {
                    float coc = smoothstep(.12, 1.0, saturate(abs(depth - _FocusDepth) / max(.05, _FocusRange))) * _Dof;
                    float2 br = abs(_MainTex_TexelSize.xy) * clamp(20 / max(1, eye), 2, 9) * coc;
                    float3 blur = tex2D(_MainTex, uv + float2(br.x, 0)).rgb
                                + tex2D(_MainTex, uv - float2(br.x, 0)).rgb
                                + tex2D(_MainTex, uv + float2(0, br.y)).rgb
                                + tex2D(_MainTex, uv - float2(0, br.y)).rgb
                                + tex2D(_MainTex, uv + br * .7).rgb
                                + tex2D(_MainTex, uv - br * .7).rgb;
                    c = lerp(c, blur / 6, coc);
                }

                c *= _Exposure;
                #if defined(UNITY_COLORSPACE_GAMMA)
                c = saturate(c);
                #endif
                c = lerp(c, aces(c), _Tonemap);

                float lum = dot(c, float3(.2126, .7152, .0722));
                c = lerp(lum.xxx, c, _Saturation * lerp(.92, .89, _Drive));
                c = lerp(c, c * c * (3 - 2 * saturate(c)), _Contrast);
                // Cool the shadows and keep a little warmth in the highlights.
                c += float3(-.012, .004, .022) * (1 - saturate(lum * 2.2)) * _WarmShift;
                c *= lerp(float3(1.015, 1.0, .99), float3(.99, 1.0, 1.025), _Drive);

                // ---- contact darkening from the depth/normal buffer ----
                float2 radius = abs(_MainTex_TexelSize.xy) * clamp(12 / max(1, eye), 2, 7);
                float occ = 0;
                for (int s = 0; s < 4; s++)
                {
                    float2 offset = s == 0 ? float2(radius.x, 0) : s == 1 ? float2(-radius.x, 0)
                                  : s == 2 ? float2(0, radius.y) : float2(0, -radius.y);
                    float d; float3 n;
                    DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, depthUv(uv + offset)), d, n);
                    float delta = (depth - d) * _ProjectionParams.z;
                    occ += smoothstep(.018, .065, delta) * (1 - smoothstep(.17, .48, delta))
                         * lerp(.55, 1, 1 - saturate(dot(normal, n)));
                }
                c *= 1 - saturate(occ * .25 * _Occlusion * (1 - smoothstep(10, 28, eye)));

                float vignette = 1 - _Vignette * smoothstep(.16, .88, length(centred) * 1.38);
                c *= vignette;

                float grain = hash12(uv * _ScreenParams.xy + frac(_Time.y * .37) * 311.7) - .5;
                c += grain * _Grain * (.28 + .72 * saturate(lum));

                #if defined(UNITY_COLORSPACE_GAMMA)
                c = saturate(c);
                #endif
                return half4(c, 1);
            }
            ENDCG
        }
    }
}
