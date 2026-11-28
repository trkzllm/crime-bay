using System.Collections.Generic;
using Mirror;
using UnityEngine;

// Сетевой полицейский: AI живёт только на сервере, клиенты видят интерполяцию и модель.
// Позиция и состояние идут SyncVar, выстрелы — ClientRpc с трассером.
// Умеет откликаться на тревогу: телепорт к месту и краткое ускорение (интерфейс IResponder).
public class CopNet : NetworkBehaviour, IDamageable, IResponder
{
    public static readonly List<CopNet> All = new List<CopNet>();

    [Header("Бой")]
    public float maxHp = 100f;
    public float damage = 7f;
    public float missChance = 0.38f;
    public float sightRange = 26f;
    public float arrestRange = 2.6f;
    public float arrestTime = 1.1f;

    [Header("Движение")]
    public float chaseSpeed = 4.4f;
    public float patrolSpeed = 1.7f;
    public float reviveTime = 18f;
    public float warpCooldown = 7f;
    public float boostMultiplier = 1.75f;

    [SyncVar] Vector3 netPos;
    [SyncVar] float netYaw;
    [SyncVar] float hp;
    [SyncVar] bool down;
    [SyncVar] double boostUntil;

    // серверное состояние, клиентам не нужно
    public Vector3 home;
    Vector3 wander;
    Vector3 alertPoint;
    Vector3 vel;
    float wanderT;
    float alertT;
    float fireCd;
    float arrestTouch;
    float reviveT;
    float warpReady;
    float boostMul = 1f;

    CharacterController cc;
    HumanoidRig rig;
    LineRenderer tracer;
    Light boostLight;
    float warpFlash;

    // визуал (нужен и серверу-хосту, и клиентам)
    Vector3 lastSeen;
    float phase;
    float moveAmt;
    float tracerT;

    public bool IsAlive { get { return !down; } }
    public float Health { get { return hp; } }

    void Awake()
    {
        cc = GetComponent<CharacterController>();
    }

    void OnEnable()
    {
        All.Add(this);
        Responders.Register(this);
    }

    void OnDisable()
    {
        All.Remove(this);
        Responders.Unregister(this);
    }

    public override void OnStartServer()
    {
        hp = maxHp;
        netPos = transform.position;
        netYaw = transform.eulerAngles.y;
        wander = transform.position;
        Debug.Log("[Cop] сервер заспавнил копа " + transform.position);
    }

    public override void OnStartClient()
    {
        BuildBody();
        transform.position = netPos;
        transform.rotation = Quaternion.Euler(0f, netYaw, 0f);
        lastSeen = netPos;
        Debug.Log("[Cop] клиент видит копа " + netPos + " netId=" + netId);
    }

