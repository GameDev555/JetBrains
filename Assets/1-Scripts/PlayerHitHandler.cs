using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHitHandler : MonoBehaviour
{
    [SerializeField] private Image[] healthBars = new Image[5];
    [SerializeField, HideInInspector] private Image healthBar1;
    [SerializeField, HideInInspector] private Image healthBar2;
    [SerializeField, HideInInspector] private Image healthBar3;
    [SerializeField, HideInInspector] private Image healthBar4;
    [SerializeField, HideInInspector] private Image healthBar5;
    [SerializeField] private GameObject hurtEffect;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private GameObject gameOverObject;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float cameraShakeDuration = 0.2f;
    [SerializeField] private float cameraShakeMagnitude = 0.1f;

    public void Shake() => ShakeCamera();

    private readonly HashSet<GameObject> hitEnemies = new HashSet<GameObject>();
    private int hitsTaken;
    private Vector3 cameraRestPosition;
    private Coroutine cameraShakeRoutine;

    private int MaxHits => healthBars == null ? 0 : healthBars.Length;
    public int RemainingHealth => Mathf.Max(0, MaxHits - hitsTaken);

    private void Awake()
    {
        if ((healthBars == null || healthBars.Length == 0 || (healthBars.Length == 5 && !HasAssignedHealthBar())) && HasLegacyHealthBar())
            healthBars = new[] { healthBar1, healthBar2, healthBar3, healthBar4, healthBar5 };

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (cameraTransform != null)
            cameraRestPosition = cameraTransform.localPosition;

        if (hurtEffect != null)
            hurtEffect.SetActive(false);

        if (gameOverObject != null)
            gameOverObject.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hitsTaken >= MaxHits)
            return;

        Transform enemy = other.transform;
        while (enemy != null && !enemy.CompareTag("Enemy"))
            enemy = enemy.parent;

        if (enemy == null || !hitEnemies.Add(enemy.gameObject))
            return;

        hitsTaken++;
        DeactivateHealthBar(hitsTaken);
        ShakeCamera();

        if (hurtEffect != null)
            hurtEffect.SetActive(true);

        if (audioSource != null && hitSound != null)
            audioSource.PlayOneShot(hitSound);

        Health enemyHealth = enemy.GetComponent<Health>();
        if (enemyHealth != null)
            enemyHealth.Die();
        else
            Destroy(enemy.gameObject);

        if (hitsTaken == MaxHits && gameOverObject != null)
            gameOverObject.SetActive(true);
    }

    private void ShakeCamera()
    {
        if (cameraTransform == null || cameraShakeDuration <= 0f || cameraShakeMagnitude <= 0f)
            return;

        if (cameraShakeRoutine != null)
        {
            StopCoroutine(cameraShakeRoutine);
            cameraTransform.localPosition = cameraRestPosition;
        }

        cameraShakeRoutine = StartCoroutine(CameraShakeRoutine());
    }

    private IEnumerator CameraShakeRoutine()
    {
        float elapsed = 0f;
        while (elapsed < cameraShakeDuration)
        {
            float strength = 1f - elapsed / cameraShakeDuration;
            cameraTransform.localPosition = cameraRestPosition + Random.insideUnitSphere * (cameraShakeMagnitude * strength);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        cameraTransform.localPosition = cameraRestPosition;
        cameraShakeRoutine = null;
    }

    private void DeactivateHealthBar(int hitNumber)
    {
        Image healthBar = healthBars[hitNumber - 1];

        if (healthBar != null)
            healthBar.gameObject.SetActive(false);
    }

    private bool HasAssignedHealthBar()
    {
        if (healthBars == null)
            return false;

        foreach (Image healthBar in healthBars)
        {
            if (healthBar != null)
                return true;
        }

        return false;
    }

    private bool HasLegacyHealthBar()
    {
        return healthBar1 != null || healthBar2 != null || healthBar3 != null || healthBar4 != null || healthBar5 != null;
    }
}