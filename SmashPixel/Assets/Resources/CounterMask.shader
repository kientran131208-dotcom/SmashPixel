Shader "Hidden/SmashPixel/CounterMask"
{
    Properties { _MainTex ("Counter", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 frag(v2f_img input) : SV_Target
            {
                fixed4 source = tex2D(_MainTex, input.uv);
                // Costume digits have baked yellow/orange/red fills. Keep their alpha
                // and dark outline, but give every fill the same neutral white mask.
                float brightest = max(source.r, max(source.g, source.b));
                float fill = smoothstep(.04, .12, brightest);
                float neutral = lerp(brightest, 1, fill);
                return fixed4(neutral, neutral, neutral, source.a);
            }
            ENDCG
        }
    }
}
