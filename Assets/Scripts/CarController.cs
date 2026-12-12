using UnityEngine;

public enum CarState { Driving, Airborne, Stalled, Crashed, Finished }

/// Penanda bagian mobil (body & roda) agar trigger bisa menemukan CarController-nya.
public class CarPart : MonoBehaviour
{
    public CarController car;
}

/// Mobil fisika: body Rigidbody2D + 2 roda Rigidbody2D dengan WheelJoint2D (suspensi + motor).
/// Dibuat lewat CarController.Create(), tidak perlu prefab.
public class CarController : MonoBehaviour
{
    [Header("Parameter (nilai awal Bagian 4 dokumen; diubah oleh upgrade)")]
    public float motorForce = 1500f;
    public float maxSpeed = 20f;
    public float airTorque = 5f;
    public float boostPower = 1.5f;
    public float maxBoost = 100f;
    public float boostDrainRate = 25f;
    public float boostRegenRate = 5f;
    public float zombieSlowFactor = 0.9f;
    public float fuelConsumptionRate = 5f;
    public float flipTimeLimit = 3f;
    public float stallSpeedThreshold = 0.5f;

    const float TorqueScale = 0.003f;   // skala motorForce -> torsi roda
    const float BoostForce = 38f;       // dorongan tambahan saat boost
    const float AirTorqueScale = 3f;

    public CarDef def;
    public Rigidbody2D Rb;
    public FuelSystem Fuel;
    public CarHealth Health;

    public CarState State { get; private set; }
    public float Boost { get; private set; }
    public float FlipTimer { get; private set; }
    public bool IsGrounded { get; private set; }
    public bool BoostActive { get; private set; }
    public bool InputEnabled = true;
    public float Speed { get { return Rb != null ? Rb.GetVelocity().magnitude : 0f; } }
    public bool IsFlippedTooLong { get { return FlipTimer > flipTimeLimit; } }
    public bool IsStalledForReal { get { return Fuel.IsEmpty && Speed < stallSpeedThreshold; } }

    BoxCollider2D bodyCol;
    Rigidbody2D[] wheelRbs;
    CircleCollider2D[] wheelCols;
    WheelJoint2D[] joints;
    SpriteRenderer sr;
    CarAnims anims;
    float wheelRadius;
    float input;
    bool boostHeld;
    bool touchingBody;
    ContactFilter2D filter;
    readonly ContactPoint2D[] contacts = new ContactPoint2D[4];
    float animTime;
    Sprite[] currentClip;

    public static CarController From(Collider2D c)
    {
        if (c == null) return null;
        var p = c.GetComponent<CarPart>();
        return p != null ? p.car : null;
    }

    public static CarController Create(CarDef def, Vector2 pos, Transform parent)
    {
        var go = new GameObject("Car");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var car = go.AddComponent<CarController>();
        car.Fuel = go.AddComponent<FuelSystem>();
        car.Health = go.AddComponent<CarHealth>();
        car.Build(def, parent);
        return car;
    }

