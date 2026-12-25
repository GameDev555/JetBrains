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
    public class SetupPass: ScriptableRenderPass
    {
        private const string PassName = "[Upscaler] Setup Pass";

        private UpscalerController_URP _currentController;
        private UpscalingRenderPass _upscalingRenderPass;
        private AutoReactiveMaskPass _autoReactiveMaskPass;
        private bool _setupForwardLights;
        
        public SetupPass()
        {
            renderPassEvent = RenderPassEvent.BeforeRendering;
        }
        
        public bool Setup(UpscalerController_URP controller, UpscalingRenderPass upscalingRenderPass, AutoReactiveMaskPass autoReactiveMaskPass, bool setupForwardLights)
        {
            _currentController = controller;
            _upscalingRenderPass = upscalingRenderPass;
            _autoReactiveMaskPass = autoReactiveMaskPass;
            _setupForwardLights = setupForwardLights;
            return _currentController != null;
        }
        
#if TND_URP_COMPATIBILITY
        public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
        {
            PatchUpscalingRenderPassEvent(100);
        }

        public override void Configure(CommandBuffer cmd, RenderTextureDescriptor cameraTextureDescriptor)
        {
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            if (_setupForwardLights)
            {
                // Redo the forward lights setup with the camera pixel rect adjusted for upscaling.
                // Set the pixel rect back to its original value afterward, so that it won't affect any other render passes.
                ref CameraData cameraData = ref renderingData.cameraData;
                Rect pixelRect = UpscalingHelpers.GetCameraPixelRect(ref cameraData);
                UpscalingHelpers.SetCameraPixelRect(ref cameraData, new Rect(pixelRect.position, _currentController.ScaledRenderSize));
                UpscalingHelpers.SetupForwardLightsCompatibility(cameraData.renderer, context, ref renderingData);
                UpscalingHelpers.SetCameraPixelRect(ref cameraData, pixelRect);
            }
        }
#endif

#if TND_URP_RENDERGRAPH
        private readonly UniversalCameraData _proxyCameraData = new();
        
        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            PatchUpscalingRenderPassEvent(0);
            
            if (_autoReactiveMaskPass != null)
            {
                // Change the reactive mask pass's render event so that it gets recorded after transparency drawing,
                // but after it has been sorted to be in front of all the other AfterRenderingTransparents passes.
                _autoReactiveMaskPass.renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
            }

            if (_setupForwardLights)
            {
                // Redo the forward lights setup with the camera pixel rect adjusted for upscaling.
                // Because the Render Graph setup keeps a reference to the UniversalCameraData object for use in executing the pass later, we cannot use the original cameraData object.
                // Instead, use a proxy object that copies the required information from the original, with the necessary adjustments.
                UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
                Rect pixelRect = UpscalingHelpers.GetCameraPixelRect(cameraData);
                UpscalingHelpers.CopyForwardLightsData(cameraData, _proxyCameraData);
                UpscalingHelpers.SetCameraPixelRect(_proxyCameraData, new Rect(pixelRect.position, _currentController.ScaledRenderSize));
                UpscalingHelpers.SetupForwardLightsRenderGraph(cameraData.renderer, renderGraph, _proxyCameraData);
            }
        }
#endif

        private void PatchUpscalingRenderPassEvent(int offset)
        {
            if (_upscalingRenderPass != null && _currentController.injectionPoint >= UpscalerInjectionPoint.AfterPostProcessing)
            {
                // URP only looks at passes with exactly AfterRenderingPostProcessing render pass event to decide whether post-processing should write directly to the backbuffer or not.
                // We want to force post-processing to write to a render texture from the camera color buffer system, which can be passed into the upscalers.
                // At the same time we want upscaling to always be sorted after any other after-postprocessing effects.
                // So we set the render pass event to +100 for sorting purposes, and make sure it's set to exactly AfterRenderingPostProcessing when URP decides the post-processing behavior.
                _upscalingRenderPass.renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing + offset;
            }
        }
    }
}
