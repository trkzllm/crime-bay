using UnityEngine;

// Контейнер: ящик, сейф или тайник. Вскрывается по таймеру, шумит, выкидывает сумку.
public class LootContainer : Interactable
{
    public enum ContainerType { Box, Safe, Cache }

    public ContainerType containerType = ContainerType.Box;
    public int lootTier = 0;
    public int itemCount = 3;
    public float lockTime = 15f;

    public bool opened;

    float lockTimer;
    Renderer meshRenderer;
    Color baseColor = Color.gray;

    protected override void Awake()
    {
        base.Awake();
        meshRenderer = GetComponent<Renderer>();
        if (meshRenderer != null && meshRenderer.sharedMaterial != null)
            baseColor = meshRenderer.sharedMaterial.color;
    }

    public override string Label(ThirdPersonPlayer p)
    {
        if (opened) return "Контейнер пуст";
        if (lockTimer > 0f) return "Вскрытие… " + Mathf.CeilToInt(lockTimer) + " с";
        return "[E] Вскрыть (" + TypeName() + ") — " + Mathf.CeilToInt(lockTime) + " с";
    }

    string TypeName()
    {
        switch (containerType)
        {
            case ContainerType.Safe: return "сейф";
            case ContainerType.Cache: return "тайник";
            default: return "ящик";
        }
    }

    public override void Use(ThirdPersonPlayer p)
    {
        if (opened || lockTimer > 0f) return;

        lockTimer = lockTime;
        if (GameHub.I != null) GameHub.I.RaiseAlarm(lockTime + 30f);
    }

    void Update()
    {
        if (lockTimer <= 0f) return;

        lockTimer -= Time.deltaTime;
        if (meshRenderer != null)
        {
            float k = 1f - Mathf.Clamp01(lockTimer / Mathf.Max(0.01f, lockTime));
            meshRenderer.material.color = Color.Lerp(baseColor, new Color(1f, 0.85f, 0.3f), k);
        }

        if (lockTimer <= 0f) Open();
    }

    void Open()
    {
        opened = true;

        ItemData[] set = lootTier >= 2 ? LootCatalog.Tier3 : (lootTier == 1 ? LootCatalog.Tier2 : LootCatalog.Tier1);
        Vector3 dropAt = transform.position + transform.forward * 1.2f + Vector3.up * 0.6f;

        LootBag.Spawn(dropAt, set, itemCount);

        if (meshRenderer != null) meshRenderer.material.color = new Color(0.25f, 0.25f, 0.27f);
        if (GameHub.I != null) GameHub.I.Notify(TypeName() + " вскрыт");
    }
}
