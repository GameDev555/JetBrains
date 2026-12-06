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

    bool shooting;
    int bulletsFired;

    void Update()
    {
        if (Input.GetMouseButtonDown(0) && !shooting)
            StartCoroutine(ShootRoutine());
    }

    IEnumerator ShootRoutine()
    {
        shooting = true;
        do
        {
            Fire();
            yield return new WaitForSeconds(fireDelay);
        }
        while (Input.GetMouseButton(0));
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
        if (Physics.Raycast(ray, out RaycastHit hit, range) && hit.collider.CompareTag("Enemy"))
            hit.collider.gameObject.SendMessage("Hit", SendMessageOptions.DontRequireReceiver);
    }
}