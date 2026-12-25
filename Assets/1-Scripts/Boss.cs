using System.Collections;
using UnityEngine;

public class Boss : MonoBehaviour
{
    public float health = 1f;
    public GameObject hitChild;
    public GameObject deathPrefab;
    public AudioSource audioSource;
    public AudioClip audioClip;
    public AudioClip hitAudioClip;

    public GameObject objectToActivateOnDeath;
    public Vector3[] positions;
    public float movementSpeed = 20f;
    public float minSize = 2f;
    public float maxSize = 3f;

    Collider col;
    bool isDead;
    Coroutine movementRoutine;

    void Awake() => col = GetComponentInChildren<Collider>();

    void Hit()
    {
        if (isDead) return;

        health--;
        if (audioSource && hitAudioClip) audioSource.PlayOneShot(hitAudioClip);

        if (positions != null && positions.Length > 0)
        {
            if (movementRoutine != null)
                StopCoroutine(movementRoutine);

            Vector3 targetPosition = positions[Random.Range(0, positions.Length)];
            movementRoutine = StartCoroutine(MoveToPosition(targetPosition));
        }

        float size = Random.Range(Mathf.Min(minSize, maxSize), Mathf.Max(minSize, maxSize));
        transform.localScale = Vector3.one * size;

        if (health <= 0f)
        {
            Die();
            return;
        }

        if (hitChild) hitChild.SetActive(true);
    }

    IEnumerator MoveToPosition(Vector3 targetPosition)
    {
        if (movementSpeed <= 0f)
            yield break;

        while (transform.position != targetPosition)
        {
            transform.position =
                Vector3.MoveTowards(transform.position, targetPosition, movementSpeed * Time.deltaTime);
            yield return null;
        }

        movementRoutine = null;
    }

    public void Die()
    {
        if (isDead) return;

        isDead = true;
        LevelRunTracker.Instance?.CompleteRun();

        if (audioClip && audioSource) audioSource.PlayOneShot(audioClip);

        if (deathPrefab)
        {
            Vector3 pos = col ? col.bounds.center : transform.position;
            Instantiate(deathPrefab, pos, Quaternion.identity);
        }

        if (objectToActivateOnDeath) objectToActivateOnDeath.SetActive(true);

        Destroy(gameObject);
    }
}