using UnityEngine;
using UnityEngine.SceneManagement;

public class DeadZone : MonoBehaviour
{
    private bool triggered;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered) return;

        bool isPlayer = (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player"))
            || other.transform.root.CompareTag("Player");

        if (!isPlayer) return;

        triggered = true;
        if (RaceGameManager.Instance != null)
        {
            RaceGameManager.Instance.TriggerGameOver("Вилетіли з траси!");
        }
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
