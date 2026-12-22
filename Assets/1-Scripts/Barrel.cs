using UnityEngine;

public class Barrel : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float xSpeed = 8f;
    [SerializeField] private float bottomY;
    [SerializeField] private float topY = 5f;
    [SerializeField] private float bounceSpeed = 4f;

    private float bounceDirection = 1f;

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

        float minY = Mathf.Min(bottomY, topY);
        float maxY = Mathf.Max(bottomY, topY);
        Vector3 position = transform.position;
        position.y = Mathf.Clamp(position.y, minY, maxY);
        transform.position = position;
        bounceDirection = position.y >= maxY ? -1f : 1f;
    }

    private void Update()
    {
        Vector3 position = transform.position;
        if (player != null)
            position.x = Mathf.MoveTowards(position.x, player.position.x, Mathf.Max(0f, xSpeed) * Time.deltaTime);

        float minY = Mathf.Min(bottomY, topY);
        float maxY = Mathf.Max(bottomY, topY);
        position.y = GetNextBounceY(position.y, minY, maxY, Mathf.Max(0f, bounceSpeed) * Time.deltaTime);
        transform.position = position;
    }

    private float GetNextBounceY(float currentY, float minY, float maxY, float distance)
    {
        float range = maxY - minY;
        if (range <= Mathf.Epsilon)
            return minY;

        float offset = currentY - minY;
        float phase = bounceDirection > 0f ? offset : 2f * range - offset;
        phase = Mathf.Repeat(phase + distance, 2f * range);

        if (phase <= range)
        {
            bounceDirection = 1f;
            return minY + phase;
        }

        bounceDirection = -1f;
        return maxY - (phase - range);
    }
}