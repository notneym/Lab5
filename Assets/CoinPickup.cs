using System.Collections;
using UnityEngine;

public class CoinPickup : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private Collider coinCollider;
    [SerializeField] private float destroyDelay = 0.5f;

    private bool isCollected;

    private static readonly int PickupHash = Animator.StringToHash("Pickup");

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (coinCollider == null)
        {
            coinCollider = GetComponent<Collider>();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isCollected)
        {
            return;
        }

        if (!other.TryGetComponent<PlayerController>(out _))
        {
            return;
        }

        isCollected = true;

        if (GlobalGameStorage.Instance != null)
        {
            GlobalGameStorage.Instance.AddCoin();
        }

        if (coinCollider != null)
        {
            coinCollider.enabled = false;
        }

        if (animator != null)
        {
            animator.SetTrigger(PickupHash);
        }

        StartCoroutine(DestroyAfterDelay());
    }

    private IEnumerator DestroyAfterDelay()
    {
        yield return new WaitForSeconds(destroyDelay);
        Destroy(gameObject);
    }
}