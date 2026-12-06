using UnityEngine;

public class Health : MonoBehaviour
{
    public int health = 1;
    public GameObject hitChild;
    public GameObject deathPrefab;
    public AudioSource audioSource;
    public AudioClip audioClip;

    Collider col;

    void Awake() => col = GetComponentInChildren<Collider>();

    void Hit()
    {
        health--;

        if (health <= 0)
        {
            if (audioClip)
            {
                Vector3 audioPosition = audioSource ? audioSource.transform.position : transform.position;
                AudioSource.PlayClipAtPoint(audioClip, audioPosition);
            }

            if (deathPrefab)
            {
                Vector3 pos = col ? col.bounds.center : transform.position;
                Instantiate(deathPrefab, pos, Quaternion.identity);
            }
            Destroy(gameObject);
            return;
        }

        if (hitChild) hitChild.SetActive(true);
    }
}