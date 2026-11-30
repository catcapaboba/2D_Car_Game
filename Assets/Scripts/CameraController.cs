using UnityEngine;

[DefaultExecutionOrder(-10)]
public class CameraController : MonoBehaviour
{
    [SerializeField] private GameObject target;
    [SerializeField] private float smoothSpeed = 6f;
    [SerializeField] private Vector2 offset = new Vector2(2f, 0.5f);

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 targetPos = target.transform.position;
        targetPos.x += offset.x;
        targetPos.y += offset.y;
        targetPos.z = transform.position.z;

        transform.position = Vector3.Lerp(transform.position, targetPos, 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime));
    }
}
