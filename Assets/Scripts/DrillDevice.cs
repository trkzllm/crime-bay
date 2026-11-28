using System.Collections.Generic;
using UnityEngine;

// Физический бур: станина, мотор, вращающееся сверло, искры и свет.
public class DrillDevice : MonoBehaviour
{
    Transform shaft;
    Transform bit;
    Light glow;
    Material sparkMat;
    float sparkTimer;

    class Spark
    {
        public Transform t;
        public Vector3 v;
        public float life;
    }

    readonly List<Spark> sparks = new List<Spark>();

    public static DrillDevice Spawn(DrillSite site)
    {
        GameObject go = new GameObject("Drill");
        go.transform.position = site.transform.position + site.transform.forward * 0.62f + Vector3.up * 0.55f;
        go.transform.rotation = site.transform.rotation;
        DrillDevice d = go.AddComponent<DrillDevice>();
        d.Build();
        return d;
    }

    Transform Part(PrimitiveType type, Vector3 pos, Vector3 scale, Material m, Transform parent)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        Collider c = go.GetComponent<Collider>();
        if (c != null) { c.enabled = false; Destroy(c); }
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Renderer r = go.GetComponent<Renderer>();
        if (r != null && m != null) r.sharedMaterial = m;
        return go.transform;
    }

    void Build()
    {
        Material metal = Fx.Mat(new Color(0.34f, 0.36f, 0.4f));
        Material dark = Fx.Mat(new Color(0.18f, 0.19f, 0.22f));
        Material accent = Fx.Mat(new Color(0.92f, 0.55f, 0.12f));
        sparkMat = Fx.Mat(new Color(1f, 0.78f, 0.35f));

        // станина
        Part(PrimitiveType.Cube, new Vector3(0f, -0.5f, 0f), new Vector3(0.62f, 0.1f, 0.62f), dark, transform);
        Part(PrimitiveType.Cube, new Vector3(0f, -0.22f, -0.12f), new Vector3(0.3f, 0.46f, 0.24f), metal, transform);

        // мотор
        Part(PrimitiveType.Cube, new Vector3(0f, 0.08f, -0.1f), new Vector3(0.34f, 0.3f, 0.34f), metal, transform);
        Part(PrimitiveType.Cube, new Vector3(0f, 0.25f, -0.1f), new Vector3(0.36f, 0.06f, 0.36f), accent, transform);

        // сверло
        shaft = new GameObject("Shaft").transform;
        shaft.SetParent(transform, false);
        shaft.localPosition = new Vector3(0f, 0.06f, 0.08f);

        Transform rod = Part(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.06f, 0.2f, 0.06f), metal, shaft);
        rod.localRotation = Quaternion.Euler(90f, 0f, 0f);

        bit = new GameObject("Bit").transform;
        bit.SetParent(transform, false);
        bit.localPosition = new Vector3(0f, 0.06f, 0.5f);

        Transform tip = Part(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.035f, 0.1f, 0.035f), accent, bit);
        tip.localRotation = Quaternion.Euler(90f, 0f, 0f);

        // свет
        GameObject lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.06f, 0.55f);
        glow = lightGo.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.range = 4.5f;
        glow.intensity = 1.6f;
        glow.color = new Color(1f, 0.7f, 0.35f);
    }

    void Update()
    {
        if (shaft != null) shaft.Rotate(0f, 1600f * Time.deltaTime, 0f, Space.Self);
        if (bit != null) bit.Rotate(0f, 2400f * Time.deltaTime, 0f, Space.Self);
        if (glow != null) glow.intensity = 1.1f + Mathf.PingPong(Time.time * 5f, 0.9f);

        sparkTimer -= Time.deltaTime;
        if (sparkTimer <= 0f)
        {
            sparkTimer = 0.05f;
            SpawnSpark();
        }

        for (int i = sparks.Count - 1; i >= 0; i--)
        {
            Spark s = sparks[i];
            s.life -= Time.deltaTime;
            if (s.life <= 0f)
            {
                Destroy(s.t.gameObject);
                sparks.RemoveAt(i);
                continue;
            }
            s.v.y -= 6f * Time.deltaTime;
            s.t.position += s.v * Time.deltaTime;
            s.t.localScale = Vector3.one * Mathf.Max(0.008f, 0.06f * s.life);
        }
    }

    void SpawnSpark()
    {
        if (sparkMat == null || bit == null) return;
        if (sparks.Count > 40) return;

        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Collider c = go.GetComponent<Collider>();
        if (c != null) { c.enabled = false; Destroy(c); }
        go.transform.position = bit.position;
        go.transform.localScale = Vector3.one * 0.06f;
        go.GetComponent<Renderer>().sharedMaterial = sparkMat;

        sparks.Add(new Spark
        {
            t = go.transform,
            v = new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.4f, 2.2f), Random.Range(0.2f, 1.6f)),
            life = Random.Range(0.25f, 0.5f)
        });
    }
}
