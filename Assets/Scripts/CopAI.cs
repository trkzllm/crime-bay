using System.Collections.Generic;
using UnityEngine;

// Патрульный: ходит по району, при тревоге ищет игрока, стреляет, задерживает.
[RequireComponent(typeof(CharacterController))]
public class CopAI : MonoBehaviour, IDamageable
{
    public static readonly List<CopAI> All = new List<CopAI>();

    public float hp = 100f;
    public float chaseSpeed = 4.4f;
    public float patrolSpeed = 1.7f;
    public float damage = 7f;
    public bool down;
    public float downTimer;
    public Vector3 home;

    CharacterController cc;
    HumanoidRig rig;
    Vector3 vel;
    Vector3 wander;
    float wanderT;
    float fireCd;
    float arrestTouch;
    float tracerT;
    float phase;
    float moveAmt;
    float hitFlash;
    LineRenderer tracer;

    public bool IsAlive { get { return !down; } }

    public static CopAI Spawn(Vector3 pos)
    {
        GameObject go = new GameObject("Cop");
        go.transform.position = pos;

        CharacterController c = go.AddComponent<CharacterController>();
        c.height = 1.8f;
        c.radius = 0.4f;
        c.center = new Vector3(0f, 0.9f, 0f);

        CopAI cop = go.AddComponent<CopAI>();
        cop.cc = c;
        cop.home = pos;
        cop.BuildBody();
        return cop;
    }

    void Awake()
    {
        All.Add(this);
    }

    void OnDestroy()
    {
        All.Remove(this);
    }

    void BuildBody()
    {
        rig = HumanoidRig.Build(transform,
            new Color(0.82f, 0.68f, 0.54f),   // кожа
            new Color(0.16f, 0.26f, 0.48f),   // форма
            new Color(0.1f, 0.13f, 0.24f),    // штаны
            new Color(0.06f, 0.06f, 0.08f),   // ботинки
            new Color(0.08f, 0.07f, 0.07f),   // волосы
            true);

        tracer = Fx.Tracer(transform, new Color(0.6f, 0.8f, 1f, 0.9f),
            new Color(0.3f, 0.5f, 1f, 0f), 0.03f);
    }

    void Update()
    {
        if (GameHub.I == null) return;

        if (down)
        {
            downTimer -= Time.deltaTime;
            if (rig != null) rig.SetDead(true);
            if (downTimer <= 0f) Destroy(gameObject);
            return;
        }

        if (tracerT > 0f)
        {
            tracerT -= Time.deltaTime;
            if (tracerT <= 0f && tracer != null) tracer.enabled = false;
        }

        ThirdPersonPlayer p = GameHub.I.player;
        if (p == null) return;

        if (fireCd > 0f) fireCd -= Time.deltaTime;
        if (hitFlash > 0f) hitFlash -= Time.deltaTime;

        float dist = Vector3.Distance(transform.position, p.transform.position);
        bool hunt = (GameHub.I.AlarmActive || p.Wanted > 0) && !p.dead && !p.arrested;

        Vector3 dir = Vector3.zero;
        float speed = 0f;

        if (hunt)
        {
            if (dist < 26f && fireCd <= 0f && LineOfSight(p)) Shoot(p);

            if (dist < 2.6f)
            {
                arrestTouch += Time.deltaTime;
                if (arrestTouch > 1.1f) { arrestTouch = 0f; p.Arrest(); }
            }
            else
            {
                arrestTouch = 0f;
                dir = p.transform.position - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f) dir.Normalize();
                speed = chaseSpeed;
            }
        }
        else
        {
            wanderT -= Time.deltaTime;
            if (wanderT <= 0f)
            {
                wanderT = Random.Range(2.5f, 5f);
                wander = home + new Vector3(Random.Range(-9f, 9f), 0f, Random.Range(-9f, 9f));
            }
            dir = wander - transform.position;
            dir.y = 0f;
            if (dir.magnitude < 1.2f) dir = Vector3.zero;
            else dir.Normalize();
            speed = patrolSpeed;
        }

        if (dir.sqrMagnitude > 0.01f)
        {
            Quaternion want = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-8f * Time.deltaTime));
        }

        if (cc.isGrounded && vel.y < 0f) vel.y = -2f;
        vel.y -= 20f * Time.deltaTime;
        cc.Move(dir * speed * Time.deltaTime + Vector3.up * vel.y * Time.deltaTime);

        moveAmt = Mathf.Lerp(moveAmt, speed > 0.1f ? 1f : 0f, 1f - Mathf.Exp(-9f * Time.deltaTime));
        phase += Time.deltaTime * (2f + (speed > 3f ? 8f : 5f) * moveAmt);

        if (rig != null)
        {
            rig.Pose(phase, moveAmt, 0f, 0f, 0f);
            rig.SetDead(false);
        }
    }

    bool LineOfSight(ThirdPersonPlayer p)
    {
        Vector3 eye = transform.position + Vector3.up * 1.5f;
        Vector3 chest = p.transform.position + Vector3.up * 1.1f;
        Vector3 d = chest - eye;
        float len = d.magnitude;
        if (len < 0.2f) return true;
        d /= len;

        // луч идёт на всю длину и добирает чуть дальше цели: стена вплотную к игроку
        // тоже должна перекрывать обзор. Первое, во что попали, решает дело.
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

    void Shoot(ThirdPersonPlayer p)
    {
        fireCd = Random.Range(0.7f, 1.05f);

        Vector3 eye = transform.position + Vector3.up * 1.6f;
        Vector3 aim = p.transform.position + Vector3.up * 1.15f;
        Vector3 dir = (aim - eye).normalized;

        bool hit = Random.value < 0.62f;
        Vector3 end = hit ? aim : eye + dir * 40f + Random.insideUnitSphere * 1.4f;

        if (tracer != null)
        {
            tracer.enabled = true;
            tracer.SetPosition(0, eye + dir * 0.6f);
            tracer.SetPosition(1, end);
            tracerT = 0.07f;
        }

        if (hit) p.TakeDamage(damage, transform.position);
    }

    public void TakeDamage(float amount, Vector3 from)
    {
        if (down) return;
        hp -= amount;
        hitFlash = 0.15f;
        if (hp > 0f) return;

        down = true;
        downTimer = 18f;
        if (cc != null) cc.enabled = false;

        if (rig != null) rig.SetDead(true);

        if (GameHub.I != null)
        {
            GameHub.I.Notify("Полицейский нейтрализован");
            if (GameHub.I.player != null) GameHub.I.player.AddWanted(1);
        }
    }
}