    void Build(CarDef d, Transform parent)
    {
        def = d;
        anims = SpriteLibrary.Car(d);
        ApplyUpgrades();

        Rb = gameObject.AddComponent<Rigidbody2D>();
        Rb.mass = 2.5f;
        Rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        Rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var part = gameObject.AddComponent<CarPart>();
        part.car = this;

        float ppu = d.ppu;
        float wheelH = d.wheelPx / ppu;
        wheelRadius = wheelH + 0.03f;
        float cx = (d.contentX0 + d.contentW * 0.5f - d.frame * 0.5f) / ppu;
        float top = 0.75f * (d.contentH - d.wheelPx) / ppu;

        bodyCol = gameObject.AddComponent<BoxCollider2D>();
        bodyCol.size = new Vector2(d.contentW / ppu * 0.88f, top - 0.12f);
        bodyCol.offset = new Vector2(cx, 0.12f + (top - 0.12f) * 0.5f);
        bodyCol.sharedMaterial = new PhysicsMaterial2D("CarBody") { friction = 0.3f, bounciness = 0f };
        Rb.centerOfMass = new Vector2(0f, 0.05f);

        // Sprite (roda sudah tergambar di sprite sheet, jadi roda fisika tidak punya sprite)
        var sgo = new GameObject("Sprite");
        sgo.transform.SetParent(transform, false);
        sgo.transform.localPosition = new Vector3(0f, -wheelH, 0f);
        sr = sgo.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = SpriteLibrary.SpriteMat;
        sr.sortingOrder = 10;
        sr.sprite = anims.idle[0];

        // Roda
        float[] xs = { d.rearX / ppu, d.frontX / ppu };
        wheelRbs = new Rigidbody2D[2];
        wheelCols = new CircleCollider2D[2];
        joints = new WheelJoint2D[2];
        var wheelMat = new PhysicsMaterial2D("CarWheel") { friction = 1.4f, bounciness = 0f };
        for (int i = 0; i < 2; i++)
        {
            var wgo = new GameObject("Wheel" + i);
            wgo.transform.SetParent(parent, false);
            wgo.transform.position = transform.TransformPoint(new Vector3(xs[i], 0f, 0f));
            var wrb = wgo.AddComponent<Rigidbody2D>();
            wrb.mass = 0.8f;
            wrb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var wc = wgo.AddComponent<CircleCollider2D>();
            wc.radius = wheelRadius;
            wc.sharedMaterial = wheelMat;
            var wp = wgo.AddComponent<CarPart>();
            wp.car = this;

            var j = gameObject.AddComponent<WheelJoint2D>();
            j.connectedBody = wrb;
            j.autoConfigureConnectedAnchor = false;
            j.anchor = new Vector2(xs[i], 0f);
            j.connectedAnchor = Vector2.zero;
            var susp = new JointSuspension2D();
            susp.dampingRatio = 0.7f;
            susp.frequency = 7f;
            susp.angle = 90f;
            j.suspension = susp;
            j.useMotor = false;

            wheelRbs[i] = wrb;
            wheelCols[i] = wc;
            joints[i] = j;
            Physics2D.IgnoreCollision(bodyCol, wc);
        }
        Physics2D.IgnoreCollision(wheelCols[0], wheelCols[1]);

        filter = new ContactFilter2D();
        filter.useTriggers = false;
        filter.useLayerMask = false;

        Boost = maxBoost;
        State = CarState.Driving;

        // Senjata: otomatis menempel di mobil (mobil dibuat runtime, tidak ada prefab).
        // Kalau sudah ada (mis. dipasang manual), tidak diduplikasi.
        if (gameObject.GetComponent<Weapon>() == null)
            gameObject.AddComponent<Weapon>();
    }

    void ApplyUpgrades()
    {
        var u = UpgradeData.Instance;
        motorForce = u.Value(UpgradeType.Engine, SaveManager.GetLevel(UpgradeType.Engine));
        maxSpeed = u.Value(UpgradeType.Gearbox, SaveManager.GetLevel(UpgradeType.Gearbox));
        boostPower = u.Value(UpgradeType.Boost, SaveManager.GetLevel(UpgradeType.Boost));
        zombieSlowFactor = u.Value(UpgradeType.Armor, SaveManager.GetLevel(UpgradeType.Armor));
        airTorque = u.Value(UpgradeType.Tires, SaveManager.GetLevel(UpgradeType.Tires));
        float fuelMax = u.Value(UpgradeType.FuelTank, SaveManager.GetLevel(UpgradeType.FuelTank));
        Fuel.Init(fuelMax, fuelConsumptionRate);
    }

    void Update()
    {
        if (Rb == null) return;

        bool alive = State != CarState.Crashed && State != CarState.Finished;
        if (alive && InputEnabled)
        {
            input = (GameInput.Gas ? 1f : 0f) - (GameInput.Brake ? 1f : 0f);
            boostHeld = GameInput.Boost;
        }
        else
        {
            input = 0f;
            boostHeld = false;
        }

        UpdateGround();
        UpdateState();
        UpdateBoostMeter();
        Animate();

        bool engineOn = alive && !Fuel.IsEmpty;
        Sfx.SetEngine(engineOn, 0.7f + Mathf.Clamp01(Speed / 30f) * 1.4f + (input > 0f ? 0.15f : 0f));
    }

