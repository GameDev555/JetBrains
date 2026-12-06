using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHitHandler : MonoBehaviour
{
    [SerializeField] private Image healthBar1;
    [SerializeField] private Image healthBar2;
    [SerializeField] private Image healthBar3;
    [SerializeField] private Image healthBar4;
    [SerializeField] private Image healthBar5;
    [SerializeField] private GameObject hurtEffect;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private GameObject gameOverObject;

    private const int MaxHits = 5;
    private readonly HashSet<GameObject> hitEnemies = new HashSet<GameObject>();
    private int hitsTaken;

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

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

        if (hurtEffect != null)
            hurtEffect.SetActive(true);

        if (audioSource != null && hitSound != null)
            audioSource.PlayOneShot(hitSound);

        Destroy(enemy.gameObject);

        if (hitsTaken == MaxHits && gameOverObject != null)
            gameOverObject.SetActive(true);
    }

    private void DeactivateHealthBar(int hitNumber)
    {
        Image healthBar = hitNumber switch
        {
            1 => healthBar1,
            2 => healthBar2,
            3 => healthBar3,
            4 => healthBar4,
            5 => healthBar5,
            _ => null
        };

        if (healthBar != null)
            healthBar.gameObject.SetActive(false);
    }
}