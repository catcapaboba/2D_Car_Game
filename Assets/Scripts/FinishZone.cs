using UnityEngine;

public class FinishZone : MonoBehaviour
{
    [SerializeField] private GameObject levelCompletePanel;

    private bool finished;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (finished) return;

        bool isPlayer = (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player"))
            || other.transform.root.CompareTag("Player");

        if (!isPlayer) return;

        finished = true;
        if (RaceGameManager.Instance != null)
        {
            RaceGameManager.Instance.TriggerLevelComplete();
        }
        else
        {
            if (levelCompletePanel != null)
            {
                levelCompletePanel.SetActive(true);
            }
            Time.timeScale = 0f;
        }
    }
}
