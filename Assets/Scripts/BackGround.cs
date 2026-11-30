using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BackGround : MonoBehaviour
{
    
    [SerializeField] private float followX = 0.8f;
    [SerializeField] private float followY = 0.8f;

    private Transform cam;
    private Vector3 lastCamPos;

    private void Start()
    {
        if (Camera.main == null) return;
        cam = Camera.main.transform;
        lastCamPos = cam.position;
    }

    private void LateUpdate()
    {
        if (cam == null) return;
        Vector3 delta = cam.position - lastCamPos;
        transform.position += new Vector3(delta.x * followX, delta.y * followY, 0f);
        lastCamPos = cam.position;
    }
}