    void BuildBody()
    {
        Color shirt = Random.value < 0.5f ? Palette.CopShirt
            : (Random.value < 0.5f ? Palette.CopShirtB : Palette.CopShirtC);

        rig = HumanoidRig.Build(transform,
            Palette.Skin,          // кожа
            shirt,                 // форма
            Palette.CopPants,      // штаны
            Palette.CopBoots,      // ботинки
            Palette.PlayerHair,    // волосы
            true);

        tracer = Fx.Tracer(transform, Palette.NeonCool,
            Palette.Alpha(Palette.NeonCool, 0f), 0.03f);

        GameObject lightGo = new GameObject("Boost");
        lightGo.transform.SetParent(transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        boostLight = lightGo.AddComponent<Light>();
        boostLight.type = LightType.Point;
        boostLight.color = Palette.NeonCool;
        boostLight.range = 3.5f;
        boostLight.intensity = 0f;
        boostLight.shadows = LightShadows.None;

        Fx.CharacterLight(transform, Palette.NeonCool, 5f, 0.5f);
    }

    // ---------- шум на сервере ----------
    public static void HearNoise(Vector3 pos, float radius)
    {
        if (!NetworkServer.active) return;

        for (int i = 0; i < All.Count; i++)
        {
            CopNet c = All[i];
            if (c == null || c.down) continue;
            if (Vector3.Distance(c.transform.position, pos) > radius) continue;
            c.Alert(pos, 9f);
        }
    }

    [Server]
    public void Alert(Vector3 pos, float seconds)
    {
        alertPoint = pos;
        alertT = Mathf.Max(alertT, seconds);
    }

    void Update()
    {
        if (tracerT > 0f)
        {
            tracerT -= Time.deltaTime;
            if (tracerT <= 0f && tracer != null) tracer.enabled = false;
        }

        if (isServer) ServerTick();

        Visual();
    }

    // ---------- сервер ----------
    void ServerTick()
    {
        float dt = Time.deltaTime;

        if (down)
        {
            reviveT -= dt;
            if (reviveT <= 0f) Revive();
            return;
        }

        if (fireCd > 0f) fireCd -= dt;
        if (alertT > 0f) alertT -= dt;

        boostMul = boostUntil > NetworkTime.time ? boostMultiplier : 1f;

        NetworkPlayer target = FindTarget();

        Vector3 dir = Vector3.zero;
        float speed = 0f;

        if (target != null)
        {
            float dist = Vector3.Distance(transform.position, target.transform.position);

            if (dist < sightRange && fireCd <= 0f && CanSee(target)) ShootAt(target);

            if (dist < arrestRange)
            {
                arrestTouch += dt;
                faceTo(target.transform.position - transform.position, dt);
                if (arrestTouch >= arrestTime)
                {
                    arrestTouch = 0f;
                    target.ServerArrest();
                }
            }
            else
            {
                arrestTouch = 0f;
                dir = Flat(target.transform.position - transform.position);
                speed = chaseSpeed * boostMul;
            }
        }
        else if (alertT > 0f)
        {
            dir = Flat(alertPoint - transform.position);
            if (dir.magnitude < 1.6f) { dir = Vector3.zero; speed = 0f; }
            else speed = chaseSpeed * 0.85f * boostMul;
        }
        else
        {
            wanderT -= dt;
            if (wanderT <= 0f)
            {
                wanderT = Random.Range(2.5f, 5f);
                wander = home + new Vector3(Random.Range(-9f, 9f), 0f, Random.Range(-9f, 9f));
            }

            dir = Flat(wander - transform.position);
            if (dir.magnitude < 1.2f) { dir = Vector3.zero; speed = 0f; }
            else speed = patrolSpeed * boostMul;
        }

        if (dir.sqrMagnitude > 0.01f) faceTo(dir, dt);

        if (cc.isGrounded && vel.y < 0f) vel.y = -2f;
        vel.y -= 20f * dt;
        cc.Move(dir * speed * dt + Vector3.up * vel.y * dt);

        netPos = transform.position;
        netYaw = transform.eulerAngles.y;
    }

    void faceTo(Vector3 dir, float dt)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;
        Quaternion want = Quaternion.LookRotation(dir.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-8f * dt));
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    NetworkPlayer FindTarget()
    {
        NetworkPlayer best = null;
        float bestDist = 999f;

        for (int i = 0; i < NetworkPlayer.All.Count; i++)
        {
            NetworkPlayer p = NetworkPlayer.All[i];
            if (p == null || !p.IsAlive || p.wanted <= 0) continue;

            float d = Vector3.Distance(transform.position, p.transform.position);
            if (d > 90f || d >= bestDist) continue;

            bestDist = d;
            best = p;
        }

        return best;
    }

