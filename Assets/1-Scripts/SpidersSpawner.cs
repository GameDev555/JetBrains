using System.Collections;
using UnityEngine;

public class SpidersSpawner : MonoBehaviour
{
    public GameObject[] spiderPrefabs;
    public float minSpawnInterval = 2f;
    public float maxSpawnInterval = 5f;
    public float minZ = -5f;
    public float maxZ = 5f;

    Coroutine spawnRoutine;

    void OnEnable() => spawnRoutine = StartCoroutine(SpawnSpiders());

    void OnDisable()
    {
        if (spawnRoutine == null) return;

        StopCoroutine(spawnRoutine);
        spawnRoutine = null;
    }

    IEnumerator SpawnSpiders()
    {
        while (true)
        {
            float minInterval = Mathf.Max(0f, Mathf.Min(minSpawnInterval, maxSpawnInterval));
            float maxInterval = Mathf.Max(0f, Mathf.Max(minSpawnInterval, maxSpawnInterval));
            yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));

            if (spiderPrefabs == null || spiderPrefabs.Length == 0)
                continue;

            GameObject prefab = spiderPrefabs[Random.Range(0, spiderPrefabs.Length)];
            if (!prefab) continue;

            Vector3 spawnPosition = transform.position;
            spawnPosition.z += Random.Range(Mathf.Min(minZ, maxZ), Mathf.Max(minZ, maxZ));
            Instantiate(prefab, spawnPosition, transform.rotation);
        }
    }
}