    void FixedUpdate()
    {
        if (Rb == null) return;

        bool alive = State != CarState.Crashed && State != CarState.Finished;
        bool canDrive = !Fuel.IsEmpty;
        BoostActive = alive && boostHeld && Boost > 0.01f && canDrive;
        float mult = BoostActive ? boostPower : 1f;
        Vector2 v = Rb.GetVelocity();

        bool motorOn = false;
        float target = 0f;
        float torque = 0f;
        float spd = (maxSpeed * mult / wheelRadius) * Mathf.Rad2Deg;

        if (alive)
        {
            if (input > 0f && canDrive)
            {
                motorOn = true;
                target = -spd;
                torque = motorForce * TorqueScale * mult;
            }
            else if (input < 0f)
            {
                if (v.x > 1f)
                {
                    // Rem
                    motorOn = true;
                    target = 0f;
                    torque = motorForce * TorqueScale * 1.5f;
                }
                else if (canDrive)
                {
                    // Mundur
                    motorOn = true;
                    target = (maxSpeed * 0.35f / wheelRadius) * Mathf.Rad2Deg;
                    torque = motorForce * TorqueScale;
                }
            }
        }
        else if (State == CarState.Finished)
        {
            motorOn = true;
            target = 0f;
            torque = motorForce * TorqueScale * 0.8f;
        }

        for (int i = 0; i < joints.Length; i++)
        {
            var m = joints[i].motor;
            m.motorSpeed = target;
            m.maxMotorTorque = torque;
            joints[i].motor = m;
            joints[i].useMotor = motorOn;
        }

        // Batas kecepatan maju
        float cap = maxSpeed * mult;
        if (v.x > cap) Rb.SetVelocity(new Vector2(cap, v.y));

        // Boost: dorongan ke arah depan mobil (berguna juga di udara)
        if (BoostActive) Rb.AddForce((Vector2)transform.right * BoostForce);

        // Tilt di udara
        if (alive && !IsGrounded && Mathf.Abs(input) > 0.01f)
            Rb.AddTorque(-input * airTorque * AirTorqueScale);

        if (alive && input > 0f && canDrive)
            Fuel.Consume(BoostActive ? 1.5f : 1f);
    }

    void UpdateGround()
    {
        bool g = false;
        for (int i = 0; i < wheelCols.Length; i++)
            if (wheelCols[i].GetContacts(filter, contacts) > 0) { g = true; break; }
        IsGrounded = g;
        touchingBody = bodyCol.GetContacts(filter, contacts) > 0;
    }

    void UpdateState()
    {
        if (State == CarState.Crashed || State == CarState.Finished) return;
        if (Fuel.IsEmpty) State = CarState.Stalled;
        else State = IsGrounded ? CarState.Driving : CarState.Airborne;

        bool upside = Vector2.Dot(transform.up, Vector2.up) < 0f;
        if (upside && (IsGrounded || touchingBody)) FlipTimer += Time.deltaTime;
        else FlipTimer = 0f;
    }

    void UpdateBoostMeter()
    {
        float dt = Time.deltaTime;
        if (BoostActive) Boost = Mathf.Max(0f, Boost - boostDrainRate * dt);
        else if (!boostHeld) Boost = Mathf.Min(maxBoost, Boost + boostRegenRate * dt);
    }

    void Animate()
    {
        Sprite[] clip;
        bool loop = true;
        float fps = 8f;
        if (State == CarState.Crashed) { clip = anims.destroyed; loop = false; fps = 14f; }
        else if (input < 0f) { clip = anims.brake; fps = 6f; }
        else if (input > 0f && !Fuel.IsEmpty) { clip = anims.ride; fps = 8f + Speed * 0.8f; }
        else { clip = anims.idle; fps = 6f; }

        if (clip != currentClip) { currentClip = clip; animTime = 0f; }
        animTime += Time.deltaTime * fps;
        int n = clip.Length;
        int idx = loop ? ((int)animTime) % n : Mathf.Min((int)animTime, n - 1);
        sr.sprite = clip[idx];
    }

    public void SetFinished() { State = CarState.Finished; }
    public void SetCrashed() { State = CarState.Crashed; }

    /// Dipanggil saat menabrak zombie / obstacle: kecepatan dikali factor.
    public void SlowDown(float factor)
    {
        Rb.SetVelocity(Rb.GetVelocity() * factor);
        for (int i = 0; i < wheelRbs.Length; i++)
            wheelRbs[i].SetVelocity(wheelRbs[i].GetVelocity() * factor);
    }

    void OnDestroy()
    {
        Sfx.SetEngine(false, 1f);
    }
}
