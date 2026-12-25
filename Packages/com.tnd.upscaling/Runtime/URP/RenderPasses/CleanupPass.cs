using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TND.Common.URP;

#if TND_URP_RENDERGRAPH
using UnityEngine.Rendering.RenderGraphModule;
#pragma warning disable 0672    // Disable obsolete warnings
#endif

namespace TND.Upscaling.Framework.URP
{
    public class CleanupPass : ScriptableRenderPass
    {
        private const string PassName = "[Upscaler] Cleanup Pass";
        
        private Vector2Int _currentRenderSize;
        private Vector2Int _currentDisplaySize;

        private IntPtr _currentCameraDataPtr;
        
        public CleanupPass()
        {
            renderPassEvent = RenderPassEvent.AfterRendering + 100;
        }
        
        public virtual bool Setup(in Vector2Int renderSize, in Vector2Int displaySize, bool usingRenderGraph)
        {
            _currentRenderSize = renderSize;
            _currentDisplaySize = displaySize;
            
            renderPassEvent = RenderPassEvent.AfterRendering + (usingRenderGraph ? 49 : 100);
            return true;
        }
        
#if TND_URP_COMPATIBILITY
        public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
        {
#if UNITY_2022_2_OR_NEWER
            _currentCameraDataPtr = UpscalingHelpers.GetPtr(ref renderingData.cameraData);
#endif
        }

        public override void Configure(CommandBuffer cmd, RenderTextureDescriptor cameraTextureDescriptor)
        {
#if UNITY_2022_2_OR_NEWER
            if (_currentCameraDataPtr != IntPtr.Zero)
            {
                // Reset camera target descriptor back to render size, so that subsequent stages in the URP render pipeline run with the correct resolution values
                ref var cameraData = ref UpscalingHelpers.AsRef<CameraData>(_currentCameraDataPtr);
                cameraData.cameraTargetDescriptor.width = _currentRenderSize.x;
                cameraData.cameraTargetDescriptor.height = _currentRenderSize.y;
            }
#endif
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            CommandBuffer cmd = CommandBufferPool.Get(PassName);
            
            // Force Unity to reset its render targets after post-processing.
            // This solves an issue where the depth/stencil buffer may disappear from UGUI screen-space overlay rendering, causing canvas masks to break.
            cmd.SetRenderTarget(BuiltinRenderTextureType.None, BuiltinRenderTextureType.None);
            
            // Ensure upsampled depth global binding is cleared before the next frame
            cmd.SetGlobalTexture(UpscalingRenderPass.DepthTexturePropertyID, Texture2D.blackTexture);
            
            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
#endif

#if TND_URP_RENDERGRAPH
        private class PassData
        {
        }
        
        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            using (var builder = renderGraph.AddUnsafePass<PassData>(PassName, out _))
            {
                builder.AllowPassCulling(false);
                builder.SetRenderFunc(static (PassData _, UnsafeGraphContext context) =>
                {
                    // Ensure upsampled depth global binding is cleared before the next frame
                    CommandBuffer cmd = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
                    cmd.SetGlobalTexture(UpscalingRenderPass.DepthTexturePropertyID, Texture2D.blackTexture);
                    
                    // NOTE: the reason why we're not using SetGlobalTextureAfterPass on the render graph in the Depth Upsample pass, and have URP automatically clear it after execution, 
                    // is because DrawScreenSpaceUIPass binds *all* registered global textures using UseAllGlobalTextures and then binds a depth attachment separately.
                    // This will cause render graph execution errors, as the same texture is not allowed to be bound globally and as a depth attachment at the same time.
                });
            }
        }
#endif
    }
}
