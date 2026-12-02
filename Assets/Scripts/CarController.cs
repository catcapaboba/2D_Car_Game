using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Controls 2D vehicle driving, air balance, roof-crash detection, fuel usage, and upgrade application.
/// </summary>
public class CarController : MonoBehaviour
{
    [Header("Wheels")]
    [SerializeField] private WheelJoint2D backWheel;
    [SerializeField] private WheelJoint2D frontWheel;

    [Header("Detection")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float roofCheckDistance = 0.7f;
    [SerializeField] private float flipGraceDelay = 0.55f;

    [Header("Fuel Stop")]
    [SerializeField] private float outOfFuelSpeedThreshold = 0.6f;
    [SerializeField] private float outOfFuelGraceDelay = 1.4f;

    private JointMotor2D motor;
    private Rigidbody2D rb2d;
    private FuelSystem fuelSystem;
    private Collider2D frontWheelCollider;
    private Collider2D backWheelCollider;
    private readonly HashSet<Collider2D> ownColliders = new HashSet<Collider2D>();
    private readonly RaycastHit2D[] raycastHits = new RaycastHit2D[8];
    private ContactFilter2D groundContactFilter;

    private PhysicsMaterial2D runtimeWheelMaterial;
    private float baseWheelFriction = 0.4f;

    private float maxMotorSpeed = 950f;
    private float accelerationRate = 1400f;
    private float airTorque = 10f;
    private float currentMotorSpeed;

    private bool isGrounded = true;
    private bool moveForward;
    private bool moveBackward;
    private bool uiGasPressed;
    private bool uiBrakePressed;
    private bool isGameOver;

    private float flippedTimer;
    private float outOfFuelTimer;
    private ParticleSystem dustParticles;

    public float CurrentSpeedKmh => rb2d != null ? rb2d.velocity.magnitude * 3.6f : 0f;
    public bool IsThrottling { get; private set; }
    public bool IsGrounded => isGrounded;

    private void Awake()
    {
        rb2d = GetComponent<Rigidbody2D>();
        fuelSystem = GetComponent<FuelSystem>();

        foreach (Collider2D col in GetComponentsInChildren<Collider2D>(true))
        {
            ownColliders.Add(col);
        }

        if (frontWheel != null)
        {
            frontWheelCollider = frontWheel.GetComponent<Collider2D>();
        }
        if (backWheel != null)
        {
            backWheelCollider = backWheel.GetComponent<Collider2D>();
        }

        EnsureSortingOrders();
        SetupWheelRuntimeMaterial();
        ConfigureGroundFilter();
        SetupDustParticles();
    }

    private void OnEnable()
    {
        UpgradeManager.OnProgressChanged += ApplyUpgradeStats;
    }

    private void OnDisable()
    {
        UpgradeManager.OnProgressChanged -= ApplyUpgradeStats;
    }

    private void Start()
    {
        ApplyUpgradeStats();
    }

    private void Update()
    {
        if (isGameOver || (RaceGameManager.Instance != null && RaceGameManager.Instance.IsRaceEnded))
        {
            moveForward = false;
            moveBackward = false;
            return;
        }

        bool gasInput = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) || uiGasPressed;
        bool brakeInput = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) || uiBrakePressed;

        if (gasInput && !brakeInput)
        {
            moveForward = true;
            moveBackward = false;
        }
        else if (brakeInput && !gasInput)
        {
            moveForward = false;
            moveBackward = true;
        }
        else
        {
            moveForward = false;
            moveBackward = false;
        }

