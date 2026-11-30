using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Forwards pointer press and release events to CarController gas or brake input.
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

    private void Awake()
    {
        if (carController == null)
        {
            carController = FindObjectOfType<CarController>();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        SetInput(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        SetInput(false);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetInput(false);
    }

    private void OnDisable()
    {
        SetInput(false);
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
}
