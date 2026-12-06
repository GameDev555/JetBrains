using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class ClickButton : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private string sceneName;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!string.IsNullOrWhiteSpace(sceneName))
        {
            SceneManager.LoadScene(sceneName);
        }
        else
        {
            Debug.LogWarning("Set a scene name on ClickButton before clicking the image.", this);
        }
    }
}