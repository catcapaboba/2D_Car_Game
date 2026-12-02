using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Forwards pointer press and release events to CarController gas or brake input
/// with responsive visual press feedback.
/// </summary>
public class PedalHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public enum PedalRole
    {
        Gas,
        Brake
    }

    [SerializeField] private PedalRole role = PedalRole.Gas;
    [SerializeField] private CarController carController;

    private Graphic targetGraphic;
    private Color baseColor = Color.white;
    private Vector3 baseScale = Vector3.one;

    private void Awake()
    {
        if (carController == null)
        {
            carController = FindObjectOfType<CarController>();
        }

        targetGraphic = GetComponent<Graphic>();
        if (targetGraphic != null)
        {
            baseColor = targetGraphic.color;
        }
        baseScale = transform.localScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        SetInput(true);
        ApplyVisualState(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        SetInput(false);
        ApplyVisualState(false);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetInput(false);
        ApplyVisualState(false);
    }

    private void OnDisable()
    {
        SetInput(false);
        ApplyVisualState(false);
    }

    private void SetInput(bool pressed)
    {
        if (carController == null)
        {
            carController = FindObjectOfType<CarController>();
            if (carController == null) return;
        }

        if (role == PedalRole.Gas)
        {
            carController.SetGasInput(pressed);
        }
        else
        {
            carController.SetBrakeInput(pressed);
        }
    }

    private void ApplyVisualState(bool pressed)
    {
        transform.localScale = pressed ? baseScale * 0.93f : baseScale;
        if (targetGraphic != null)
        {
            targetGraphic.color = pressed
                ? new Color(baseColor.r * 0.85f, baseColor.g * 0.85f, baseColor.b * 0.85f, Mathf.Min(1f, baseColor.a + 0.15f))
                : baseColor;
        }
    }
}
