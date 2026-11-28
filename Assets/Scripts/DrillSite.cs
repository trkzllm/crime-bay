using UnityEngine;

// Сейф или хранилище: ставишь бур и уходишь. Тревога — с момента установки.
public class DrillSite : Interactable
{
    public enum Kind { Safe, Vault }

    public Kind kind = Kind.Safe;
    public float drillTime = 22f;
    public int lootCount = 2;
    public ItemData[] lootSet;
    public string title = "Сейф";

    public bool opened;
    public DrillDevice device;

    float progress;

    public float Progress01
    {
        get { return drillTime <= 0f ? 0f : Mathf.Clamp01(progress / drillTime); }
    }

    public override string Label(ThirdPersonPlayer p)
    {
        if (opened) return title + ": вскрыт";
        if (device != null)
            return title + ": бур работает — " + Mathf.RoundToInt(progress / drillTime * 100f) + "%";

        if (kind == Kind.Vault)
        {
            if (p.bigDrills <= 0) return title + ": нужен бур ($" + DrillCatalog.BigPrice + " в магазине)";
            return "[E] Поставить бур — " + Mathf.RoundToInt(drillTime) + " с";
        }

        if (p.miniDrills <= 0) return title + ": нужен мини-бур ($" + DrillCatalog.MiniPrice + " в магазине)";
        return "[E] Поставить мини-бур — " + Mathf.RoundToInt(drillTime) + " с";
    }

    public override void Use(ThirdPersonPlayer p)
    {
        if (opened || device != null) return;

        if (kind == Kind.Vault)
        {
            if (p.bigDrills <= 0) { Warn("Нужен бур — продаётся в магазине"); return; }
            p.bigDrills--;
        }
        else
        {
            if (p.miniDrills <= 0) { Warn("Нужен мини-бур — продаётся в магазине"); return; }
            p.miniDrills--;
        }

        device = DrillDevice.Spawn(this);
        progress = 0f;

        if (GameHub.I != null)
        {
            GameHub.I.RaiseAlarm(drillTime + 60f);
            GameHub.I.Notify("Бур установлен: " + title + " — город слышит");
        }
    }

    void Update()
    {
        if (opened || device == null) return;

        progress += Time.deltaTime;
        if (progress >= drillTime) Complete();
    }

    void Complete()
    {
        opened = true;
        if (device != null)
        {
            Destroy(device.gameObject);
            device = null;
        }

        if (lootSet == null) lootSet = kind == Kind.Vault ? LootCatalog.Tier3 : LootCatalog.Tier1;

        Vector3 dropAt = transform.position + transform.forward * 1.1f + Vector3.up * 0.5f;
        LootBag.Spawn(dropAt, lootSet, lootCount);

        if (GameHub.I != null) GameHub.I.Notify(title + " вскрыт — забирай добычу");
    }

    void Warn(string text)
    {
        if (GameHub.I != null) GameHub.I.Notify(text);
    }
}

public static class DrillCatalog
{
    public const int MiniPrice = 350;
    public const int BigPrice = 1500;
}
