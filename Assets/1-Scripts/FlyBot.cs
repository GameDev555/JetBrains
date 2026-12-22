using UnityEngine;

public class FlyBot : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float xSpeed = 8f;
    [SerializeField] private float yWobbleAmplitude = 1f;
    [SerializeField] private float zWobbleAmplitude = 1f;
    [SerializeField] private float yWobbleFrequency = 1.5f;
    [SerializeField] private float zWobbleFrequency = 1f;

    private Vector3 startingPosition;
    private float startingXDistance;
    private float yPhase;
    private float zPhase;

    private void Awake()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.Find("Player");
            if (playerObject == null)
                playerObject = GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }

        startingPosition = transform.position;
        if (player != null)
            startingXDistance = Mathf.Abs(player.position.x - startingPosition.x);

        yPhase = Random.Range(0f, Mathf.PI * 2f);
        zPhase = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Update()
    {
        if (player == null)
            return;

        Vector3 position = transform.position;
        position.x = Mathf.MoveTowards(position.x, player.position.x, Mathf.Max(0f, xSpeed) * Time.deltaTime);

        float progress = startingXDistance <= Mathf.Epsilon
            ? 1f
            : 1f - Mathf.Clamp01(Mathf.Abs(player.position.x - position.x) / startingXDistance);
        float wobbleFade = 1f - progress;

        position.y = Mathf.Lerp(startingPosition.y, player.position.y, progress)
            + Mathf.Sin(Time.time * yWobbleFrequency * Mathf.PI * 2f + yPhase) * yWobbleAmplitude * wobbleFade;
        position.z = Mathf.Lerp(startingPosition.z, player.position.z, progress)
            + Mathf.Sin(Time.time * zWobbleFrequency * Mathf.PI * 2f + zPhase) * zWobbleAmplitude * wobbleFade;

        transform.position = position;
    }
}