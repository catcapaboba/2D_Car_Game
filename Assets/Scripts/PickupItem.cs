using UnityEngine;

public enum PickupType
{
    Coin,
    Fuel
}

/// <summary>
/// Collectible 2D pickup for coins and fuel canisters.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PickupItem : MonoBehaviour
{
    [SerializeField] private PickupType pickupType = PickupType.Coin;
    [SerializeField] private int coinAmount = 10;
    [SerializeField] private float fuelAmount = 35f;
    [SerializeField] private float bobAmplitude = 0.08f;
    [SerializeField] private float bobSpeed = 3f;
    [SerializeField] private AudioClip collectSound;

    private Vector3 startPos;
    private bool collected;

    public PickupType Type => pickupType;

    private void Awake()
    {
        startPos = transform.position;
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null && sr.sortingOrder < 4)
        {
            sr.sortingOrder = 4;
        }
    }

    private void Update()
    {
        if (bobAmplitude <= 0f) return;
        float offsetY = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
        transform.position = startPos + new Vector3(0f, offsetY, 0f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;
        if (!IsPlayerCollider(other)) return;

        collected = true;

        switch (pickupType)
        {
            case PickupType.Coin:
                if (RaceGameManager.Instance != null)
                {
                    RaceGameManager.Instance.CollectCoins(coinAmount);
                }
                else
                {
                    UpgradeManager.AddCoins(coinAmount);
                }
                break;

            case PickupType.Fuel:
                FuelSystem fuel = other.GetComponentInParent<FuelSystem>();
                if (fuel == null && other.attachedRigidbody != null)
                {
                    fuel = other.attachedRigidbody.GetComponentInParent<FuelSystem>();
                }
                if (fuel != null)
                {
                    fuel.Refuel(fuelAmount);
                }
                break;
        }

        if (collectSound != null)
        {
            AudioSource.PlayClipAtPoint(collectSound, transform.position);
        }
        else if (RaceAudioManager.Instance != null)
        {
            if (pickupType == PickupType.Coin)
                RaceAudioManager.Instance.PlayCoin();
            else
                RaceAudioManager.Instance.PlayFuel();
        }

        Destroy(gameObject);
    }

    private static bool IsPlayerCollider(Collider2D other)
    {
        if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player"))
        {
            return true;
        }
        return other.transform.root.CompareTag("Player");
    }
}
