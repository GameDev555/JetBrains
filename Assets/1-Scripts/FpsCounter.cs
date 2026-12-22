using TMPro;
using UnityEngine;

public class FpsCounter : MonoBehaviour
{
    private TMP_Text fpsText;

    private void Awake()
    {
        fpsText = GetComponent<TMP_Text>();
    }

    private void Update()
    {
        float deltaTime = Time.unscaledDeltaTime;
        fpsText.text = deltaTime > 0f ? $"{1f / deltaTime:F0} FPS" : "0 FPS";
    }
}