using UnityEngine;

/// <summary>
/// Smoothly follows the player vehicle with velocity-based lookahead and subtle speed zoom.
/// Executes before BackGround so parallax layers always read the final camera position.
/// </summary>
[DefaultExecutionOrder(-10)]
public class CameraController : MonoBehaviour
{
    [SerializeField] private GameObject target;
    [SerializeField] private float smoothSpeed = 6f;
    [SerializeField] private Vector2 offset = new Vector2(2f, 0.5f);

    [Header("Lookahead & Speed Zoom")]
    [SerializeField] private float lookAheadFactor = 0.25f;
    [SerializeField] private float maxLookAheadX = 3.2f;
    [SerializeField] private float lookAheadSmooth = 3.5f;
    [SerializeField] private bool enableDynamicZoom = true;
    [SerializeField] private float baseOrthoSize = 5f;
    [SerializeField] private float maxZoomOut = 1.25f;
    [SerializeField] private float speedForMaxZoom = 14f;
    [SerializeField] private float zoomSmooth = 2.5f;

    private Rigidbody2D targetRb;
    private Camera cam;
    private float currentLookAheadX;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam != null && cam.orthographic && baseOrthoSize <= 0.1f)
        {
            baseOrthoSize = cam.orthographicSize;
        }

        ResolveTarget();
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            ResolveTarget();
            if (target == null) return;
        }

        if (targetRb == null)
        {
            targetRb = target.GetComponent<Rigidbody2D>();
        }

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        float velX = targetRb != null ? targetRb.velocity.x : 0f;
        float desiredLookAhead = Mathf.Clamp(velX * lookAheadFactor, -maxLookAheadX * 0.45f, maxLookAheadX);
        currentLookAheadX = Mathf.Lerp(currentLookAheadX, desiredLookAhead, 1f - Mathf.Exp(-lookAheadSmooth * dt));

        Vector3 targetPos = target.transform.position;
        targetPos.x += offset.x + currentLookAheadX;
        targetPos.y += offset.y;
        targetPos.z = transform.position.z;

        transform.position = Vector3.Lerp(transform.position, targetPos, 1f - Mathf.Exp(-smoothSpeed * dt));

        if (enableDynamicZoom && cam != null && cam.orthographic && targetRb != null)
        {
            float speedRatio = Mathf.Clamp01(targetRb.velocity.magnitude / Mathf.Max(1f, speedForMaxZoom));
            float desiredSize = baseOrthoSize + maxZoomOut * speedRatio;
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, desiredSize, 1f - Mathf.Exp(-zoomSmooth * dt));
        }
    }

    private void ResolveTarget()
    {
        if (target == null)
        {
            CarController car = FindObjectOfType<CarController>();
            if (car != null)
            {
                target = car.gameObject;
            }
            else
            {
                GameObject byTag = GameObject.FindGameObjectWithTag("Player");
                if (byTag != null) target = byTag;
            }
        }

        if (target != null && targetRb == null)
        {
            targetRb = target.GetComponent<Rigidbody2D>();
        }
    }
}
