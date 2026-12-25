using System.Collections;
using TMPro;
using UnityEngine;

public class Shoot : MonoBehaviour
{
    public Camera cam;
    public Animator animator;
    public AudioSource audioSource;
    public AudioClip clip;
    public GameObject muzzleFlash;
    public float range = 200f;
    public float fireDelay = 0.1f;
    public TMP_Text BulletsText;
    public GameObject impactEffectPrefab;
    public LayerMask impactEffectLayers = ~0;
    public float impactEffectLifetime = 0.2f;
    public int impactEffectArraySize = 30;
    [SerializeField] private PlayerLook playerLook;

    bool shooting;
    int bulletsFired;
    public int BulletsFired => bulletsFired;
    GameObject[] impactEffectPool;
    float[] impactEffectReturnTimes;
    ParticleSystem[][] impactEffectParticles;
    CFX_LightIntensityFade[][] impactEffectLightFades;
    float[][] impactEffectInitialLightIntensities;
    int nextImpactEffectIndex;

    void Awake()
    {
        if (playerLook == null && cam != null)
            playerLook = cam.GetComponentInParent<PlayerLook>();

        if (playerLook == null)
            playerLook = GetComponentInParent<PlayerLook>();

        InitializeImpactEffectPool();
    }

    void Update()
    {
        UpdateImpactEffects();

        if (Input.GetMouseButtonDown(0) && !shooting)
            StartCoroutine(ShootRoutine());
    }

    void InitializeImpactEffectPool()
    {
        if (impactEffectPrefab == null || impactEffectArraySize <= 0)
            return;

        impactEffectPool = new GameObject[impactEffectArraySize];
        impactEffectReturnTimes = new float[impactEffectArraySize];
        impactEffectParticles = new ParticleSystem[impactEffectArraySize][];
        impactEffectLightFades = new CFX_LightIntensityFade[impactEffectArraySize][];
        impactEffectInitialLightIntensities = new float[impactEffectArraySize][];

        for (int i = 0; i < impactEffectPool.Length; i++)
        {
            GameObject effect = Instantiate(impactEffectPrefab);
            effect.SetActive(false);
            impactEffectPool[i] = effect;
            impactEffectParticles[i] = effect.GetComponentsInChildren<ParticleSystem>(true);

            CFX_AutoDestructShuriken[] autoDestructScripts =
                effect.GetComponentsInChildren<CFX_AutoDestructShuriken>(true);
            foreach (CFX_AutoDestructShuriken autoDestructScript in autoDestructScripts)
            {
                autoDestructScript.OnlyDeactivate = true;
                autoDestructScript.enabled = false;
            }

            impactEffectLightFades[i] = effect.GetComponentsInChildren<CFX_LightIntensityFade>(true);
            impactEffectInitialLightIntensities[i] = new float[impactEffectLightFades[i].Length];
            for (int j = 0; j < impactEffectLightFades[i].Length; j++)
            {
                CFX_LightIntensityFade lightFade = impactEffectLightFades[i][j];
                lightFade.autodestruct = false;
                impactEffectInitialLightIntensities[i][j] = lightFade.GetComponent<Light>().intensity;
            }
        }
    }

    void UpdateImpactEffects()
    {
        if (impactEffectPool == null)
            return;

        float currentTime = Time.time;
        for (int i = 0; i < impactEffectPool.Length; i++)
        {
            GameObject effect = impactEffectPool[i];
            if (effect != null && effect.activeSelf && currentTime >= impactEffectReturnTimes[i])
                effect.SetActive(false);
        }
    }

    void SpawnImpactEffect(RaycastHit hit)
    {
        if (impactEffectPool == null)
            return;

        for (int i = 0; i < impactEffectPool.Length; i++)
        {
            int index = (nextImpactEffectIndex + i) % impactEffectPool.Length;
            GameObject effect = impactEffectPool[index];
            if (effect == null || effect.activeSelf)
                continue;

            nextImpactEffectIndex = (index + 1) % impactEffectPool.Length;
            effect.transform.SetPositionAndRotation(hit.point, Quaternion.LookRotation(hit.normal));

            for (int j = 0; j < impactEffectLightFades[index].Length; j++)
            {
                Light effectLight = impactEffectLightFades[index][j].GetComponent<Light>();
                effectLight.intensity = impactEffectInitialLightIntensities[index][j];
            }

            effect.SetActive(true);
            foreach (ParticleSystem effectParticle in impactEffectParticles[index])
            {
                if (effectParticle == null || !effectParticle.gameObject.activeInHierarchy)
                    continue;

                effectParticle.Clear();
                effectParticle.Play();
            }

            impactEffectReturnTimes[index] = Time.time + Mathf.Max(0f, impactEffectLifetime);
            return;
        }
    }

    IEnumerator ShootRoutine()
    {
        shooting = true;
        do
        {
            Fire();
            yield return new WaitForSeconds(fireDelay);
        } while (Input.GetMouseButton(0));

        shooting = false;
    }

    void Fire()
    {
        bulletsFired++;
        BulletsText.text = bulletsFired.ToString("D3");

        animator.Play("Shoot", 0, 0f);
        audioSource.PlayOneShot(clip);
        muzzleFlash.SetActive(true);

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (Physics.Raycast(ray, out RaycastHit hit, range, impactEffectLayers))
        {
            SpawnImpactEffect(hit);

            Transform enemy = hit.collider.transform;
            while (enemy != null && !enemy.CompareTag("Enemy"))
                enemy = enemy.parent;

            if (enemy != null)
                enemy.gameObject.SendMessage("Hit", SendMessageOptions.DontRequireReceiver);
        }

        if (playerLook != null)
            playerLook.ApplyRecoil();
    }
}