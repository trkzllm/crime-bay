using UnityEngine;

// Игрок: вид от третьего лица, WASD, бег, прыжок, стрельба, буры, взаимодействия.
[RequireComponent(typeof(CharacterController))]
public class ThirdPersonPlayer : MonoBehaviour, IDamageable
{
    public Camera cam;

    public float walkSpeed = 3.6f;
    public float runSpeed = 6.8f;
    public float jumpSpeed = 5.2f;
    public float gravity = 20f;
    public float mouseSens = 2.2f;

    public float maxHp = 100f;
    public float hp = 100f;
    public float armor;

    public int money;
    public int loot;
    public int lootValue;
    public int miniDrills = 1;
    public int bigDrills;
    public int wanted;

    public int magSize = 12;
    public int ammo = 12;
    public int reserve = 48;

    // Инвентарь раида
    public Inventory raidInventory;

    public bool dead;
    public bool arrested;
    public float sentence;
    public float respawn;

    public Interactable target;

    CharacterController cc;
    HumanoidRig rig;

    float yaw;
    float pitch = 14f;
    float fireCd;
    float reloadT;
    Vector3 vel;
    float camDist = 3.9f;
    float wantedTimer;
    float regenTimer;
    float tracerT;
    float phase;
    float moveAmt;
    float recoil;
    LineRenderer tracer;

    public bool IsAlive { get { return !dead; } }
    public int Wanted { get { return wanted; } }

    public static ThirdPersonPlayer Create(Vector3 pos, Camera camera)
    {
        GameObject go = new GameObject("Player");
        go.transform.position = pos;

        CharacterController c = go.AddComponent<CharacterController>();
        c.height = 1.8f;
        c.radius = 0.4f;
        c.center = new Vector3(0f, 0.9f, 0f);
        c.slopeLimit = 55f;
        c.stepOffset = 0.5f;

        ThirdPersonPlayer p = go.AddComponent<ThirdPersonPlayer>();
        p.cam = camera;
        p.cc = c;
        p.raidInventory = go.AddComponent<Inventory>();
        p.raidInventory.maxWeight = 1200;
        p.BuildBody();
        return p;
    }

    void BuildBody()
    {
        rig = HumanoidRig.Build(transform,
            new Color(0.82f, 0.68f, 0.54f),   // кожа
            new Color(0.2f, 0.24f, 0.31f),    // куртка
            new Color(0.13f, 0.15f, 0.19f),   // штаны
            new Color(0.09f, 0.09f, 0.11f),   // обувь
            new Color(0.08f, 0.07f, 0.07f),   // волосы
            false);

        tracer = Fx.Tracer(transform, new Color(1f, 0.92f, 0.6f, 0.95f),
            new Color(1f, 0.55f, 0.2f, 0f), 0.035f);
    }

    void Start()
    {
        if (raidInventory == null)
        {
            raidInventory = gameObject.AddComponent<Inventory>();
            raidInventory.maxWeight = 1200;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (GameHub.I == null) return;

        if (tracerT > 0f)
        {
            tracerT -= Time.deltaTime;
            if (tracerT <= 0f && tracer != null) tracer.enabled = false;
        }

        if (recoil > 0f) recoil = Mathf.Max(0f, recoil - Time.deltaTime * 3.2f);

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            return;
        }

        Look();

        if (dead)
        {
            respawn -= Time.deltaTime;
            GameHub.I.prompt = "Вы погибли · возрождение через " + Mathf.CeilToInt(Mathf.Max(0f, respawn)) + " с";
            UpdatePose();
            if (respawn <= 0f) Respawn();
            return;
        }

        if (arrested)
        {
            sentence -= Time.deltaTime;
            GameHub.I.prompt = "АРЕСТ · срок " + Mathf.CeilToInt(Mathf.Max(0f, sentence)) + " с";
            UpdatePose();
            if (sentence <= 0f) Release();
            return;
        }

        Move();
        Weapon();
        Interact();
        Regen();
        WantedTick();
        UpdatePose();
    }

