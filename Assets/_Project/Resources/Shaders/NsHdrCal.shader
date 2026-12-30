// Testbild der HDR-Kalibrierung. Läuft nur, wenn das Bild in HDR hinausgeht: Die Werte hier sind Nits.
Shader "Hidden/Nachtschicht/HdrCalibration"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        Pass
        {
            Name "Testbild"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _NsStep;    // 0 Spitze, 1 Spiel, 2 Menü
            float _NsPeak;    // eingestellte Spitzenhelligkeit
            float _NsGame;    // eingestelltes Weiß im Spiel
            float _NsAspect;

            bool Inside(float2 p, float2 center, float2 size)
            {
                return all(abs(p - center) < size);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // Ursprung in der Mitte, 1 = Bildhöhe.
                float2 p = (input.texcoord - 0.5) * float2(_NsAspect, 1);
                float nits = 0; // echtes Schwarz

                if (_NsStep < 0.5)
                {
                    // Ein Fenster mit 10 % der Bildfläche (OLED hält volle Spitze nur auf kleiner Fläche),
                    // gefüllt mit mehr, als jeder Bildschirm kann. Die Raute verschwindet, sobald sie dort ankommt.
                    float side = sqrt(0.1 * _NsAspect);
                    if (max(abs(p.x), abs(p.y)) < side * 0.5)
                    {
                        nits = 10000;
                        float d = abs(p.x) + abs(p.y);
                        if ((d < side * 0.32 && d > side * 0.16) || d < side * 0.06) nits = _NsPeak;
                    }
                }
                else if (_NsStep < 1.5)
                {
                    if (Inside(p, float2(-0.42, 0.1), 0.07)) nits = 0;
                    if (Inside(p, float2(-0.14, 0.1), 0.07)) nits = 0.05;
                    if (Inside(p, float2(0.14, 0.1), 0.07)) nits = 0.2;
                    if (Inside(p, float2(0.42, 0.1), 0.07)) nits = 1;
                    if (Inside(p, float2(0, -0.12), float2(0.28, 0.08))) nits = _NsGame;
                }
                else if (Inside(p, float2(0.35, 0), 0.1)) nits = _NsGame;

                return half4(nits, nits, nits, 1);
            }
            ENDHLSL
        }
    }
}
