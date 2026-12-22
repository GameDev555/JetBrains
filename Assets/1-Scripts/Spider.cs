using System.Collections;
using UnityEngine;

public class Spider : MonoBehaviour
{
    public int health = 1;
    public GameObject hitChild;
    public GameObject deathPrefab;
    public float moveSpeed = 8f;
    public Vector3 moveTowardsPosition;
    public Vector3 jumpToPosition;
    public float jumpHeight = 3f;
    public float jumpDuration = 0.5f;
    public float arrivalDistance = 0.1f;

    Collider col;
    bool isDead;
    bool isJumping;

    void Awake() => col = GetComponentInChildren<Collider>();

    void Update()
    {
        if (isDead || isJumping)
            return;

        if (Vector3.Distance(transform.position, moveTowardsPosition) <= Mathf.Max(0f, arrivalDistance))
        {
            transform.position = moveTowardsPosition;
            StartCoroutine(JumpToPosition());
            return;
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            moveTowardsPosition,
            Mathf.Max(0f, moveSpeed) * Time.deltaTime);
    }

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

    IEnumerator JumpToPosition()
    {
        isJumping = true;

        Vector3 startPosition = transform.position;
        float duration = Mathf.Max(0f, jumpDuration);
        float elapsed = 0f;

        if (duration <= 0f)
        {
            transform.position = jumpToPosition;
            yield break;
        }

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float arc = 4f * Mathf.Max(0f, jumpHeight) * progress * (1f - progress);
            transform.position = Vector3.Lerp(startPosition, jumpToPosition, progress) + Vector3.up * arc;
            yield return null;
        }

        transform.position = jumpToPosition;
    }

    public void Die()
    {
        if (isDead) return;

        isDead = true;

        if (deathPrefab)
        {
            Vector3 pos = col ? col.bounds.center : transform.position;
            Instantiate(deathPrefab, pos, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}