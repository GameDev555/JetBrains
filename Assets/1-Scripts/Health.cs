using UnityEngine;

public class Health : MonoBehaviour
{
    public int health = 1;
    public GameObject hitChild;
    public GameObject deathPrefab;
    public AudioSource audioSource;
    public AudioClip audioClip;

    Collider col;
    bool isDead;

    void Awake() => col = GetComponentInChildren<Collider>();

    void Hit()
    {
        if (isDead) return;

        health--;

        if (health <= 0)
        {
            Die();
            return;
        }

        if (hitChild) hitChild.SetActive(true);
    }

    public void Die()
    {
        if (isDead) return;

        isDead = true;

        if (audioClip && audioSource) audioSource.PlayOneShot(audioClip);

        if (deathPrefab)
        {
            Vector3 pos = col ? col.bounds.center : transform.position;
            Instantiate(deathPrefab, pos, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}