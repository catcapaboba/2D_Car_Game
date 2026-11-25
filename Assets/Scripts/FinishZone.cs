using UnityEngine;

public class FinishZone : MonoBehaviour
{
    [SerializeField] private GameObject levelCompletePanel;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player"))
        {
            levelCompletePanel.SetActive(true);
            Time.timeScale = 0f;
    }
}}