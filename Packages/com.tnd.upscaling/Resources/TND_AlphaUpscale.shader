// Basic temporal upscale of alpha channel with depth separation to prevent ghosting.
Shader "Hidden/TND/Upscaling/AlphaUpscale"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        ColorMask A 0   // Only write to the alpha channel on the main render target

        Pass    // 0
        {
            Name "Temporal Alpha Upscale"
            
            HLSLPROGRAM
            #pragma vertex VertMain
            #pragma fragment main
            #pragma target 3.5
            #pragma multi_compile_instancing
            //#pragma enable_d3d11_debug_symbols

            #pragma multi_compile __ TND_USE_TEXARRAYS

            #include "TND_Common.hlsl"

            uniform TEXTURE2D _MainTex;
            uniform TEXTURE2D _DepthTexture;
            uniform TEXTURE2D _MotionVectorsTexture;
            uniform Texture2D<float> _HistoryInput;
            
            uniform float2 _RenderSize;
            uniform float2 _UpscaleSize;
            uniform float2 _InvUpscaleSize;
            uniform float2 _InvInputSize;
            uniform float2 _MotionVectorScale;
            uniform float2 _JitterOffset;
            
            SamplerState s_linear_clamp_sampler;
            
            struct DepthExtents
            {
                float fNearest;
                int2 fNearestCoord;
            };
            
            DepthExtents FindDepthExtents(in float2 uv, in int2 renderSize)
            {
                DepthExtents extents;
                const int iSampleCount = 9;
                const int2 iSampleOffsets[iSampleCount] = {
                    int2(+0, +0),
                    int2(+1, +0),
                    int2(+0, +1),
                    int2(+0, -1),
                    int2(-1, +0),
                    int2(-1, +1),
                    int2(+1, +1),
                    int2(-1, -1),
                    int2(+1, -1),
                };

                const int2 iPxPos = uv * renderSize;

                // pull out the depth loads to allow SC to batch them
                float depth[9];
                int iSampleIndex;

                for (iSampleIndex = 0; iSampleIndex < iSampleCount; ++iSampleIndex)
                {
                    int2 iPos     = iPxPos + iSampleOffsets[iSampleIndex];
                    depth[iSampleIndex] = _DepthTexture[COORD(iPos)].r;
                }

                // find closest depth
                extents.fNearestCoord   = iPxPos;
                extents.fNearest        = depth[0];

                for (iSampleIndex = 1; iSampleIndex < iSampleCount; ++iSampleIndex)
                {
                    const int2 iPos = iPxPos + iSampleOffsets[iSampleIndex];
                    if (all(iPos < renderSize))
                    {
                        float fNdDepth = depth[iSampleIndex];
                        if (fNdDepth > extents.fNearest)
                        {
                            extents.fNearestCoord   = iPos;
                            extents.fNearest        = fNdDepth;
                        }
                    }
                }

                return extents;
            }
            
            float CalculateStandardDeviation(int2 iPxPos, float fVelocityFactor, out float fMinimum, out float fMaximum)
            {
                const int iSampleCount = 5;
                const int2 iSampleOffsets[iSampleCount] = {
                    int2(+0, +0),
                    int2(-1, +1),
                    int2(+1, +1),
                    int2(-1, -1),
                    int2(+1, -1),
                };
                int iSampleIndex;
                
                float fAlpha[5];
                float fMean = 0.0f;
                for (iSampleIndex = 0; iSampleIndex < iSampleCount; ++iSampleIndex)
                {
                    const int2 iPos = iPxPos + iSampleOffsets[iSampleIndex];
                    const float fSample = _MainTex[COORD(iPos)].a;
                    fAlpha[iSampleIndex] = fSample;
                    fMean += fSample;
                }
                
                fMean /= iSampleCount;
                
                float fVariance = 0.0f;
                for (iSampleIndex = 0; iSampleIndex < iSampleCount; ++iSampleIndex)
                {
                    const float fDeviation = fAlpha[iSampleIndex] - fMean;
                    fVariance += fDeviation * fDeviation;
                }
                
                fVariance /= iSampleCount;
                
                const float fStdDev = sqrt(fVariance);
                
                // NOTE: higher multiplier is smoother (wider acceptable range), lower multiplier is sharper
                // low motion -> higher multiplier, high motion -> lower multiplier
                const float fMultiplier = lerp(5.5f, 0.75f, fVelocityFactor);
                
                fMinimum = fMean - fStdDev * fMultiplier;
                fMaximum = fMean + fStdDev * fMultiplier;
                
                return fStdDev * fMultiplier;
            }

            float4 main(VertexOut input, out float HistoryOutput: SV_TARGET1) : SV_TARGET0
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                UNITY_XR_ASSIGN_VIEW_INDEX(0);
                
                const uint2 InputPos = input.position.xy;
                
                const float2 fHrUv = (InputPos + 0.5f) * _InvUpscaleSize;   // Convert the output pixel position to a UV
                const float2 fLrUvJittered = fHrUv - _JitterOffset.xy;      // Compensate for jitter in the original render

                // Scale and clamp the UV for its size in the input color texture
                const float2 fSampleLocation = fLrUvJittered * _RenderSize;
                const float2 fClampedLocation = max(0.5f, min(fSampleLocation, _RenderSize - 0.5f));
                const float2 fLrUv_HwSampler = fClampedLocation * _InvInputSize;

                // De-jittered and bilinear upscaled alpha
                const float fAlpha = _MainTex.SampleLevel(s_linear_clamp_sampler, UV(fLrUv_HwSampler), 0).a;

                // Temporally reproject alpha from the previous frame and blend it with the current frame's upscaled alpha
                const DepthExtents depthExtents = FindDepthExtents(fHrUv, _RenderSize);  // Dilate depth so we don't end up grabbing motion vectors from the background
                const float2 fMotionVector = _MotionVectorsTexture[COORD(depthExtents.fNearestCoord)].xy;
                const float fVelocityFactor = saturate(length(fMotionVector) * length(_RenderSize) / 50.0f);     // Adjust the amount of temporal blending based on the amount of motion
                
                float fReprojectedAlphaHistory;
                const float2 fHistoryUV = fHrUv - fMotionVector;
                if (any(fHistoryUV < 0.0f || fHistoryUV > 1.0f))
                {
                    // Reprojected UV is off-screen, don't sample history
                    fReprojectedAlphaHistory = fAlpha;
                }
                else
                {
                    // Sample reprojected history
                    fReprojectedAlphaHistory = _HistoryInput.SampleLevel(s_linear_clamp_sampler, fHistoryUV, 0).r;
                
                    // Limit history alpha to plausible values given the surrounding pixels
                    float fAlphaMin, fAlphaMax;
                    CalculateStandardDeviation(fSampleLocation, fVelocityFactor, fAlphaMin, fAlphaMax);
                    fReprojectedAlphaHistory = clamp(fReprojectedAlphaHistory, fAlphaMin, fAlphaMax);
                }
                
                const float fBaseBlend = 0.2f;
                const float fBlend = lerp(fBaseBlend, 2.0f * fBaseBlend, fVelocityFactor);
                const float fAlphaAccumulate = lerp(fReprojectedAlphaHistory, fAlpha, fBlend);
                
                HistoryOutput = fAlphaAccumulate;
                return fAlphaAccumulate.rrrr;
            }
            
            ENDHLSL
        }
    }
}
