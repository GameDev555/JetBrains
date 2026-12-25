using System.Collections;
using UnityEngine;

public class DebrisSpawner : MonoBehaviour
{
    public GameObject[] partPrefabs;
    public int count = 5;
    public float force = 4f;
    public float lifetime = 4f;

    void Start()
    {
        for (int i = 0; i < count; i++)
        {
            var prefab = partPrefabs[Random.Range(0, partPrefabs.Length)];
            var part = Instantiate(prefab, transform.position, Random.rotation);
            var rb = part.GetComponent<Rigidbody>();
            if (rb) rb.AddForce((Random.insideUnitSphere + Vector3.up) * force, ForceMode.Impulse);
            Destroy(part, lifetime);
        }
        StartCoroutine(DestroyAfterParticlesFinish());
    }

    IEnumerator DestroyAfterParticlesFinish()
    {
        var particleSystems = GetComponentsInChildren<ParticleSystem>();
        if (particleSystems.Length == 0)
        {
            yield return new WaitForSeconds(0.1f);
        }
        else
        {
            while (true)
            {
                bool anyAlive = false;
                foreach (var particleSystem in particleSystems)
                {
                    if (particleSystem && particleSystem.IsAlive())
                    {
                        anyAlive = true;
                        break;
                    }
                }

                if (!anyAlive) break;
                yield return null;
            }
        }

        Destroy(gameObject);
    }
}