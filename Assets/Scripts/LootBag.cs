using System.Collections.Generic;
using UnityEngine;

// Сумка с добычей: лежит на земле, светится цветом редкости, подбирается вплотную.
public class LootBag : Interactable
{
    public List<ItemData> items = new List<ItemData>();

    Transform mesh;
    Light glow;
    float t;

    public int TotalValue
    {
        get
        {
            int sum = 0;
            for (int i = 0; i < items.Count; i++) sum += items[i].value;
            return sum;
        }
    }

    public static LootBag Spawn(Vector3 pos, ItemData item)
    {
        if (item == null) return null;
        return Spawn(pos, new ItemData[] { item }, 1);
    }

    public static LootBag Spawn(Vector3 pos, ItemData[] set, int count)
    {
        if (set == null || set.Length == 0) return null;

        GameObject go = new GameObject("LootBag");
        go.transform.position = new Vector3(pos.x, 0.6f, pos.z);

        LootBag bag = go.AddComponent<LootBag>();
        for (int i = 0; i < count; i++)
        {
            ItemData pick = LootCatalog.RandomFrom(set);
            if (pick != null) bag.items.Add(pick);
        }
        bag.radius = 2.2f;
        bag.Build();
        return bag;
    }

    void Build()
    {
        Color main = items.Count > 0 ? RarityColor(items[0].rarity) : Color.yellow;

        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Collider c = box.GetComponent<Collider>();
        if (c != null) { c.enabled = false; Destroy(c); }
        box.transform.SetParent(transform, false);
        box.transform.localScale = new Vector3(0.34f, 0.4f, 0.34f);
        Renderer r = box.GetComponent<Renderer>();
        Material mat = Fx.Mat(main);
        if (r != null && mat != null) r.sharedMaterial = mat;
        mesh = box.transform;

        GameObject lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(transform, false);
        glow = lightGo.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.range = 3.2f;
        glow.intensity = 1.3f;
        glow.color = main;
    }

    public static Color RarityColor(string rarity)
    {
        switch (rarity)
        {
            case "uncommon": return new Color(0.35f, 0.9f, 0.4f);
            case "rare": return new Color(0.4f, 0.7f, 1f);
            case "epic": return new Color(0.85f, 0.5f, 1f);
            case "legendary": return new Color(1f, 0.82f, 0.28f);
            default: return new Color(0.75f, 0.75f, 0.75f);
        }
    }

    public override string Label(ThirdPersonPlayer p)
    {
        if (items.Count == 0) return "Пустая сумка";
        if (items.Count == 1) return "[E] Взять " + items[0].name + " — $" + items[0].value;
        return "[E] Взять добычу ×" + items.Count + " — $" + TotalValue;
    }

    public override void Use(ThirdPersonPlayer p)
    {
        if (items.Count == 0) return;

        int taken = 0;
        int value = 0;
        for (int i = 0; i < items.Count; i++)
        {
            if (p.TryAddToRaidInventory(items[i]))
            {
                taken++;
                value += items[i].value;
            }
        }

        if (taken == 0)
        {
            if (GameHub.I != null) GameHub.I.Notify("Сумка переполнена — сбрось вес");
            return;
        }

        if (GameHub.I != null) GameHub.I.Notify("В сумку: " + taken + " шт. на $" + value);
        Destroy(gameObject);
    }

    void Update()
    {
        t += Time.deltaTime;

        if (mesh != null)
        {
            mesh.Rotate(0f, 60f * Time.deltaTime, 0f, Space.Self);
            mesh.localPosition = new Vector3(0f, Mathf.Sin(t * 2.2f) * 0.08f, 0f);
        }

        if (glow != null) glow.intensity = 1f + Mathf.Sin(t * 3f) * 0.45f;
    }
}
