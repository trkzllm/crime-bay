using System.Collections.Generic;
using Mirror;
using UnityEngine;

// Сетевой игрок: движение, камера, стрельба, здоровье. Владелец двигается локально
// и присылает трансформ серверу, остальные видят интерполяцию.
[RequireComponent(typeof(CharacterController))]
public class NetworkPlayer : NetworkBehaviour, IDamageable
{
    // Сервер держит список всех игроков: по нему работают копы и урон.
    public static readonly List<NetworkPlayer> All = new List<NetworkPlayer>();

    [Header("Движение")]
    public float walkSpeed = 3.6f;
    public float runSpeed = 6.8f;
    public float gravity = 20f;
    public float jumpSpeed = 5.2f;
    public float mouseSens = 2.2f;

    [Header("Бой")]
    public float maxHealth = 100f;
    public int magSize = 12;

    [SyncVar] public float health = 100f;
    public int ammo = 12;
    [SyncVar] public int wanted;
    [SyncVar] public int drills = 2;
    [SyncVar] public int money;
    [SyncVar] public float evacProgress;
    [SyncVar] public int raids;
    [SyncVar] public int armor;

    // карточка итогов рейда: живёт несколько секунд после эвакуации или смерти
    public bool raidCard;
    public bool raidWin;
    public int raidSum;
    public float raidCardTimer;

    // серверный инвентарь, клиенту нужен для HUD и панели на Tab
    public readonly SyncList<InvSlotState> inventory = new SyncList<InvSlotState>();

    // подсказка взаимодействия — считает владелец локально
    public string prompt = "";

    [SyncVar] Vector3 netPos;
    [SyncVar] float netYaw;

    CharacterController cc;
    Camera cam;
    HumanoidRig rig;
    LineRenderer tracer;

    float yaw;
    float pitch = 14f;
    float vertVel;
    float fireCd;
    float sendTimer;
    float tracerT;
    float phase;
    float moveAmt;
    float recoil;
    float cleanTimer;
    float stepDist;

