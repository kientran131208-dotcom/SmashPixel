Shader "Hidden/SmashPixel/ArcadeTitleEffects"
{
    Properties
    {
        _MainTex ("Title art", 2D) = "white" {}
        _Clock ("Unscaled time", Float) = 0
        _PlayFlash ("Play flash", Range(0, 1)) = 0
    }
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Clock;
            float _PlayFlash;

            float Hash(float2 cell)
            {
                float3 p = frac(float3(cell.xyx) * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), f.x), f.y);
            }

            half4 RisingFire(float2 uv, half3 art)
            {
                // The warm fill is inset from the white outline and separated from the wordmark.
                float leftEdge = lerp(0.795, 0.713, 1 - smoothstep(0.34, 0.58, uv.y));
                float coverage = smoothstep(leftEdge, leftEdge + 0.01, uv.x)
                    * step(uv.x, 0.9) * step(0.335, uv.y) * step(uv.y, 0.915);
                float ink = smoothstep(0.02, 0.16, art.r - art.b);
                float mask = coverage * ink;
                if (mask < 0.001) return 0;

                float height = saturate((uv.y - 0.335) / 0.58);
                float x = (uv.x - 0.75) * 59;
                // Advect the noise upward and bend each tongue sideways as it rises.
                float bend = Noise(float2(x * 0.7, height * 3.8 - _Clock * 1.35)) - 0.5;
                float2 flow = float2(x + bend * 1.65, height * 5.7 - _Clock * 3.4);
                float plume = Noise(flow) * 0.64
                    + Noise(flow * float2(2.2, 1.5)) * 0.25
                    + Noise(flow * float2(4.3, 2.7)) * 0.11;
                float fuel = plume + 0.22 * pow(1 - height, 1.4);
                float tongues = smoothstep(0.46, 0.76, fuel);
                float cores = smoothstep(0.72, 1.0, fuel);

                half3 charcoal = art * half3(0.48, 0.34, 0.25);
                half3 flame = lerp(half3(0.53, 0.015, 0.001), half3(1, 0.29, 0.006), tongues);
                flame = lerp(flame, half3(1, 0.70, 0.14), cores);
                return half4(lerp(charcoal, flame, tongues), mask * 0.8);
            }

            float4 Present(float3 color)
            {
                // IMGUI applies an additional display transfer when presenting the title target.
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    color = float3(GammaToLinearSpaceExact(color.r),
                        GammaToLinearSpaceExact(color.g), GammaToLinearSpaceExact(color.b));
                #endif
                return float4(color, 1);
            }

            float2 LogoMotionUv(float2 uv)
            {
                // The art is flattened. Feather the motion into the nearby sky above PLAY.
                float region = smoothstep(0.07, 0.12, uv.x) * (1 - smoothstep(0.91, 0.96, uv.x))
                    * smoothstep(0.285, 0.325, uv.y) * (1 - smoothstep(0.93, 0.99, uv.y));
                float bob = sin(_Clock * 2.15) * 0.006 * region;
                return uv + float2(0, bob);
            }

            float4 frag(v2f_img input) : SV_Target
            {
                float2 uv = LogoMotionUv(input.uv);
                float3 art = tex2D(_MainTex, uv).rgb;
                float playBounds = step(0.41, uv.x) * step(uv.x, 0.59)
                    * step(0.125, uv.y) * step(uv.y, 0.27);
                if (playBounds > 0)
                {
                    float ink = smoothstep(0.12, 0.42, art.b - art.r)
                        * smoothstep(0.33, 0.68, art.b);
                    return Present(lerp(art, half3(0.84, 0.97, 1), ink * _PlayFlash));
                }
                half4 fire = RisingFire(uv, art);
                return Present(lerp(art, fire.rgb, fire.a));
            }
            ENDCG
        }

        // The static selection art uses the same IMGUI color path as the title.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment selection
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            float4 selection(v2f_img input) : SV_Target
            {
                float4 color = tex2D(_MainTex, input.uv);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    color.rgb = float3(GammaToLinearSpaceExact(color.r),
                        GammaToLinearSpaceExact(color.g), GammaToLinearSpaceExact(color.b));
                #endif
                return color;
            }
            ENDCG
        }
    }
}