    void Look()
    {
        if (Cursor.lockState != CursorLockMode.Locked) return;
        yaw += Input.GetAxisRaw("Mouse X") * mouseSens;
        pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * mouseSens, -25f, 60f);
    }

    void Move()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Quaternion flat = Quaternion.Euler(0f, yaw, 0f);
        Vector3 move = flat * new Vector3(h, 0f, v);
        bool moving = move.sqrMagnitude > 0.04f;
        if (move.sqrMagnitude > 1f) move.Normalize();

        float speed = Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed;
        if (reloadT > 0f) speed *= 0.8f;

        if (cc.isGrounded)
        {
            if (vel.y < 0f) vel.y = -2f;
            if (Input.GetKeyDown(KeyCode.Space)) vel.y = jumpSpeed;
        }
        vel.y -= gravity * Time.deltaTime;

        cc.Move(move * speed * Time.deltaTime + Vector3.up * vel.y * Time.deltaTime);

        if (moving)
        {
            Quaternion want = Quaternion.LookRotation(move, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-14f * Time.deltaTime));
        }

        moveAmt = Mathf.Lerp(moveAmt, moving ? 1f : 0f, 1f - Mathf.Exp(-9f * Time.deltaTime));
        phase += Time.deltaTime * (2f + 7.5f * moveAmt);
    }

    void UpdatePose()
    {
        if (rig == null) return;

        float bodyYaw = transform.eulerAngles.y;
        float camYaw = yaw * Mathf.Rad2Deg;
        float headYaw = Mathf.Clamp(Mathf.DeltaAngle(bodyYaw, camYaw), -55f, 55f);

        rig.Pose(phase, moveAmt, headYaw, pitch, recoil);
        rig.SetDead(dead);
    }

    void Weapon()
    {
        if (fireCd > 0f) fireCd -= Time.deltaTime;

        if (reloadT > 0f)
        {
            reloadT -= Time.deltaTime;
            if (reloadT <= 0f) FinishReload();
        }

        if (Input.GetKeyDown(KeyCode.R)) TryReload();

        if (!Input.GetMouseButton(0) || fireCd > 0f || reloadT > 0f) return;
        if (ammo <= 0) { TryReload(); return; }

        fireCd = 0.16f;
        ammo--;

        Vector3 origin = cam.transform.position;
        Vector3 dir = cam.transform.forward;
        dir = Quaternion.AngleAxis(Random.Range(-1.1f, 1.1f), cam.transform.right) * dir;
        dir = Quaternion.AngleAxis(Random.Range(-1.1f, 1.1f), cam.transform.up) * dir;

        RaycastHit hit;
        Vector3 muzzle = transform.position + Vector3.up * 1.25f + transform.forward * 0.55f;
        Vector3 end = origin + dir * 140f;

        if (RaycastSelf(origin, dir, 140f, out hit))
        {
            end = hit.point;
            IDamageable dmg = hit.collider.GetComponentInParent<IDamageable>();
            if (dmg != null && dmg.IsAlive) dmg.TakeDamage(26f, transform.position);
        }

        recoil = 1f;
        ShowTracer(muzzle, end);
    }

    bool RaycastSelf(Vector3 origin, Vector3 dir, float max, out RaycastHit best)
    {
        best = new RaycastHit();
        RaycastHit[] hits = Physics.RaycastAll(origin, dir, max, ~0, QueryTriggerInteraction.Ignore);
        float bestDist = float.MaxValue;
        bool found = false;
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].transform.IsChildOf(transform)) continue;
            if (hits[i].distance < bestDist)
            {
                bestDist = hits[i].distance;
                best = hits[i];
                found = true;
            }
        }
        return found;
    }

    void ShowTracer(Vector3 from, Vector3 to)
    {
        if (tracer == null) return;
        tracer.enabled = true;
        tracer.SetPosition(0, from);
        tracer.SetPosition(1, to);
        tracerT = 0.06f;
    }

    void TryReload()
    {
        if (reloadT > 0f || ammo >= magSize || reserve <= 0) return;
        reloadT = 1.2f;
        if (GameHub.I != null) GameHub.I.Notify("Перезарядка");
    }

    void FinishReload()
    {
        int need = magSize - ammo;
        int take = Mathf.Min(need, reserve);
        ammo += take;
        reserve -= take;
    }

    void Interact()
    {
        target = null;
        float bestD = 999f;
        for (int i = 0; i < Interactable.All.Count; i++)
        {
            Interactable it = Interactable.All[i];
            if (it == null) continue;
            float d = Vector3.Distance(transform.position, it.transform.position);
            if (d <= it.radius + 0.8f && d < bestD) { bestD = d; target = it; }
        }

        GameHub.I.prompt = target != null ? target.Label(this) : "";
        if (target == null) return;

        if (Input.GetKeyDown(KeyCode.E)) target.Use(this);
        if (Input.GetKeyDown(KeyCode.F)) target.Alt(this);
        if (Input.GetKeyDown(KeyCode.G)) target.Third(this);
        if (Input.GetKeyDown(KeyCode.H)) target.Fourth(this);
    }

    public bool TryAddToRaidInventory(ItemData item)
    {
        if (raidInventory == null || item == null) return false;
        if (!raidInventory.TryAddItem(item)) return false;

        lootValue = raidInventory.GetTotalValue();
        loot = raidInventory.slots.Count;
        return true;
    }

    public void Heal(float amount)
    {
        hp = Mathf.Min(maxHp, hp + amount);
    }

    void Regen()
    {
        regenTimer += Time.deltaTime;
        if (regenTimer > 8f && hp < maxHp) hp = Mathf.Min(maxHp, hp + 7f * Time.deltaTime);
    }

    void WantedTick()
    {
        if (wanted <= 0) return;
        wantedTimer += Time.deltaTime;
        if (wantedTimer > 25f)
        {
            wantedTimer = 0f;
            wanted--;
        }
    }

    public void AddWanted(int n)
    {
        wanted = Mathf.Clamp(wanted + n, 0, 5);
        wantedTimer = 0f;
    }

    public void TakeDamage(float amount, Vector3 from)
    {
        if (dead || arrested) return;
        regenTimer = 0f;

        float left = amount;
        if (armor > 0f)
        {
            float absorbed = Mathf.Min(armor, left * 0.6f);
            armor -= absorbed;
            left -= absorbed;
        }
        hp -= left;

        if (hp <= 0f) Die();
    }

    void Die()
    {
        dead = true;
        hp = 0f;
        respawn = 4f;
        loot = 0;
        lootValue = 0;
        if (raidInventory != null) raidInventory.Clear();
        money = Mathf.RoundToInt(money * 0.8f);
        wanted = 0;
        cc.enabled = false;
        if (GameHub.I != null) GameHub.I.Notify("Вас убили: добыча и 20% наличных потеряны");
    }

    public void Arrest()
    {
        if (dead || arrested) return;
        arrested = true;
        sentence = 12f;
        loot = 0;
        lootValue = 0;
        if (raidInventory != null) raidInventory.Clear();
        money = Mathf.RoundToInt(money * 0.75f);
        wanted = 0;
        cc.enabled = false;

        if (GameHub.I != null)
        {
            GameHub.I.alarmTimer = 0f;
            if (GameHub.I.jailPoint != null) transform.position = GameHub.I.jailPoint.position;
            GameHub.I.Notify("Вас задержали: добыча и 25% наличных изъяты");
        }
    }

    void Release()
    {
        arrested = false;
        hp = Mathf.Max(hp, 60f);
        cc.enabled = true;
        if (GameHub.I != null && GameHub.I.jailPoint != null)
            transform.position = GameHub.I.jailPoint.position;
    }

    void Respawn()
    {
        dead = false;
        hp = maxHp;
        armor = 0f;
        cc.enabled = true;
        if (GameHub.I != null && GameHub.I.hospitalPoint != null)
            transform.position = GameHub.I.hospitalPoint.position;
    }

    void LateUpdate()
    {
        if (cam == null) return;

        Vector3 focus = transform.position + Vector3.up * 1.55f;
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 offset = rot * new Vector3(0.55f, 0f, -camDist);
        float len = offset.magnitude;
        Vector3 dir = offset / len;

        RaycastHit[] hits = Physics.SphereCastAll(focus, 0.3f, dir, len, ~0, QueryTriggerInteraction.Ignore);
        float best = len;
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].transform.IsChildOf(transform)) continue;
            if (hits[i].distance > 0.1f && hits[i].distance - 0.15f < best)
                best = Mathf.Max(0.8f, hits[i].distance - 0.15f);
        }

        Vector3 pos = focus + dir * best;
        cam.transform.position = Vector3.Lerp(cam.transform.position, pos, 1f - Mathf.Exp(-20f * Time.deltaTime));
        cam.transform.rotation = Quaternion.LookRotation(focus - cam.transform.position, Vector3.up);
    }
}