    bool CanSee(NetworkPlayer p)
    {
        Vector3 eye = transform.position + Vector3.up * 1.5f;
        Vector3 chest = p.transform.position + Vector3.up * 1.1f;
        Vector3 d = chest - eye;
        float len = d.magnitude;
        if (len < 0.2f) return true;
        d /= len;

        RaycastHit[] hits = Physics.RaycastAll(eye, d, len + 0.4f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        Transform first = null;

        for (int i = 0; i < hits.Length; i++)
        {
            Transform t = hits[i].transform;
            if (t == transform || t.IsChildOf(transform)) continue;
            if (hits[i].distance < best)
            {
                best = hits[i].distance;
                first = t;
            }
        }

        if (first == null) return false;
        return first == p.transform || first.IsChildOf(p.transform);
    }

    void ShootAt(NetworkPlayer p)
    {
        fireCd = Random.Range(0.7f, 1.05f);

        Vector3 eye = transform.position + Vector3.up * 1.6f;
        Vector3 aim = p.transform.position + Vector3.up * 1.15f;
        Vector3 dir = (aim - eye).normalized;

        bool hit = Random.value > missChance;
        Vector3 end = hit ? aim : eye + dir * 40f + Random.insideUnitSphere * 1.4f;

        if (hit) p.ServerHit(damage);

        RpcShot(eye + dir * 0.6f, end);
    }

    [ClientRpc]
    void RpcShot(Vector3 from, Vector3 to)
    {
        if (tracer != null)
        {
            tracer.enabled = true;
            tracer.SetPosition(0, from);
            tracer.SetPosition(1, to);
        }
        tracerT = 0.07f;
        Sfx.CopShotAt(from);
    }

    [Server]
    public void ServerDamage(float amount, Vector3 from)
    {
        if (down) return;

        hp = Mathf.Max(0f, hp - amount);
        if (hp > 0f) return;

        down = true;
        reviveT = reviveTime;
        arrestTouch = 0f;
        if (cc != null) cc.enabled = false;

        RpcDowned();

        NetworkPlayer shooter = null;
        float best = 999f;
        for (int i = 0; i < NetworkPlayer.All.Count; i++)
        {
            NetworkPlayer p = NetworkPlayer.All[i];
            if (p == null || !p.IsAlive) continue;
            float d = Vector3.Distance(p.transform.position, from);
            if (d < best) { best = d; shooter = p; }
        }
        if (shooter != null && best < 40f) shooter.ServerAddWanted(1);

        Debug.Log("[Cop] коп нейтрализован");
    }

    [ClientRpc]
    void RpcDowned()
    {
        Sfx.CopDownAt(transform.position);
        if (rig != null) rig.SetDead(true);
    }

    [Server]
    void Revive()
    {
        hp = maxHp;
        down = false;
        reviveT = 0f;
        alertT = 0f;

        transform.position = home;
        netPos = home;

        if (cc != null) cc.enabled = true;

        RpcRevived();
        Debug.Log("[Cop] коп снова в строю");
    }

    [ClientRpc]
    void RpcRevived()
    {
        if (rig != null) rig.SetDead(false);
    }

    // ---------- отклик на тревогу (IResponder) ----------
    public Vector3 Position
    {
        get { return transform.position; }
    }

    public bool CanWarp
    {
        get { return !down && Time.time >= warpReady; }
    }

    [Server]
    public void Warp(Vector3 pos)
    {
        warpReady = Time.time + warpCooldown;

        if (cc != null) cc.enabled = false;
        transform.position = pos + Vector3.up * 0.2f;
        if (cc != null) cc.enabled = true;

        vel = Vector3.zero;
        netPos = transform.position;
        netYaw = transform.eulerAngles.y;

        RpcWarp(netPos);
        Debug.Log("[Cop] телепорт к " + netPos.ToString("F1"));
    }

    [Server]
    public void Boost(float seconds)
    {
        boostUntil = NetworkTime.time + seconds;
        Debug.Log("[Cop] ускорение на " + seconds + " c");
    }

    [ClientRpc]
    void RpcWarp(Vector3 pos)
    {
        warpFlash = 0.45f;
    }

    // интерфейс для пуль игрока
    public void TakeDamage(float amount, Vector3 from)
    {
        if (!isServer) return;
        ServerDamage(amount, from);
    }

    // ---------- визуал ----------
    void Visual()
    {
        if (!isServer)
        {
            transform.position = Vector3.Lerp(transform.position, netPos, 1f - Mathf.Exp(-14f * Time.deltaTime));
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, netYaw, 0f),
                1f - Mathf.Exp(-10f * Time.deltaTime));
        }

        if (boostLight != null)
        {
            bool boosted = boostUntil > NetworkTime.time;
            float flash = warpFlash > 0f ? warpFlash * 8f : 0f;
            if (warpFlash > 0f) warpFlash -= Time.deltaTime;

            boostLight.intensity = Mathf.Lerp(boostLight.intensity, (boosted ? 1.2f : 0f) + flash, 1f - Mathf.Exp(-12f * Time.deltaTime));
        }

        if (rig == null) return;

        if (down)
        {
            rig.SetDead(true);
            return;
        }

        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        float speed = (transform.position - lastSeen).magnitude / dt;
        lastSeen = transform.position;

        moveAmt = Mathf.Lerp(moveAmt, speed > 0.2f ? 1f : 0f, 1f - Mathf.Exp(-9f * dt));
        phase += dt * (2f + (speed > 3f ? 8f : 5f) * moveAmt);

        rig.SetDead(false);
        rig.Pose(phase, moveAmt, 0f, 0f, 0f);
    }
}
