using UnityEngine;

public class PlayerLook : MonoBehaviour
{
    [SerializeField] private float sensitivity = 3f;
    [SerializeField] private float xMinimum = -30f;
    [SerializeField] private float xMaximum = 30f;
    [SerializeField] private float yMinimum = -20f;
    [SerializeField] private float yMaximum = 10f;
    [SerializeField] private float recoilPitchAmount = 1.2f;
    [SerializeField] private float recoilYawAmount = 0.3f;
    [SerializeField] private float maxRecoilPitch = 4f;
    [SerializeField] private float maxRecoilYaw = 1.5f;
    [SerializeField] private float recoilRecoverySpeed = 8f;

    private Quaternion startRotation;
    private float yaw;
    private float pitch;
    private float recoilYaw;
    private float recoilPitch;

    private void Awake()
    {
        startRotation = transform.localRotation;
    }

    private void Update()
    {
        yaw = Mathf.Clamp(yaw + Input.GetAxis("Mouse X") * sensitivity, xMinimum, xMaximum);
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensitivity, yMinimum, yMaximum);

        recoilYaw = Mathf.MoveTowards(recoilYaw, 0f, recoilRecoverySpeed * Time.deltaTime);
        recoilPitch = Mathf.MoveTowards(recoilPitch, 0f, recoilRecoverySpeed * Time.deltaTime);

        transform.localRotation = startRotation * Quaternion.Euler(
            Mathf.Clamp(pitch + recoilPitch, yMinimum, yMaximum),
            Mathf.Clamp(yaw + recoilYaw, xMinimum, xMaximum),
            0f);
    }

    public void ApplyRecoil()
    {
        recoilPitch = Mathf.Max(recoilPitch - recoilPitchAmount, -maxRecoilPitch);
        recoilYaw = Mathf.Clamp(
            recoilYaw + Random.Range(-recoilYawAmount, recoilYawAmount),
            -maxRecoilYaw,
            maxRecoilYaw);
    }
}