    public bool IsAlive { get { return health > 0f; } }

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        cam = GetComponentInChildren<Camera>(true);
    }

    void Start()
    {
        rig = HumanoidRig.Build(transform,
            Palette.Skin,
            Palette.PlayerShirt,
            Palette.PlayerPants,
            Palette.PlayerBoots,
            Palette.PlayerHair,
            false);

        tracer = Fx.Tracer(transform, Palette.Headlight,
            Palette.Alpha(Palette.LampWarm, 0f), 0.035f);

        Fx.CharacterLight(transform, Palette.NeonCool, 6f, 0.85f, -0.5f);
    }

    public override void OnStartServer()
    {
        if (!All.Contains(this)) All.Add(this);
        Debug.Log("[Net] сервер: игрок заспавнен netId=" + netId);
        HeatFromCommandLine();
    }

    // Отладка погони: CrimeBay.exe -host -heat 3 поднимает розыск сразу после спавна.
    // Дополнительно -at X Z переносит игрока в точку (проверка триггеров в городе).
    void HeatFromCommandLine()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        Vector3? spot = null;

        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i].ToLowerInvariant();

            if (a == "-heat")
            {
                int value = 3;
                if (i + 1 < args.Length) int.TryParse(args[i + 1], out value);
                wanted = Mathf.Clamp(value, 0, 5);
                Debug.Log("[Net] отладочный розыск " + wanted + " у игрока " + netId);
            }
            else if (a == "-cash" && i + 1 < args.Length)
            {
                int value;
                if (int.TryParse(args[i + 1], out value))
                {
                    money = Mathf.Max(0, value);
                    Debug.Log("[Net] отладочный счёт $" + money);
                }
            }
            else if (a == "-at" && i + 2 < args.Length)            {
                float x, z;
                if (float.TryParse(args[i + 1], out x) && float.TryParse(args[i + 2], out z))
                    spot = new Vector3(x, 0.6f, z);
            }
        }

        if (spot.HasValue)
        {
            Vector3 p = spot.Value;
            Debug.Log("[Net] отладочный перенос игрока " + netId + " в " + p);
            StartCoroutine(TeleportSoon(p));
        }
    }

    [Server]
    System.Collections.IEnumerator TeleportSoon(Vector3 pos)
    {
        yield return new WaitForSeconds(0.5f);
        RpcTeleport(pos);
    }

    public override void OnStopServer()
    {
        All.Remove(this);
        Debug.Log("[Net] сервер: игрок ушёл netId=" + netId);
    }

    public override void OnStartClient()
    {
        Debug.Log("[Net] клиент: игрок появился netId=" + netId + " isLocal=" + isLocalPlayer);
    }

    public override void OnStopClient()
    {
        All.Remove(this);
        Debug.Log("[Net] клиент: игрок ушёл netId=" + netId);
    }

    public override void OnStartLocalPlayer()
    {
        Debug.Log("[Net] OnStartLocalPlayer " + transform.position);

        if (cam != null)
        {
            cam.gameObject.SetActive(true);
            cam.tag = "MainCamera";
            NightLook.EnablePostFx(cam);
            Weather.AttachRain(cam);
        }

        Sfx.Init(cam);

        CombatHUD hud = gameObject.AddComponent<CombatHUD>();
        hud.Bind(this);

        gameObject.AddComponent<GameShell>();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (tracerT > 0f)
        {
            tracerT -= Time.deltaTime;
            if (tracerT <= 0f && tracer != null) tracer.enabled = false;
        }

        if (recoil > 0f) recoil = Mathf.Max(0f, recoil - Time.deltaTime * 3.2f);
        if (raidCardTimer > 0f) raidCardTimer -= Time.deltaTime;

        if (isServer) ServerTick();

        if (!isLocalPlayer)
        {
            // чужие игроки: плавно догоняем серверную позицию
            transform.position = Vector3.Lerp(transform.position, netPos, 1f - Mathf.Exp(-18f * Time.deltaTime));
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, netYaw, 0f), 1f - Mathf.Exp(-12f * Time.deltaTime));
            if (rig != null) rig.Pose(phase, moveAmt, 0f, 0f, 0f);
            return;
        }

        if (GameShell.Paused)
        {
            Sfx.Siren(false);
            return;
        }

        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            return;
        }

        if (!IsAlive) return;

        Sfx.Siren(wanted >= 4);

        if (transform.position.y < -5f)
        {
            // страховка: провалился сквозь мир — возвращаем на точку спавна
            Teleport(City.SpawnPoint);
            netPos = City.SpawnPoint;
        }

        Look();
        Move();
        Interact();
        Shoot();
        SendTransform();
        Pose();

        if (cam != null)
        {
            Vector3 focus = transform.position + Vector3.up * 1.55f;
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 offset = rot * new Vector3(0.55f, 0f, -3.9f);

            RaycastHit[] hits = Physics.SphereCastAll(focus, 0.3f, offset.normalized, offset.magnitude, ~0, QueryTriggerInteraction.Ignore);
            float best = offset.magnitude;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].transform.IsChildOf(transform)) continue;
                if (hits[i].distance > 0.1f && hits[i].distance - 0.15f < best)
                    best = Mathf.Max(0.8f, hits[i].distance - 0.15f);
            }

            Vector3 pos = focus + offset.normalized * best;
            cam.transform.position = Vector3.Lerp(cam.transform.position, pos, 1f - Mathf.Exp(-20f * Time.deltaTime));
            cam.transform.rotation = Quaternion.LookRotation(focus - cam.transform.position, Vector3.up);
        }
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

        Vector3 before = transform.position;

        Quaternion flat = Quaternion.Euler(0f, yaw, 0f);
        Vector3 move = flat * new Vector3(h, 0f, v);
        bool moving = move.sqrMagnitude > 0.04f;
        if (move.sqrMagnitude > 1f) move.Normalize();

        float speed = Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed;

        if (cc.isGrounded)
        {
            if (vertVel < 0f) vertVel = -2f;
            if (Input.GetKeyDown(KeyCode.Space)) vertVel = jumpSpeed;
        }
        vertVel -= gravity * Time.deltaTime;

        cc.Move(move * speed * Time.deltaTime + Vector3.up * vertVel * Time.deltaTime);

        if (moving)
        {
            Quaternion want = Quaternion.LookRotation(move, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-14f * Time.deltaTime));
        }

        moveAmt = Mathf.Lerp(moveAmt, moving ? 1f : 0f, 1f - Mathf.Exp(-9f * Time.deltaTime));
        phase += Time.deltaTime * (2f + 7.5f * moveAmt);

        // шаги: считаем пройденный путь, а не таймер, иначе звук плывёт по скорости
        stepDist += (transform.position - before).magnitude;
        if (cc.isGrounded && stepDist > 2.1f)
        {
            stepDist = 0f;
            Sfx.Step();
        }
    }

    // Подсказки и E: сейф, бур, сумка. Позиции берём из NetWorld, логику делает сервер.
    void Interact()
    {
        prompt = "";

        NetWorld world = NetWorld.World;
        if (world == null) return;

        // Приоритет взаимодействия: сумка → сейф → магазин → скупщик.
        // Возвращаемся после первого сработавшего, иначе одно E делает два дела.

        float bagDist = 3.5f;
        int bagId = -1;

        for (int i = 0; i < world.bags.Count; i++)
        {
            BagState bag = world.bags[i];
            float d = Vector3.Distance(transform.position, bag.pos);
            if (d >= bagDist) continue;

            bagDist = d;
            bagId = bag.id;
        }

        if (bagId >= 0)
        {
            prompt = "[E] подобрать сумку";
            if (Input.GetKeyDown(KeyCode.E)) CmdPickBag(bagId);
            return;
        }

        int bestSite = -1;
        float bestDist = 4.5f;

        for (int i = 0; i < world.SiteCount; i++)
        {
            DrillSite site = world.SiteAt(i);
            if (site == null) continue;

            float d = Vector3.Distance(transform.position, site.transform.position);
            if (d >= bestDist) continue;

            bestDist = d;
            bestSite = i;
        }

        if (bestSite >= 0)
        {
            DrillSite site = world.SiteAt(bestSite);
            SiteState st = world.sites[bestSite];

            bool opened = (st.flags & 2) != 0;
            bool drilling = (st.flags & 1) != 0;

            if (opened)
            {
                // вскрытый сейф не должен перекрывать скупщика рядом: подсказку
                // показываем, но идём дальше по приоритету
                prompt = site.title + ": уже вскрыт";
            }
            else
            {
                if (drilling)
                {
                    float k = Mathf.Clamp01(st.progress / Mathf.Max(1f, site.drillTime));
                    prompt = site.title + ": бур " + Mathf.RoundToInt(k * 100f) + "%";
                }
                else
                {
                    prompt = drills > 0
                        ? "[E] поставить бур — " + site.title + " (" + Mathf.RoundToInt(site.drillTime) + " с)"
                        : site.title + ": нужен бур";

                    if (drills > 0 && Input.GetKeyDown(KeyCode.E)) CmdUseSite(bestSite);
                }

                return;
            }
        }

        // магазин: E — бур, F — патроны
        if (world.ShopPoint != null)
        {
            float d = Vector3.Distance(transform.position, world.ShopPoint.transform.position);
            if (d < world.ShopPoint.radius + 2.5f)
            {
                prompt = "[E] бур $" + DrillCatalog.MiniPrice + "   [F] патроны $" + world.ShopPoint.ammoPrice +
                         "   [G] броня $" + world.ShopPoint.armorPrice;
                if (Input.GetKeyDown(KeyCode.E)) CmdBuyDrill();
                if (Input.GetKeyDown(KeyCode.F)) CmdBuyAmmo();
                if (Input.GetKeyDown(KeyCode.G)) CmdBuyArmor();
                return;
            }
        }

        // скупщик: E — сдать всё
        if (world.FencePoint != null)
        {
            float d = Vector3.Distance(transform.position, world.FencePoint.transform.position);
            if (d < world.FencePoint.radius + 2.5f)
            {
                int sum = LootValue();
                prompt = sum > 0
                    ? "[E] сдать добычу за $" + sum
                    : "скупщик: принеси добычу (" + inventory.Count + " вид.)";
                if (sum > 0 && Input.GetKeyDown(KeyCode.E)) CmdSell();
            }
        }
    }

    public int LootValue()
    {
        int sum = 0;
        for (int i = 0; i < inventory.Count; i++)
        {
            ItemData item = ItemCatalog.GetByIndex(inventory[i].itemIndex);
            if (item != null) sum += item.value * inventory[i].count;
        }
        return sum;
    }

    [Command]
    void CmdUseSite(int index)
    {
        NetWorld world = NetWorld.World;
        if (world != null) world.ServerStartDrill(index, this);
    }

    [Command]
    void CmdPickBag(int bagId)
    {
        NetWorld world = NetWorld.World;
        if (world != null) world.ServerPickup(bagId, this);
    }

    [Command]
    void CmdBuyDrill()
    {
        NetWorld world = NetWorld.World;
        if (world == null || world.ShopPoint == null) return;

        float d = Vector3.Distance(transform.position, world.ShopPoint.transform.position);
        if (d > world.ShopPoint.radius + 4f) return;

        int cost = DrillCatalog.MiniPrice;
        if (money < cost) { ServerNotify("Не хватает денег на бур"); return; }

        money -= cost;
        drills++;
        ServerNotify("Куплен бур ($" + cost + ")");
    }

    [Command]
    void CmdBuyAmmo()
    {
        NetWorld world = NetWorld.World;
        if (world == null || world.ShopPoint == null) return;

        float d = Vector3.Distance(transform.position, world.ShopPoint.transform.position);
        if (d > world.ShopPoint.radius + 4f) return;

        int cost = world.ShopPoint.ammoPrice;
        if (money < cost) { ServerNotify("Не хватает денег на патроны"); return; }

        money -= cost;
        ammo = magSize;
        ServerNotify("Патроны куплены ($" + cost + ")");
    }

    [Command]
    void CmdBuyArmor()
    {
        NetWorld world = NetWorld.World;
        if (world == null || world.ShopPoint == null) return;

        float d = Vector3.Distance(transform.position, world.ShopPoint.transform.position);
        if (d > world.ShopPoint.radius + 4f) return;

        int cost = world.ShopPoint.armorPrice;
        if (armor >= 100) { ServerNotify("Броня уже целая"); return; }
        if (money < cost) { ServerNotify("Не хватает денег на броню"); return; }

        money -= cost;
        armor = 100;
        ServerNotify("Броня надета ($" + cost + ")");
    }

    [Command]
    void CmdSell()
    {
        NetWorld world = NetWorld.World;
        if (world == null || world.FencePoint == null) return;

        float d = Vector3.Distance(transform.position, world.FencePoint.transform.position);
        if (d > world.FencePoint.radius + 4f) return;

        int sum = LootValue();
        if (sum <= 0) return;

        int kinds = inventory.Count;
        money += sum;
        inventory.Clear();

        ServerNotify("Скупщик заплатил $" + sum + " за " + kinds + " вид.");
        Debug.Log("[Net] игрок " + netId + " сдал добычу на $" + sum + ", теперь $" + money);
    }

    [Server]
    public void ServerAddItem(int itemIndex)
    {
        if (itemIndex < 0) return;

        for (int i = 0; i < inventory.Count; i++)
        {
            if (inventory[i].itemIndex != itemIndex) continue;
            inventory[i] = new InvSlotState { itemIndex = (short)itemIndex, count = inventory[i].count + 1 };
            return;
        }

        inventory.Add(new InvSlotState { itemIndex = (short)itemIndex, count = 1 });
    }

    [Server]
    public void ServerNotify(string text)
    {
        RpcNotify(text);
    }

    [ClientRpc]
    void RpcNotify(string text)
    {
        if (isLocalPlayer && GameHub.I != null) GameHub.I.Notify(text);
    }

    void Pose()
    {        if (rig == null) return;

        float bodyYaw = transform.eulerAngles.y;
        float headYaw = Mathf.Clamp(Mathf.DeltaAngle(bodyYaw, yaw * Mathf.Rad2Deg), -55f, 55f);

        rig.Pose(phase, moveAmt, headYaw, pitch, recoil);
        rig.SetDead(!IsAlive);
    }

    void Shoot()
    {
        if (fireCd > 0f) fireCd -= Time.deltaTime;
        if (Input.GetKeyDown(KeyCode.R)) { ammo = magSize; }
        if (!Input.GetMouseButton(0) || fireCd > 0f || cam == null) return;
        if (ammo <= 0) return;

        fireCd = 0.16f;
        ammo--;
        recoil = 1f;
        Sfx.Gunshot();

        Vector3 origin = cam.transform.position;
        Vector3 dir = cam.transform.forward;

        RaycastHit[] hits = Physics.RaycastAll(origin, dir, 140f, ~0, QueryTriggerInteraction.Ignore);
        float bestDist = 9999f;
        RaycastHit best = new RaycastHit();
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

        Vector3 end = found ? best.point : origin + dir * 140f;

        if (found)
        {
            NetworkPlayer target = best.collider.GetComponentInParent<NetworkPlayer>();
            if (target != null && target != this)
                CmdApplyDamage(target, 26f);

            CopNet cop = best.collider.GetComponentInParent<CopNet>();
            if (cop != null)
                CmdHitCop(cop, 34f);
        }

        CmdNoise(transform.position);

        if (tracer != null)
        {
            tracer.enabled = true;
            tracer.SetPosition(0, transform.position + Vector3.up * 1.25f + transform.forward * 0.45f);
            tracer.SetPosition(1, end);
            tracerT = 0.06f;
        }
    }

    [Command(channel = Channels.Unreliable)]
    void CmdApplyDamage(NetworkPlayer target, float amount)
    {
        if (target == null) return;
        target.ServerHit(amount);
    }

    [Command(channel = Channels.Unreliable)]
    void CmdHitCop(CopNet cop, float amount)
    {
        if (cop == null) return;
        cop.ServerDamage(amount, transform.position);
    }

    [Server]
    void ServerTick()
    {
        if (health <= 0f) return;

        if (wanted <= 0) { cleanTimer = 0f; return; }

        cleanTimer += Time.deltaTime;
        if (cleanTimer < 15f) return;

        cleanTimer = 0f;
        wanted = Mathf.Max(0, wanted - 1);
        Debug.Log("[Net] розыск упал до " + wanted);
    }

    // Единая точка урона на сервере: и пули игрока, и выстрелы копов идут сюда.
    [Server]
    public void ServerHit(float amount)
    {
        if (!IsAlive) return;

        // броня съедает 60% урона, пока не кончится
        if (armor > 0)
        {
            int absorbed = Mathf.Min(armor, Mathf.RoundToInt(amount * 0.6f));
            armor -= absorbed;
            amount -= absorbed;
        }

        health = Mathf.Max(0f, health - amount);
        wanted = Mathf.Clamp(wanted + 1, 0, 5);
        cleanTimer = 0f;
        TargetHurt();
        Debug.Log("[Net] игрок " + netId + " получил " + amount + ", hp=" + health);

        if (health > 0f) return;

        health = 0f;
        ServerDropAll();
        Debug.Log("[Net] игрок " + netId + " убит");
        RespawnAfter(4f);
    }

    // Смерть = потеря добычи и части денег: иначе рейд без риска.
    [Server]
    void ServerDropAll()
    {
        int lost = LootValue();
        inventory.Clear();
        money = Mathf.RoundToInt(money * 0.8f);
        RpcRaidResult(false, lost, 0f);
        ServerNotify("Ты погиб: добыча потеряна, −20% денег");
    }

    // Эвакуация: добыча автоматически уходит скупщику, розыск гаснет.
    [Server]
    public void ServerExtract(int sum)
    {
        money += sum;
        inventory.Clear();
        wanted = 0;
        evacProgress = 0f;
        raids++;

        RpcExtracted(City.SpawnPoint, sum);
        RpcRaidResult(true, sum, 0f);
        ServerNotify("Эвакуация: добыча сдана за $" + sum);
    }

    [ClientRpc]
    void RpcRaidResult(bool win, int sum, float offset)
    {
        if (!isLocalPlayer) return;

        raidCard = true;
        raidWin = win;
        raidSum = sum;
        raidCardTimer = 4.5f;
    }

    [ClientRpc]
    void RpcExtracted(Vector3 pos, int sum)
    {
        if (!isLocalPlayer) return;
        Sfx.Pickup();
        Teleport(pos);
    }

    [Server]
    public void ServerAddWanted(int amount)
    {
        wanted = Mathf.Clamp(wanted + amount, 0, 5);
        cleanTimer = 0f;
    }

    // Арест: гасим розыск и увозим владельца в участок.
    [Server]
    public void ServerArrest()
    {
        wanted = 0;
        cleanTimer = 0f;
        RpcArrest(City.JailPoint);
        Debug.Log("[Net] игрок " + netId + " задержан");
    }

    [ClientRpc]
    void RpcArrest(Vector3 pos)
    {
        if (!isLocalPlayer) return;
        Sfx.Arrest();
        Teleport(pos);
        Debug.Log("[Net] арест: телепорт в участок " + pos);
        if (GameHub.I != null) GameHub.I.Notify("Тебя задержали: розыск сброшен");
    }

    [TargetRpc]
    void TargetHurt()
    {
        Sfx.Hit();
    }

    [Server]
    void RespawnAfter(float delay)
    {
        StartCoroutine(RespawnRoutine(delay));
    }

    [Server]
    System.Collections.IEnumerator RespawnRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);

        health = maxHealth;
        ammo = magSize;
        wanted = 0;
        RpcTeleport(City.SpawnPoint);
    }

    [ClientRpc]
    void RpcTeleport(Vector3 pos)
    {
        if (!isLocalPlayer) return;
        Teleport(pos);
    }

    void Teleport(Vector3 pos)
    {
        if (cc == null) return;
        cc.enabled = false;
        transform.position = pos;
        cc.enabled = true;
    }

    void SendTransform()
    {
        sendTimer += Time.deltaTime;
        if (sendTimer < 0.05f) return;

        sendTimer = 0f;
        CmdSetTransform(transform.position, transform.eulerAngles.y);
    }

    [Command(channel = Channels.Unreliable)]
    void CmdSetTransform(Vector3 pos, float y)
    {
        netPos = pos;
        netYaw = y;
    }

    // Шум выстрела: копы в радиусе идут проверять.
    [Command(channel = Channels.Unreliable)]
    void CmdNoise(Vector3 pos)
    {
        CopNet.HearNoise(pos, 45f);
    }

    public void TakeDamage(float amount, Vector3 from)
    {
        if (!isServer) return;
        ServerHit(amount);
    }
}
