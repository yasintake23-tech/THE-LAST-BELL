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
    // 8  occlusion           horizon AO plus sun contact shadows in one RG target
    // 9  edge reconstruction luma FXAA on the finished frame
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
        _AoTex ("Ambient occlusion and contact", 2D) = "white" {}
        _Drive ("Drive", Float) = 0
        _Occlusion ("Contact strength", Float) = .4
        _SsaoRadius ("AO radius in metres", Float) = .65
        _SsaoIntensity ("AO intensity", Float) = 1
        _ContactLength ("Contact shadow reach", Float) = .35
        _FxaaStrength ("FXAA edge strength", Float) = .72
        _Saturation ("Saturation", Float) = 1.2
        _Vibrance ("Vibrance", Float) = .45
        _Contrast ("Contrast", Float) = .11
        _WarmShift ("Split tone strength", Float) = .7
        _Dof ("Depth of field", Float) = 0
        _FocusDepth ("Focus distance", Float) = 1.35
        _FocusRange ("Focus falloff", Float) = 1.6
        _Sharpen ("Detail reconstruction", Float) = .35
        _SsrSteps ("Reflection march taps", Int) = 40
        // These uniforms are consumed by the CGINCLUDE block below. They are
        // declared here as well so a runtime material always starts from a sane
        // value instead of an uninitialised register.
        _Exposure ("Exposure", Float) = 1
        _Tonemap ("Filmic curve strength", Float) = .8
        _BloomThreshold ("Bloom threshold", Float) = .78
        _BloomKnee ("Bloom soft knee", Float) = .3
        _BloomIntensity ("Bloom intensity", Float) = .3
        _Vignette ("Vignette", Float) = .2
        _Grain ("Film grain", Float) = .005
        _Aberration ("Chromatic aberration", Float) = .0005
        _SunDir ("Sun direction", Vector) = (0, .6, .8, 0)
        _SunColor ("Sun colour", Color) = (1, .93, .84, 1)
        _SunScatter ("Sun in-scattering", Float) = .45
        _HazeColor ("Haze colour", Color) = (.55, .6, .68, 1)
        _HazeStrength ("Haze strength", Float) = .2
        _FogDensity ("Height fog density", Float) = .0025
        _FogHeight ("Height fog scale", Float) = 6
        _FogFalloff ("Height fog falloff", Float) = .08
        _Atmosphere ("Atmosphere amount", Float) = 1
        _ReflectionStrength ("Reflection strength", Float) = .8
        _ReflectionThickness ("Reflection thickness", Float) = 2
        _Wetness ("Surface wetness", Float) = .8
        _WetGloss ("Wet gloss", Float) = 80
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"

        sampler2D _MainTex, _BloomTex, _SsrTex, _FogTex, _SetupTex, _AoTex;
        sampler2D _CameraDepthTexture, _CameraDepthNormalsTexture;
        float4 _MainTex_TexelSize;
        float4 _SunDir;
        float4 _SunColor;
        float4 _HazeColor;
        float _SsaoRadius, _SsaoIntensity, _ContactLength, _FxaaStrength;
        float _Drive, _Occlusion, _BloomThreshold, _BloomKnee, _BloomIntensity;
        float _Exposure, _Tonemap, _Saturation, _Contrast, _Vibrance;
        float _Vignette, _Grain, _Aberration, _HazeStrength, _WarmShift;
        float _ReflectionStrength, _ReflectionThickness, _Wetness, _WetGloss;
        float _FogDensity, _FogHeight, _FogFalloff, _SunScatter, _Atmosphere;
        float _Dof, _FocusDepth, _FocusRange, _Sharpen;
        int _SsrSteps;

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

        // Loop-safe taps. Implicit-derivative sampling inside a march makes the
        // compiler unroll the whole loop, so the marches take explicit LOD 0.
        float4 texLod (sampler2D tex, float2 uv)
        {
            return tex2Dlod(tex, float4(uv, 0, 0));
        }

        float sceneEyeDepth (float2 uv)
        {
            return LinearEyeDepth(tex2Dlod(_CameraDepthTexture, float4(uv, 0, 0)).r);
        }

        float3 viewPosition (float2 uv, float eye)
        {
            float2 ndc = uv * 2 - 1;
            float tanHalf = 1.0 / max(unity_CameraProjection[1][1], 1e-4);
            float aspect = unity_CameraProjection[1][1] / max(unity_CameraProjection[0][0], 1e-4);
            return float3(ndc.x * tanHalf * aspect * eye, ndc.y * tanHalf * eye, -eye);
        }

        // World-space puddle mask: no swimming screen-space noise and no wet
        // highlights on walls, glass, UI or sky. Depth is in metres.
        float surfaceWet(float2 uv, float eye, float3 viewNormal)
        {
            if (_Wetness < .001 || eye >= _ProjectionParams.z * .995 || eye <= .001) return 0;
            float3 worldNormal = normalize(mul((float3x3)unity_CameraToWorld, viewNormal));
            float up = smoothstep(.70, .96, worldNormal.y);
            if (up < .001) return 0;
            float3 world = mul(unity_CameraToWorld, float4(viewPosition(uv, eye), 1)).xyz;
            float basin = valueNoise(world.xz * .19);
            return up * smoothstep(.32, .72, basin) * _Wetness;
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
                float depth = 0; float3 normal = float3(0, 0, 1);
                DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, depthUv(i.uv)), depth, normal);
                float eye = sceneEyeDepth(depthUv(i.uv));
                float up = saturate(mul((float3x3)unity_CameraToWorld, normal).y);
                float wet = surfaceWet(i.uv, eye, normal);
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
                float eye = sceneEyeDepth(depthUv(i.uv));
                if (eye >= _ProjectionParams.z * .995 || setup.b < .02) return half4(0, 0, 0, 0);
                float depth = 0; float3 normal = float3(0, 0, 1);
                DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, depthUv(i.uv)), depth, normal);
                normal = normalize(normal);
                float wet = surfaceWet(i.uv, eye, normal);
                if (wet < .02) return half4(0, 0, 0, 0);
                float3 origin = viewPosition(i.uv, eye) + normal * .04;
                float3 incident = normalize(origin);
                float3 ray = reflect(incident, normal);
                float3 stride = ray * .55;
                float3 pos = origin;
                float thickness = min(_ReflectionThickness, .12 + eye * .018);

                // 40 taps on desktop, 22 on mobile. The bound has to be a compile
                // time constant: a dynamic loop count is rejected by the shader
                // model 3.0 targets this pass compiles to on D3D.
                #if defined(SHADER_API_MOBILE)
                const int tapCount = 22;
                #else
                const int tapCount = 40;
                #endif
                for (int tap = 0; tap < tapCount; tap++)
                {
                    // The reduced mobile profiles ask for fewer taps than the
                    // platform ceiling; stop rather than march the full budget.
                    if (tap >= _SsrSteps) return half4(0, 0, 0, 0);
                    pos += stride * (1.0 + tap * .085);
                    float4 clip = mul(unity_CameraProjection, float4(pos, 1));
                    if (clip.w <= .01) break;
                    float2 suv = clip.xy / clip.w * .5 + .5;
                    if (suv.x < 0 || suv.x > 1 || suv.y < 0 || suv.y > 1) break;
                    // Only the depth buffer needs the flip: the colour tap stays in
                    // the orientation i.uv already has, otherwise the reflected
                    // sample comes from the mirrored row on D3D.
                    float sceneEye = sceneEyeDepth(depthUv(suv));
                    float delta = sceneEye + pos.z;
                    if (sceneEye < _ProjectionParams.z * .995 && delta > .02 && delta < thickness)
                    {
                        // Fade at the screen edge and with distance so the march
                        // cannot paint a hard line where it gave up.
                        float2 edge = smoothstep(0, .12, suv) * smoothstep(0, .12, 1 - suv);
                        float fade = edge.x * edge.y * saturate(1 - tap / max(1.0, (float)_SsrSteps));
                        float3 hit = max(texLod(_MainTex, suv).rgb, 0);
                        return half4(hit * saturate(_ReflectionStrength), fade * wet);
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
                float3 viewRay = viewPosition(i.uv, min(eye, 260));
                float3 world = mul(unity_CameraToWorld, float4(viewRay, 1)).xyz;
                float3 cameraPos = _WorldSpaceCameraPos;
                float3 toSurface = world - cameraPos;
                float span = length(toSurface);
                float3 dir = toSurface / max(span, 1e-4);
                float3 sun = normalize(_SunDir.xyz);

                // Henyey-Greenstein stand-in: forward scatter keeps the sun side
                // of the rain brighter without a second light pass.
                float phase = .35 + .65 * pow(saturate(dot(dir, sun) * .5 + .5), 2.4);
                // _HazeStrength is the haze colour's weight, not a multiplier of the
                // finished fog: driving it from the profile used to do nothing at all
                // because this line ignored it and hard-coded .55.
                float3 scattering = _SunColor.rgb * phase * _SunScatter + _HazeColor.rgb * _HazeStrength;

                float optical = 0;
                float travelled = 0;
                float stepSize = span / 10.0;
                for (int fogStep = 0; fogStep < 10; fogStep++)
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
                float eye = sceneEyeDepth(depthUv(uv));
                float depth = 0; float3 normal = float3(0, 0, 1);
                DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, depthUv(uv)), depth, normal);
                float wet = surfaceWet(uv, eye, normal);
                // Reject low-resolution effects across foreground/background edges.
                float agreement = 1 - smoothstep(.06, .28, abs(setup.r * _ProjectionParams.z - eye) / max(eye, 1.0));
                float solid = eye < _ProjectionParams.z * .995 ? 1.0 : 0.0;

                // Lateral chromatic fringing only grows towards the frame edge.
                float2 fringe = centred * edge * _Aberration;
                float3 raw = tex2D(_MainTex, uv).rgb;
                float3 c = raw;
                if (_Aberration > .00001)
                {
                    c.r = tex2D(_MainTex, uv + fringe).r;
                    c.b = tex2D(_MainTex, uv - fringe).b;
                }

                // ---- wet ground: ripple normal, puddle darkening, sun glint ----
                float2 rippleShift = float2(0, 0);
                if (wet > .001)
                {
                    float3 viewPos = viewPosition(uv, eye);
                    float3 worldPos = mul(unity_CameraToWorld, float4(viewPos, 1)).xyz;
                    float2 rippleUv = worldPos.xz * .85 + float2(0, _Time.y * .9);
                    float2 ripple = float2(valueNoise(rippleUv), valueNoise(rippleUv + 19.3)) * 2 - 1;
                    rippleShift = ripple * wet * float2(.0018, .0012);
                    float3 worldNormal = normalize(mul((float3x3)unity_CameraToWorld, normal));
                    float3 surfaceNormal = normalize(worldNormal + float3(ripple.x, 0, ripple.y) * wet * .09);
                    float3 toEye = normalize(_WorldSpaceCameraPos - worldPos);
                    float3 halfVector = normalize(normalize(_SunDir.xyz) + toEye);
                    float fresnel = .04 + .96 * pow(1 - saturate(dot(surfaceNormal, toEye)), 5);
                    float glint = pow(saturate(dot(surfaceNormal, halfVector)), _WetGloss) * wet * fresnel;
                    // Wet asphalt is far darker than the dry scan it is built from: the
                    // water film absorbs the diffuse and returns the light as specular,
                    // so a .70 floor kept the road reading as pale concrete under rain.
                    c *= lerp(1.0, .76, wet * .65);
                    c += min(_SunColor.rgb * glint * .45, .18);
                }

                // ---- reflections ----
                // Rain ripples displace the reflection so puddles bend the world
                // instead of behaving like a flat mirror.
                float4 reflection = tex2D(_SsrTex, uv + rippleShift);
                // A reflected building is as bright as the sky it stands against, so the
                // blend keeps more of the mirrored value than of the surface underneath.
                c = lerp(c, reflection.rgb, saturate(reflection.a * wet * agreement * .55));

                // ---- atmosphere ----
                float4 fog = tex2D(_FogTex, uv);
                float fogWeight = _Atmosphere * agreement;
                c = c * lerp(1.0, fog.a, fogWeight) + fog.rgb * fogWeight;

                // ---- interior depth of field ----
                // The room shot racks focus on the phone receiver; the window and
                // the street behind it fall into a soft bokeh. Zero when driving.
                // depth is the normalised 0..1 buffer value while _FocusDepth is in
                // metres, so the circle of confusion is measured from eye depth;
                // comparing the two directly resolved to the same ~.5 blur for every
                // pixel and cost the room shot all of its detail.
                if (_Dof > .001)
                {
                    float coc = smoothstep(.12, 1.0, saturate(abs(eye - _FocusDepth) / max(.05, _FocusRange))) * _Dof;
                    // A 4-tap cross at this radius reads as a double image on the
                    // window mullions, so the blur is a Vogel spiral: 16 taps fill
                    // the aperture disc evenly and the centre is weighted up so
                    // in-focus edges keep their bite.
                    float2 texel = abs(_MainTex_TexelSize.xy);
                    float radius = coc * 26.0;
                    float spin = hash12(uv * 91.7) * 6.2831;
                    float3 blur = 0;
                    float total = 0;
                    for (int tap = 0; tap < 16; tap++)
                    {
                        float r = sqrt((tap + .5) / 16.0);
                        float a = spin + tap * 2.39996;
                        float2 offset = float2(cos(a), sin(a)) * r * radius * texel;
                        float weight = 1.0 - .55 * r;
                        blur += tex2D(_MainTex, uv + offset).rgb * weight;
                        total += weight;
                    }
                    c = lerp(c, blur / max(total, 1e-4), coc);
                }

                // ---- bloom and glare ----
                // After the lens blur so window highlights stay crisp where they are
                // in focus and only the defocused background glows.
                c += tex2D(_BloomTex, uv).rgb * _BloomIntensity;

                // ---- detail reconstruction ----
                // The half/quarter-res chain and the FXAA tail both soften fine
                // structure, which is what made the street read as blurred and
                // featureless. A light unsharp pass on the linear HDR colour puts
                // the brickwork, paint and foliage edges back before tonemapping.
                if (_Sharpen > .001)
                {
                    float2 texel = abs(_MainTex_TexelSize.xy);
                    float3 around = (
                        tex2D(_MainTex, uv + float2(texel.x, 0)).rgb +
                        tex2D(_MainTex, uv - float2(texel.x, 0)).rgb +
                        tex2D(_MainTex, uv + float2(0, texel.y)).rgb +
                        tex2D(_MainTex, uv - float2(0, texel.y)).rgb) * .25;
                    // Compare raw neighbours with the raw centre, never with
                    // tonemapped/fogged/reflected colour: that amplifies lighting
                    // discontinuities into white speckles and duplicate glyphs.
                    float3 detail = clamp(raw - around, -.045, .045);
                    c = max(c + detail * _Sharpen * agreement, 0);
                }

                c *= _Exposure;
                #if defined(UNITY_COLORSPACE_GAMMA)
                c = saturate(c);
                #endif
                // Preserve detail and hue in HDR practical highlights; never mix clipped raw HDR at full brightness.
                float shoulder = smoothstep(.72, 1.8, max(c.r,max(c.g,c.b)));
                c = lerp(c, aces(c), max(_Tonemap,shoulder));

                float lum = dot(c, float3(.2126, .7152, .0722));
                // Vibrance: lift the chroma of near-neutral pixels far more than of
                // already-saturated ones, so a rain-washed street keeps its colour
                // without the neon look a flat saturation boost gives.
                float chroma = max(max(c.r, c.g), c.b) - min(min(c.r, c.g), c.b);
                float vibrance = 1 + _Vibrance * (1 - saturate(chroma * 3.2));
                c = max(lerp(lum.xxx, c, _Saturation * vibrance), 0);
                float3 curve = saturate(c);
                c = lerp(c, curve * curve * (3 - 2 * curve) + max(c - 1, 0), _Contrast);
                // Three-way split tone: cold shade against warm light, applied as a
                // multiplicative tint so black stays black instead of turning milky.
                float shade = 1 - smoothstep(.02, .36, lum);
                float light = smoothstep(.20, .80, lum);
                c *= lerp(float3(1, 1, 1), float3(.87, .97, 1.15), shade * _WarmShift);
                c *= lerp(float3(1, 1, 1), float3(1.09, 1.0, .89), light * _WarmShift);
                c *= lerp(float3(1.015, 1.0, .99), float3(.99, 1.0, 1.025), _Drive);

                // ---- ambient occlusion and sun contact shadows ----
                // Both are resolved in one depth/normal pass so the composite only
                // pays two texture fetches. Red is the horizon-sampled occlusion,
                // green is the ray-marched contact shadow toward the sun.
                float4 ao = tex2D(_AoTex, uv);
                // Reject the AO sample against its own depth, not a separately
                // filtered setup buffer. Keep broad shadows in the real lights.
                float aoTolerance = min(.35, .06 + eye * .012);
                float aoAgreement = 1 - smoothstep(aoTolerance, aoTolerance * 2,
                    abs(ao.b * _ProjectionParams.z - eye));
                float aoShade = lerp(1.0, clamp(ao.r, .65, 1.0), saturate(_SsaoIntensity));
                float contactShade = 1 - saturate(ao.g * _Occlusion);
                c *= lerp(1.0, max(.74, aoShade * contactShade), aoAgreement * solid);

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

        // --------------------------------------------------- occlusion + contact
        // Horizon-based ambient occlusion plus a short ray march toward the sun
        // for contact shadows. Both read the shared depth/normal buffer at half
        // resolution and are packed into one RG target.
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #if defined(SHADER_API_MOBILE)
            #define AO_SAMPLES 6
            #else
            #define AO_SAMPLES 10
            #endif

            half4 frag (v2f_img i) : SV_Target
            {
                float depth = 0; float3 normal = float3(0, 0, 1);
                DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, depthUv(i.uv)), depth, normal);
                normal = normalize(normal);
                float eye = sceneEyeDepth(depthUv(i.uv));
                if (eye >= _ProjectionParams.z * .995 || eye <= .001) return half4(1, 0, 1, 1);

                float3 origin = viewPosition(i.uv, eye);
                // Screen-space basis for the sampling disc.
                float3 axis = abs(normal.y) > .9 ? float3(1, 0, 0) : float3(0, 1, 0);
                float3 tangent = normalize(cross(normal, axis));
                float3 bitangent = cross(normal, tangent);
                // Fixed angular pattern avoids stochastic noise crawling across
                // terminal text, wall textures and thin silhouette edges.
                float spin = .618;

                float occlusion = 0;
                for (int s = 0; s < AO_SAMPLES; s++)
                {
                    float angle = spin + s * 2.39996;
                    float radius = sqrt((s + .5) / AO_SAMPLES);
                    float3 offset = (tangent * cos(angle) + bitangent * sin(angle)) * radius * _SsaoRadius;
                    float3 probe = origin + offset;
                    float4 clip = mul(unity_CameraProjection, float4(probe, 1));
                    if (clip.w <= .01) continue;
                    float2 suv = depthUv(clip.xy / clip.w * .5 + .5);
                    if (suv.x < 0 || suv.x > 1 || suv.y < 0 || suv.y > 1) continue;
                    float sceneEye = sceneEyeDepth(suv);
                    // Positive when the sampled surface sits in front of the probe,
                    // i.e. when it really blocks the hemisphere. The contact march
                    // below already tests this way round; this loop had the sign
                    // reversed, so it darkened silhouettes against open background
                    // and left every real crease bright.
                    float blocked = (-probe.z) - sceneEye;
                    float3 sampleDelta = viewPosition(clip.xy / clip.w * .5 + .5, sceneEye) - origin;
                    float range = smoothstep(.035, .10, blocked) * (1 - smoothstep(_SsaoRadius * .35, _SsaoRadius * .85, length(sampleDelta)));
                    occlusion += range * smoothstep(.025, .10, dot(sampleDelta, normal));
                }
                float ao = max(.65, 1 - occlusion / AO_SAMPLES * .85);

                // Contact shadow: march the short distance a surface shadows itself.
                float3 sun = normalize(mul((float3x3)unity_WorldToCamera, _SunDir.xyz));
                float contact = 0;
                float march = _ContactLength;
                if (_Occlusion > .001 && march > .001 && dot(normal, sun) > .06)
                for (int contactStep = 1; contactStep <= 4; contactStep++)
                {
                    float3 probe = origin + normal * .025 + sun * (march * contactStep * .25);
                    float4 clip = mul(unity_CameraProjection, float4(probe, 1));
                    if (clip.w <= .01) break;
                    float2 suv = depthUv(clip.xy / clip.w * .5 + .5);
                    if (suv.x < 0 || suv.x > 1 || suv.y < 0 || suv.y > 1) break;
                    float sceneEye = sceneEyeDepth(suv);
                    float hitDepth = -probe.z - sceneEye;
                    float thickness = min(.12, march * .6);
                    contact = max(contact, smoothstep(.025, .05, hitDepth) * (1 - smoothstep(.06, max(.061, thickness), hitDepth)) * (1 - contactStep * .16));
                }
                return half4(ao, saturate(contact), saturate(eye / _ProjectionParams.z), 1);
            }
            ENDCG
        }

        // ------------------------------------------------------------------ fxaa
        // Luma-based edge reconstruction on the finished LDR frame. Runs after the
        // composite so grain, bloom and grading are not smeared into new edges.
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #define FXAA_SPAN 1.0

            float luma (float2 uv)
            {
                return dot(tex2D(_MainTex, uv).rgb, float3(.299, .587, .114));
            }

            half4 frag (v2f_img i) : SV_Target
            {
                float2 texel = abs(_MainTex_TexelSize.xy) * FXAA_SPAN;
                float3 rgb = tex2D(_MainTex, i.uv).rgb;
                float lumM = luma(i.uv);
                float lumN = luma(i.uv + float2(0, texel.y));
                float lumS = luma(i.uv - float2(0, texel.y));
                float lumE = luma(i.uv + float2(texel.x, 0));
                float lumW = luma(i.uv - float2(texel.x, 0));
                float minimum = min(lumM, min(min(lumN, lumS), min(lumE, lumW)));
                float maximum = max(lumM, max(max(lumN, lumS), max(lumE, lumW)));
                float contrast = maximum - minimum;
                if (contrast < .055) return half4(rgb, 1);

                // Only the immediate pixel neighbourhood participates. Limit
                // the blend to a subpixel pair and preserve high-contrast text.
                float2 axis = abs(lumN - lumS) > abs(lumE - lumW)
                    ? float2(0, texel.y) : float2(texel.x, 0);
                float3 filtered = .5 * (tex2D(_MainTex, i.uv + axis * .5).rgb +
                                        tex2D(_MainTex, i.uv - axis * .5).rgb);
                float strength = saturate(_FxaaStrength) * .5 * (1 - smoothstep(.18, .6, contrast));
                return half4(lerp(rgb, filtered, strength), 1);
            }
            ENDCG
        }

        // ------------------------------------------------- bloom and glare merge
        // The anamorphic streak pass overwrote the pyramid, so a desktop frame got
        // the horizontal flare and lost every soft highlight halo the four-mip
        // bloom had produced. This additive merge puts both back: the composite
        // still pays one bloom fetch.
        Pass
        {
            Blend One One
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            half4 frag (v2f_img i) : SV_Target
            {
                return half4(tex2D(_MainTex, i.uv).rgb, 1);
            }
            ENDCG
        }
    }
}