        isGrounded = CheckWheelsGrounded();
    }

    private void FixedUpdate()
    {
        if (isGameOver || (RaceGameManager.Instance != null && RaceGameManager.Instance.IsRaceEnded))
        {
            IsThrottling = false;
            UpdateDustEmission(false);
            DisableMotors();
            return;
        }

        CheckRoofCrash();

        bool hasFuel = fuelSystem == null || !fuelSystem.IsOutOfFuel;
        bool isThrottling = hasFuel && (moveForward || moveBackward);
        IsThrottling = isThrottling;

        if (fuelSystem != null)
        {
            fuelSystem.ConsumeStep(isThrottling, Time.fixedDeltaTime);
            hasFuel = !fuelSystem.IsOutOfFuel;
        }

        if (!hasFuel)
        {
            IsThrottling = false;
            UpdateDustEmission(false);
            DisableMotors();
            CheckOutOfFuelStop();
            return;
        }

        outOfFuelTimer = 0f;

        if (isGrounded)
        {
            MoveOnGround();
        }
        else
        {
            MoveInAir();
        }

        UpdateDustEmission(isGrounded && isThrottling);
    }

    public void SetGasInput(bool pressed) => uiGasPressed = pressed;

    public void SetBrakeInput(bool pressed) => uiBrakePressed = pressed;

    public void ApplyUpgradeStats()
    {
        maxMotorSpeed = UpgradeManager.GetMaxMotorSpeed();
        accelerationRate = UpgradeManager.GetAccelerationRate();
        motor.maxMotorTorque = UpgradeManager.GetMaxMotorTorque();
        airTorque = UpgradeManager.GetAirControlTorque();

        ApplySuspensionToWheel(frontWheel);
        ApplySuspensionToWheel(backWheel);

        if (runtimeWheelMaterial != null)
        {
            runtimeWheelMaterial.friction = baseWheelFriction * UpgradeManager.GetWheelFrictionMultiplier();
        }
    }

    private void ApplySuspensionToWheel(WheelJoint2D wheel)
    {
        if (wheel == null) return;
        JointSuspension2D suspension = wheel.suspension;
        suspension.frequency = UpgradeManager.GetSuspensionFrequency();
        suspension.dampingRatio = UpgradeManager.GetSuspensionDamping();
        wheel.suspension = suspension;
    }

    private void SetupWheelRuntimeMaterial()
    {
        Collider2D referenceWheel = frontWheelCollider != null ? frontWheelCollider : backWheelCollider;
        if (referenceWheel == null) return;

        if (referenceWheel.sharedMaterial != null)
        {
            baseWheelFriction = referenceWheel.sharedMaterial.friction;
            runtimeWheelMaterial = new PhysicsMaterial2D(referenceWheel.sharedMaterial.name + "_Runtime")
            {
                friction = baseWheelFriction,
                bounciness = referenceWheel.sharedMaterial.bounciness
            };
        }
        else
        {
            baseWheelFriction = 0.6f;
            runtimeWheelMaterial = new PhysicsMaterial2D("Wheel_Runtime")
            {
                friction = baseWheelFriction,
                bounciness = 0.1f
            };
        }

        if (frontWheelCollider != null) frontWheelCollider.sharedMaterial = runtimeWheelMaterial;
        if (backWheelCollider != null) backWheelCollider.sharedMaterial = runtimeWheelMaterial;
    }

    private void ConfigureGroundFilter()
    {
        groundContactFilter.useTriggers = false;
        if (groundLayer.value != 0)
        {
            groundContactFilter.useLayerMask = true;
            groundContactFilter.layerMask = groundLayer;
        }
        else
        {
            groundContactFilter.useLayerMask = false;
        }
    }

    private bool CheckWheelsGrounded()
    {
        if (groundLayer.value != 0)
        {
            bool frontHit = frontWheelCollider != null && frontWheelCollider.IsTouchingLayers(groundLayer);
            bool backHit = backWheelCollider != null && backWheelCollider.IsTouchingLayers(groundLayer);
            return frontHit || backHit;
        }

        return IsWheelTouchingNonOwnCollider(frontWheelCollider)
            || IsWheelTouchingNonOwnCollider(backWheelCollider);
    }

    private bool IsWheelTouchingNonOwnCollider(Collider2D wheelCollider)
    {
        if (wheelCollider == null) return false;
        Collider2D[] contacts = new Collider2D[8];
        int count = wheelCollider.OverlapCollider(groundContactFilter, contacts);
        for (int i = 0; i < count; i++)
        {
            if (contacts[i] != null && !ownColliders.Contains(contacts[i]))
            {
                return true;
            }
        }
        return false;
    }

    private void MoveOnGround()
    {
        if (frontWheel == null || backWheel == null) return;

        if (moveForward)
        {
            currentMotorSpeed = Mathf.MoveTowards(currentMotorSpeed, maxMotorSpeed, accelerationRate * Time.fixedDeltaTime);
            ApplyMotors(currentMotorSpeed);
        }
        else if (moveBackward)
        {
            currentMotorSpeed = Mathf.MoveTowards(currentMotorSpeed, -maxMotorSpeed, accelerationRate * Time.fixedDeltaTime);
            ApplyMotors(currentMotorSpeed);
        }
        else
        {
            if (frontWheel.attachedRigidbody != null)
            {
                currentMotorSpeed = Mathf.Clamp(-frontWheel.attachedRigidbody.angularVelocity, -maxMotorSpeed, maxMotorSpeed);
            }
            DisableMotors();
        }
    }

    private void ApplyMotors(float targetSpeed)
    {
        motor.motorSpeed = targetSpeed;
        frontWheel.motor = motor;
        backWheel.motor = motor;
        frontWheel.useMotor = true;
        backWheel.useMotor = true;
    }

    private void DisableMotors()
    {
        if (frontWheel != null) frontWheel.useMotor = false;
        if (backWheel != null) backWheel.useMotor = false;
    }

    private void MoveInAir()
    {
        DisableMotors();
        if (rb2d == null) return;

        if (moveForward && rb2d.angularVelocity < 200f)
        {
            rb2d.AddTorque(airTorque);
        }
        else if (moveBackward && rb2d.angularVelocity > -200f)
        {
            rb2d.AddTorque(-airTorque);
        }
    }

    private void CheckRoofCrash()
    {
        Vector2 rayDir = transform.up;
        int hitCount = Physics2D.Raycast(transform.position, rayDir, groundContactFilter, raycastHits, roofCheckDistance);
        Debug.DrawRay(transform.position, rayDir * roofCheckDistance, Color.red);

        bool hitGroundAboveRoof = false;
        for (int i = 0; i < hitCount; i++)
        {
            Collider2D hitCollider = raycastHits[i].collider;
            if (hitCollider != null && !ownColliders.Contains(hitCollider))
            {
                hitGroundAboveRoof = true;
                break;
            }
        }

        if (hitGroundAboveRoof && Vector2.Dot(transform.up, Vector2.up) < 0.35f)
        {
            flippedTimer += Time.fixedDeltaTime;
            if (flippedTimer >= flipGraceDelay)
            {
                TriggerCrashGameOver("Машина перевернулась!");
            }
        }
        else
        {
            flippedTimer = 0f;
        }
    }

    private void CheckOutOfFuelStop()
    {
        if (rb2d == null) return;

        if (rb2d.velocity.magnitude <= outOfFuelSpeedThreshold)
        {
            outOfFuelTimer += Time.fixedDeltaTime;
            if (outOfFuelTimer >= outOfFuelGraceDelay)
            {
                TriggerCrashGameOver("Закінчилось паливо!");
            }
        }
        else
        {
            outOfFuelTimer = 0f;
        }
    }

    private void TriggerCrashGameOver(string reason)
    {
        if (isGameOver) return;
        isGameOver = true;
        IsThrottling = false;
        UpdateDustEmission(false);
        RaceAudioManager.Instance?.PlayCrash();

        if (RaceGameManager.Instance != null)
        {
            RaceGameManager.Instance.TriggerGameOver(reason);
        }
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    private void EnsureSortingOrders()
    {
        SpriteRenderer bodyRenderer = GetComponent<SpriteRenderer>();
        if (bodyRenderer != null && bodyRenderer.sortingOrder < 2)
        {
            bodyRenderer.sortingOrder = 2;
        }

        if (frontWheel != null)
        {
            SpriteRenderer wheelSr = frontWheel.GetComponent<SpriteRenderer>();
            if (wheelSr != null && wheelSr.sortingOrder < 3) wheelSr.sortingOrder = 3;
        }

        if (backWheel != null)
        {
            SpriteRenderer wheelSr = backWheel.GetComponent<SpriteRenderer>();
            if (wheelSr != null && wheelSr.sortingOrder < 3) wheelSr.sortingOrder = 3;
        }
    }

    private void SetupDustParticles()
    {
        Transform anchor = backWheel != null ? backWheel.transform : transform;
        GameObject dustGo = new GameObject("WheelDustParticles");
        dustGo.transform.SetParent(anchor, false);
        dustGo.transform.localPosition = new Vector3(-0.15f, -0.22f, 0f);

        dustParticles = dustGo.AddComponent<ParticleSystem>();
        var main = dustParticles.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
        main.startColor = new Color(0.86f, 0.78f, 0.62f, 0.55f);
        main.gravityModifier = -0.1f;

        var emission = dustParticles.emission;
        emission.rateOverTime = 24f;
        emission.enabled = false;

        var shape = dustParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.12f;

        var colorOverLifetime = dustParticles.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(new Color(0.9f, 0.82f, 0.65f), 0f), new GradientColorKey(new Color(0.95f, 0.9f, 0.8f), 1f) },
            new[] { new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0f, 1f) });
        colorOverLifetime.color = grad;

        ParticleSystemRenderer renderer = dustGo.GetComponent<ParticleSystemRenderer>();
        if (renderer != null)
        {
            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null)
            {
                renderer.sharedMaterial = new Material(spriteShader);
            }
            renderer.sortingOrder = 1;
        }
    }

    private void UpdateDustEmission(bool active)
    {
        if (dustParticles == null) return;
        var emission = dustParticles.emission;
        emission.enabled = active;
        if (active && !dustParticles.isPlaying)
        {
            dustParticles.Play();
        }
    }
}
