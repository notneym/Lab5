using System.Collections;
using UnityEngine;

public class FinishTrigger : MonoBehaviour
{
    [SerializeField] private float finishDelay = 2f;

    private bool triggered;

    private void OnTriggerEnter(Collider other)
    {
        if (triggered)
        {
            return;
        }

        if (!other.TryGetComponent<PlayerController>(out var player))
        {
            return;
        }

        triggered = true;
        player.Finish();
        StartCoroutine(FinishAfterDelay());
    }

    private IEnumerator FinishAfterDelay()
    {
        yield return new WaitForSeconds(finishDelay);

        if (GlobalGameStorage.Instance != null)
        {
            GlobalGameStorage.Instance.FinishLevel();
        }
    }
}