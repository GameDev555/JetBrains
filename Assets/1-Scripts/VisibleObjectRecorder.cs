using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public class VisibleObjectRecorder : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField, Min(1f)] private float captureDurationSeconds = 180f;

    private readonly Dictionary<int, SeenObject> seenObjects = new Dictionary<int, SeenObject>();
    private readonly List<Renderer> renderers = new List<Renderer>();
    private readonly Plane[] frustumPlanes = new Plane[6];

    private Coroutine recordingCoroutine;
    private float recordingStartTime;
    private bool recordingStarted;
    private bool reportWritten;

    private void Start()
    {
        if (targetCamera == null)
            targetCamera = GetComponent<Camera>();

        if (targetCamera == null)
        {
            Debug.LogError("VisibleObjectRecorder must be attached to a GameObject with a Camera component.", this);
            enabled = false;
            return;
        }

        WarnAboutOtherCameras();
        RefreshRendererCache();
        recordingStartTime = Time.unscaledTime;
        recordingStarted = true;
        recordingCoroutine = StartCoroutine(RecordForDuration());
    }

    private IEnumerator RecordForDuration()
    {
        while (Time.unscaledTime - recordingStartTime < captureDurationSeconds)
        {
            yield return new WaitForEndOfFrame();

            GeometryUtility.CalculateFrustumPlanes(targetCamera, frustumPlanes);
            CaptureVisibleObjects(Time.unscaledTime - recordingStartTime);
        }

        recordingCoroutine = null;
        WriteReport();
    }

    private void CaptureVisibleObjects(float elapsedSeconds)
    {
        if (targetCamera == null || !targetCamera.isActiveAndEnabled)
            return;

        int cameraCullingMask = targetCamera.cullingMask;

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                continue;

            int layerMask = 1 << renderer.gameObject.layer;
            if ((cameraCullingMask & layerMask) == 0 || !renderer.isVisible)
                continue;

            if (!GeometryUtility.TestPlanesAABB(frustumPlanes, renderer.bounds))
                continue;

            int instanceId = renderer.gameObject.GetInstanceID();
            if (!seenObjects.ContainsKey(instanceId))
            {
                seenObjects.Add(instanceId, new SeenObject(
                    renderer.gameObject.scene.name,
                    renderer.gameObject.name,
                    GetHierarchyPath(renderer.transform),
                    renderer.gameObject.layer,
                    elapsedSeconds));
            }
        }
    }

    private void RefreshRendererCache()
    {
        renderers.Clear();
        renderers.AddRange(FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None));
    }

    private void WarnAboutOtherCameras()
    {
        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        foreach (Camera camera in cameras)
        {
            if (camera != targetCamera && camera.isActiveAndEnabled)
            {
                Debug.LogWarning(
                    "VisibleObjectRecorder found another active camera. It filters by this camera's frustum, " +
                    "but Renderer.isVisible can also be true because of another camera; disable unused cameras " +
                    "for the cleanest report.",
                    this);
                return;
            }
        }
    }

    private void OnDisable()
    {
        if (!recordingStarted || reportWritten)
            return;

        if (recordingCoroutine != null)
        {
            StopCoroutine(recordingCoroutine);
            recordingCoroutine = null;
        }

        WriteReport();
    }

    private void OnApplicationQuit()
    {
        if (recordingStarted && !reportWritten)
            WriteReport();
    }

    private void WriteReport()
    {
        if (!recordingStarted || reportWritten)
            return;

        reportWritten = true;
        recordingStarted = false;

        List<SeenObject> sortedObjects = new List<SeenObject>(seenObjects.Values);
        sortedObjects.Sort((first, second) =>
        {
            int pathComparison = string.Compare(first.HierarchyPath, second.HierarchyPath, StringComparison.Ordinal);
            return pathComparison != 0 ? pathComparison : string.Compare(first.Name, second.Name, StringComparison.Ordinal);
        });

        StringBuilder report = new StringBuilder();
        report.AppendLine("FirstSeenSeconds,Scene,Name,Layer,HierarchyPath");
        foreach (SeenObject seenObject in sortedObjects)
        {
            report.Append(seenObject.FirstSeenSeconds.ToString("F3", CultureInfo.InvariantCulture)).Append(',')
                .Append(EscapeCsv(seenObject.SceneName)).Append(',')
                .Append(EscapeCsv(seenObject.Name)).Append(',')
                .Append(seenObject.Layer.ToString(CultureInfo.InvariantCulture)).Append(',')
                .AppendLine(EscapeCsv(seenObject.HierarchyPath));
        }

        string fileName = "visible-objects-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".csv";
        string reportPath = Path.Combine(Application.persistentDataPath, fileName);

        try
        {
            File.WriteAllText(reportPath, report.ToString(), Encoding.UTF8);
            Debug.Log("Visible object report saved to " + reportPath + " (" + sortedObjects.Count + " objects).", this);
        }
        catch (Exception exception)
        {
            Debug.LogError("Could not save visible object report: " + exception.Message, this);
        }
    }

    private static string GetHierarchyPath(Transform target)
    {
        List<string> pathParts = new List<string>();
        for (Transform current = target; current != null; current = current.parent)
            pathParts.Add(current.name);

        pathParts.Reverse();
        return string.Join("/", pathParts);
    }

    private static string EscapeCsv(string value)
    {
        if (value.IndexOf(',') < 0 && value.IndexOf('"') < 0 && value.IndexOf('\n') < 0 && value.IndexOf('\r') < 0)
            return value;

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    private sealed class SeenObject
    {
        public readonly string SceneName;
        public readonly string Name;
        public readonly string HierarchyPath;
        public readonly int Layer;
        public readonly float FirstSeenSeconds;

        public SeenObject(string sceneName, string name, string hierarchyPath, int layer, float firstSeenSeconds)
        {
            SceneName = sceneName;
            Name = name;
            HierarchyPath = hierarchyPath;
            Layer = layer;
            FirstSeenSeconds = firstSeenSeconds;
        }
    }
}