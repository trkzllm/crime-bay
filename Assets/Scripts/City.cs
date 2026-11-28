using UnityEngine;

// Точки, которые нужны остальным системам после постройки города.
public class CityAnchors
{
    public Vector3 spawn;
    public Vector3 jail;
    public Vector3 hospital;
    public Vector3 copSpawn;
}

// Город строится кодом: ни одного ассета, ни одной ручной расстановки.
public static class City
{
    // Точки, которые нужны серверу: спавн игрока, участок, спавн копов.
    // Y у спавна выше нуля: пол города — это верхняя грань бокса на y=0,
    // а CharacterController, поставленный ровно в грань, проваливается сквозь неё.
    public static Vector3 SpawnPoint = new Vector3(0f, 0.6f, 22f);
    public static Vector3 JailPoint = new Vector3(34f, 0.6f, 20f);
    public static Vector3 CopPoint = new Vector3(34f, 0.6f, 30f);

    public static CityAnchors Build()
    {
        CityAnchors a = new CityAnchors();

        GameObject root = new GameObject("City");
        Transform t = root.transform;

        Color asphalt = Palette.Asphalt;
        Color road = Palette.Road;
        Color walk = Palette.Sidewalk;
        Color concrete = Palette.Wall;
        Color dark = Palette.WallDark;
        Color glassA = Palette.GlassWarm;
        Color glassB = Palette.GlassCool;

        // земля: процедурный асфальт, мокрый блеск от фонарей
        Material groundMat = Fx.TexturedMat(Tex.Asphalt, new Vector2(26f, 26f), Color.white, 0.62f, 0.05f);
        Fx.BoxMat("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(220f, 1f, 220f), groundMat, t);

        // дороги
        Material roadMat = Fx.TexturedMat(Tex.Asphalt, new Vector2(30f, 2f), Color.white, 0.58f, 0f);
        Fx.PropMesh(PrimitiveType.Cube, "RoadX", new Vector3(0f, 0.01f, 0f), new Vector3(220f, 0.02f, 16f), roadMat, t);
        Fx.PropMesh(PrimitiveType.Cube, "RoadZ", new Vector3(0f, 0.01f, 0f), new Vector3(16f, 0.02f, 220f), roadMat, t);

        for (int i = -4; i <= 4; i++)
        {
            Fx.Prop("LaneX", new Vector3(i * 24f, 0.03f, 0f), new Vector3(10f, 0.02f, 0.3f), Palette.LaneMark, t);
            Fx.Prop("LaneZ", new Vector3(0f, 0.03f, i * 24f), new Vector3(0.3f, 0.02f, 10f), Palette.LaneMark, t);
        }

        // тротуары
        Fx.Prop("WalkBank", new Vector3(-32f, 0.02f, 24f), new Vector3(30f, 0.04f, 24f), walk, t, 0.35f, 0f);
        Fx.Prop("WalkShop", new Vector3(18f, 0.02f, -26f), new Vector3(20f, 0.04f, 16f), walk, t, 0.35f, 0f);

        // ---------- банк ----------
        Vector3 bank = new Vector3(-32f, 0f, 24f);
        Fx.Box("BankFloor", bank + new Vector3(0f, 0.06f, 0f), new Vector3(22f, 0.12f, 16f), concrete, t);
        Fx.Box("BankWallN", bank + new Vector3(0f, 2.6f, 8f), new Vector3(22f, 5.2f, 0.6f), dark, t);
        Fx.Box("BankWallE", bank + new Vector3(11f, 2.6f, 0f), new Vector3(0.6f, 5.2f, 16f), dark, t);
        Fx.Box("BankWallW", bank + new Vector3(-11f, 2.6f, 0f), new Vector3(0.6f, 5.2f, 16f), dark, t);
        Fx.Box("BankWallS1", bank + new Vector3(-7f, 2.6f, -8f), new Vector3(8f, 5.2f, 0.6f), dark, t);
        Fx.Box("BankWallS2", bank + new Vector3(7f, 2.6f, -8f), new Vector3(8f, 5.2f, 0.6f), dark, t);
        Fx.Prop("BankSign", bank + new Vector3(0f, 5.9f, -8.4f), new Vector3(14f, 0.9f, 0.25f), Palette.LampWarm, t);
        Fx.Prop("BankDesk", bank + new Vector3(-6f, 0.5f, -3f), new Vector3(4f, 1f, 1.2f), Palette.Wood, t);

        // главное хранилище: только большой бур
        MakeSite(t, "ХРАНИЛИЩЕ", new Vector3(-32f, 1.5f, 29f), new Vector3(2.6f, 3f, 0.5f),
            180f, DrillSite.Kind.Vault, 90f, 5, 2.8f, Palette.WindowWarm, LootCatalog.Tier3);

        // ---------- полицейский участок ----------
        Vector3 police = new Vector3(34f, 0f, 20f);
        Fx.Box("Police", police + new Vector3(0f, 3.5f, 0f), new Vector3(16f, 7f, 14f), Palette.Wall, t);
        Fx.Prop("PoliceSign", police + new Vector3(0f, 7.4f, 0f), new Vector3(10f, 0.7f, 10f), Palette.NeonCool, t);
        Fx.Prop("PoliceLight", police + new Vector3(-6f, 8.2f, 0f), new Vector3(0.8f, 0.8f, 0.8f), Palette.NeonCool, t);

        // ---------- магазин ----------
        Vector3 shop = new Vector3(18f, 0f, -26f);
        Fx.Box("ShopBox", shop + new Vector3(0f, 1.6f, 0f), new Vector3(8f, 3.2f, 6f), Palette.Prop, t);
        Fx.Prop("ShopSign", shop + new Vector3(0f, 3.6f, -3.2f), new Vector3(6f, 0.6f, 0.2f), Palette.NeonCyan, t);
        GameObject shopMarker = new GameObject("ShopMarker");
        shopMarker.transform.position = shop + new Vector3(0f, 0f, -4.5f);
        Shop shopScript = shopMarker.AddComponent<Shop>();
        shopScript.radius = 2.6f;

        // сейф за магазином
        MakeSite(t, "СЕЙФ МАГАЗИНА", new Vector3(18f, 0.95f, -29.65f), new Vector3(1.2f, 1.5f, 0.5f),
            180f, DrillSite.Kind.Safe, 22f, 2, 2.2f, Palette.WindowWarm, LootCatalog.Tier2);

        // ---------- скупщик ----------
        Vector3 fence = new Vector3(-12f, 0f, -30f);
        Fx.Box("FenceBox", fence + new Vector3(0f, 1.4f, 0f), new Vector3(7f, 2.8f, 5f), Palette.WallDark, t);
        Fx.Prop("FenceSign", fence + new Vector3(0f, 3.2f, -2.7f), new Vector3(5f, 0.5f, 0.2f), Palette.LampWarm, t);
        GameObject fenceMarker = new GameObject("FenceMarker");
        fenceMarker.transform.position = fence + new Vector3(0f, 0f, -4f);
        Fence fenceScript = fenceMarker.AddComponent<Fence>();
        fenceScript.radius = 2.6f;

        // сейф за скупщиком
        MakeSite(t, "СЕЙФ СКУПЩИКА", new Vector3(-12f, 0.95f, -33.15f), new Vector3(1.2f, 1.5f, 0.5f),
            180f, DrillSite.Kind.Safe, 22f, 2, 2.2f, Palette.WindowWarm, LootCatalog.Tier2);

        // ---------- убежище ----------
        Vector3 safe = new Vector3(-36f, 0f, -20f);
        Fx.Box("SafeFloor", safe + new Vector3(0f, 0.06f, 0f), new Vector3(14f, 0.12f, 12f), concrete, t);
        Fx.Box("SafeN", safe + new Vector3(0f, 2.6f, 6f), new Vector3(14f, 5.2f, 0.6f), Palette.WallDark, t);
        Fx.Box("SafeW", safe + new Vector3(-7f, 2.6f, 0f), new Vector3(0.6f, 5.2f, 12f), Palette.WallDark, t);
        Fx.Box("SafeE", safe + new Vector3(7f, 2.6f, 0f), new Vector3(0.6f, 5.2f, 12f), Palette.WallDark, t);
        Fx.Box("SafeS1", safe + new Vector3(-4.5f, 2.6f, -6f), new Vector3(5f, 5.2f, 0.6f), Palette.WallDark, t);
        Fx.Box("SafeS2", safe + new Vector3(4.5f, 2.6f, -6f), new Vector3(5f, 5.2f, 0.6f), Palette.WallDark, t);
        GameObject safeMarker = new GameObject("SafeMarker");
        safeMarker.transform.position = safe + new Vector3(0f, 0f, -2f);
        Safehouse safeScript = safeMarker.AddComponent<Safehouse>();
        safeScript.radius = 3.5f;

        // сейф у стены убежища
        MakeSite(t, "СЕЙФ У УБЕЖИЩА", new Vector3(-40.5f, 0.95f, -26.6f), new Vector3(1.2f, 1.5f, 0.5f),
            180f, DrillSite.Kind.Safe, 22f, 2, 2.2f, Palette.WindowWarm, LootCatalog.Tier1);

        // ---------- дома ----------
        Building("B1", new Vector3(-64f, 0f, -64f), new Vector3(18f, 14f, 18f), glassA, t);
        Building("B2", new Vector3(-40f, 0f, -66f), new Vector3(14f, 20f, 16f), glassB, t);
        Building("B3", new Vector3(-66f, 0f, -38f), new Vector3(16f, 11f, 14f), glassA, t);
        Building("B4", new Vector3(52f, 0f, -62f), new Vector3(20f, 16f, 18f), glassB, t);
        Building("B5", new Vector3(70f, 0f, -32f), new Vector3(14f, 22f, 16f), glassA, t);
        Building("B6", new Vector3(56f, 0f, -6f), new Vector3(18f, 12f, 14f), glassB, t);
        Building("B7", new Vector3(60f, 0f, 62f), new Vector3(20f, 18f, 20f), glassA, t);
        Building("B8", new Vector3(20f, 0f, 66f), new Vector3(24f, 10f, 16f), glassB, t);
        Building("B9", new Vector3(-56f, 0f, 62f), new Vector3(18f, 15f, 18f), glassA, t);
        Building("B10", new Vector3(-24f, 0f, 60f), new Vector3(14f, 9f, 14f), glassB, t);
        Building("B11", new Vector3(-70f, 0f, 20f), new Vector3(12f, 17f, 16f), glassA, t);
        Building("B12", new Vector3(72f, 0f, 22f), new Vector3(12f, 13f, 14f), glassB, t);

        // контейнеры
        for (int i = 0; i < 18; i++)
        {
            float x = Mathf.Sin(i * 2.4f) * 78f;
            float z = Mathf.Cos(i * 1.7f) * 78f;
            if (Mathf.Abs(x) < 12f || Mathf.Abs(z) < 12f) continue;
            Fx.Prop("Crate", new Vector3(x, 0.4f, z), new Vector3(0.8f, 0.8f, 0.8f), Palette.Wood, t);
        }

        // границы
        Fx.Box("WallN", new Vector3(0f, 3f, 108f), new Vector3(220f, 6f, 2f), dark, t);
        Fx.Box("WallS", new Vector3(0f, 3f, -108f), new Vector3(220f, 6f, 2f), dark, t);
        Fx.Box("WallE", new Vector3(108f, 3f, 0f), new Vector3(2f, 6f, 220f), dark, t);
        Fx.Box("WallW", new Vector3(-108f, 3f, 0f), new Vector3(2f, 6f, 220f), dark, t);

        // ночной город: фонари, неон и триггерные зоны тревоги
        Curbs(t);
        Cars(t);
        Props(t);
        Puddles(t);
        Entrances(t);
        TrafficLights(t);
        Skyline(t);
        Lamps(t);
        Neon(t);
        Zones(root.transform);

        a.spawn = new Vector3(0f, 0.6f, 22f);
        a.jail = new Vector3(34f, 0.6f, 20f);
        a.hospital = new Vector3(-6f, 0.6f, -46f);
        a.copSpawn = new Vector3(34f, 0.6f, 30f);

        SpawnPoint = a.spawn;
        JailPoint = a.jail;
        CopPoint = a.copSpawn;

        Debug.Log("[City] построен, корневых объектов: " + t.childCount);
        return a;
    }

    static DrillSite MakeSite(Transform parent, string title, Vector3 pos, Vector3 size, float yaw,
        DrillSite.Kind kind, float time, int lootCount, float radius, Color color, ItemData[] lootSet = null)
    {
        GameObject go = Fx.Box(title, pos, size, color, parent);
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Renderer r = go.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = Fx.Glow(color, 0.25f);

        DrillSite site = go.AddComponent<DrillSite>();
        site.title = title;
        site.kind = kind;
        site.drillTime = time;
        site.lootCount = lootCount;
        site.lootSet = lootSet;
        site.radius = radius;
        return site;
    }

    static void Building(string name, Vector3 center, Vector3 size, Color glass, Transform parent)
    {
        int seed = name.GetHashCode();
        Texture2D tex = Tex.FacadeVariant(seed);

        Vector2 tiling = new Vector2(Mathf.Max(1f, size.x / 16f), Mathf.Max(1f, size.y / 24f));
        float emission = 0.95f + Mathf.Abs(seed % 4) * 0.12f;
        Material facade = Fx.FacadeMat(tex, tiling, Color.white, emission);

        Fx.BoxMat(name, center + new Vector3(0f, size.y * 0.5f, 0f), size, facade, parent);

        Fx.Prop(name + "_roof", center + new Vector3(0f, size.y + 0.15f, 0f),
            new Vector3(size.x + 0.4f, 0.3f, size.z + 0.4f), Palette.Roof, parent);
    }

    // ---------- свет города ----------
    static void Curbs(Transform t)
    {
        Color curb = Palette.Curb;

        Fx.Prop("CurbXN", new Vector3(0f, 0.11f, 8.3f), new Vector3(220f, 0.22f, 0.55f), curb, t, 0.4f, 0f);
        Fx.Prop("CurbXS", new Vector3(0f, 0.11f, -8.3f), new Vector3(220f, 0.22f, 0.55f), curb, t, 0.4f, 0f);
        Fx.Prop("CurbZE", new Vector3(8.3f, 0.11f, 0f), new Vector3(0.55f, 0.22f, 220f), curb, t, 0.4f, 0f);
        Fx.Prop("CurbZW", new Vector3(-8.3f, 0.11f, 0f), new Vector3(0.55f, 0.22f, 220f), curb, t, 0.4f, 0f);
    }

    // Припаркованные машины: кузов, кабина, колёса, фары. Коллайдер оставляем —
    // это укрытие в перестрелке и препятствие для копов.
    static void Cars(Transform t)
    {
        Color[] paints =
        {
            Palette.CarRed,
            Palette.CarBlue,
            Palette.CarSilver,
            Palette.CarGreen,
            Palette.CarGold,
            Palette.CarGraphite
        };

        Vector3[] spots =
        {
            new Vector3(6.9f, 0f, 18f),
            new Vector3(6.9f, 0f, -20f),
            new Vector3(-6.9f, 0f, 36f),
            new Vector3(-6.9f, 0f, -12f),
            new Vector3(21f, 0f, 6.9f),
            new Vector3(-31f, 0f, 6.9f),
            new Vector3(46f, 0f, -6.9f),
            new Vector3(-6.9f, 0f, -54f),
            new Vector3(12f, 0f, 6.9f)
        };

        for (int i = 0; i < spots.Length; i++)
        {
            bool alongX = Mathf.Abs(spots[i].x) > 10f && Mathf.Abs(spots[i].z) < 10f;
            Car(t, spots[i], alongX ? 90f : 0f, paints[i % paints.Length]);
        }
    }

    static void Car(Transform t, Vector3 pos, float yaw, Color paint)
    {
        GameObject root = new GameObject("Car");
        root.transform.SetParent(t, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Material body = Fx.Mat(paint, 0.8f, 0.35f);
        Material glass = Fx.Mat(Palette.GlassDark, 0.95f, 0.5f);
        Material tyre = Fx.Mat(Palette.Shadow, 0.2f, 0f);

        Part(root.transform, PrimitiveType.Cube, "Body", new Vector3(0f, 0.62f, 0f), new Vector3(4.1f, 0.6f, 1.85f), body);
        Part(root.transform, PrimitiveType.Cube, "Cabin", new Vector3(0.1f, 1.06f, 0f), new Vector3(2.1f, 0.55f, 1.65f), glass);

        float[] wx = { -1.35f, 1.35f };
        float[] wz = { -0.85f, 0.85f };
        for (int i = 0; i < 2; i++)
            for (int j = 0; j < 2; j++)
            {
                GameObject wheel = Part(root.transform, PrimitiveType.Cylinder, "Wheel", new Vector3(wx[i], 0.33f, wz[j]),
                    new Vector3(0.66f, 0.12f, 0.66f), tyre);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }

        Part(root.transform, PrimitiveType.Cube, "HeadL", new Vector3(-2.06f, 0.62f, -0.6f), new Vector3(0.08f, 0.2f, 0.4f),
            Fx.Glow(Palette.Headlight, 2.5f));
        Part(root.transform, PrimitiveType.Cube, "HeadR", new Vector3(-2.06f, 0.62f, 0.6f), new Vector3(0.08f, 0.2f, 0.4f),
            Fx.Glow(Palette.Headlight, 2.5f));
        Part(root.transform, PrimitiveType.Cube, "TailL", new Vector3(2.06f, 0.64f, -0.6f), new Vector3(0.06f, 0.16f, 0.36f),
            Fx.Glow(Palette.Tail, 2f));
        Part(root.transform, PrimitiveType.Cube, "TailR", new Vector3(2.06f, 0.64f, 0.6f), new Vector3(0.06f, 0.16f, 0.36f),
            Fx.Glow(Palette.Tail, 2f));
    }

    static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;

        if (type != PrimitiveType.Cube)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null) { c.enabled = false; Object.Destroy(c); }
        }

        Renderer r = go.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
        return go;
    }

    // Мелкая застройка: урны, барьеры, ящики у входов.
    static void Props(Transform t)
    {
        Vector3[] bins =
        {
            new Vector3(-20.5f, 0.45f, 17.2f), new Vector3(25.5f, 0.45f, 13.6f),
            new Vector3(14.6f, 0.45f, -23.4f), new Vector3(-15.4f, 0.45f, -27.4f),
            new Vector3(-30f, 0.45f, -14.4f), new Vector3(9.8f, 0.45f, 41f)
        };

        for (int i = 0; i < bins.Length; i++)
        {
            Fx.Cyl("Bin", bins[i], 0.32f, 0.9f, Palette.Bin, t);

            GameObject light = new GameObject("BinTrash");
            light.transform.SetParent(t, false);
            light.transform.position = bins[i] + Vector3.up * 0.1f;
            Fx.Prop("BinLid", bins[i] + Vector3.up * 0.46f, new Vector3(0.7f, 0.06f, 0.7f), Palette.Shadow, t);
        }

        // барьеры у банка
        for (int i = 0; i < 5; i++)
        {
            float x = -40f + i * 3.4f;
            Fx.Prop("Barrier", new Vector3(x, 0.45f, 14.6f), new Vector3(2.8f, 0.12f, 0.12f), Palette.Alarm, t);
            Fx.Prop("BarrierLeg", new Vector3(x - 1.2f, 0.22f, 14.6f), new Vector3(0.12f, 0.45f, 0.5f), Palette.Curb, t);
            Fx.Prop("BarrierLeg2", new Vector3(x + 1.2f, 0.22f, 14.6f), new Vector3(0.12f, 0.45f, 0.5f), Palette.Curb, t);
        }
    }

    // Лужи: гладкие плоскости, которые ловят отражение неба и фонарей.
    static void Puddles(Transform t)
    {
        Vector2[] spots =
        {
            new Vector2(4f, 12f), new Vector2(-5f, -9f), new Vector2(14f, 3f),
            new Vector2(-18f, 7f), new Vector2(2f, -26f), new Vector2(-9f, 28f),
            new Vector2(26f, -2f), new Vector2(-2f, 46f)
        };

        Material wet = Fx.Mat(Palette.Shadow, 1f, 0.92f);

        for (int i = 0; i < spots.Length; i++)
        {
            float w = Random.Range(3f, 7f);
            float d = Random.Range(2f, 5f);
            Fx.PropMesh(PrimitiveType.Cube, "Puddle" + i, new Vector3(spots[i].x, 0.03f, spots[i].y),
                new Vector3(w, 0.01f, d), wet, t);
        }
    }

    // Входы: рама, дверь, козырёк и тёплый свет над дверью.
    // Без них фасады читаются как коробки, а не как здания.
    static void Entrances(Transform t)
    {
        Entrance(t, "BankDoor", new Vector3(-32f, 0f, 15.5f), 0f, Palette.LampWarm);
        Entrance(t, "ShopDoor", new Vector3(18f, 0f, -23.1f), 0f, Palette.NeonCyan);
        Entrance(t, "FenceDoor", new Vector3(-12f, 0f, -27.4f), 0f, Palette.LampWarm);
        Entrance(t, "PoliceDoor", new Vector3(34f, 0f, 13.2f), 0f, Palette.NeonCool);
        Entrance(t, "SafeDoor", new Vector3(-36f, 0f, -26.1f), 0f, Palette.LampWarm);
    }

    static void Entrance(Transform t, string name, Vector3 pos, float yaw, Color lightColor)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(t, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Material frame = Fx.Mat(Palette.Concrete, 0.25f, 0.1f);
        Material door = Fx.Mat(Palette.Metal, 0.55f, 0.4f);

        Part(root.transform, PrimitiveType.Cube, "DoorL", new Vector3(-1.05f, 1.1f, 0f), new Vector3(0.18f, 2.2f, 0.2f), frame);
        Part(root.transform, PrimitiveType.Cube, "DoorR", new Vector3(1.05f, 1.1f, 0f), new Vector3(0.18f, 2.2f, 0.2f), frame);
        Part(root.transform, PrimitiveType.Cube, "DoorTop", new Vector3(0f, 2.25f, 0f), new Vector3(2.3f, 0.2f, 0.2f), frame);
        Part(root.transform, PrimitiveType.Cube, "Door", new Vector3(0f, 1.05f, 0.06f), new Vector3(1.9f, 2.1f, 0.1f), door);

        Part(root.transform, PrimitiveType.Cube, "Awning", new Vector3(0f, 2.62f, 0.55f), new Vector3(2.6f, 0.1f, 1.2f),
            Fx.Mat(Palette.WallDark, 0.3f, 0.2f));

        GameObject lightGo = new GameObject("DoorLight");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 2.4f, 0.5f);

        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = lightColor;
        l.range = 7f;
        l.intensity = 3.5f;
        l.shadows = LightShadows.None;

        GameObject bulb = Part(root.transform, PrimitiveType.Sphere, "Bulb", new Vector3(0f, 2.45f, 0.55f),
            new Vector3(0.16f, 0.12f, 0.16f), Fx.Glow(lightColor, 3f));
        Collider c = bulb.GetComponent<Collider>();
        if (c != null) { c.enabled = false; Object.Destroy(c); }
    }

    // Светофоры на перекрёстке: три лампы, цикл красный → жёлтый → зелёный.
    static void TrafficLights(Transform t)
    {
        Vector3[] spots =
        {
            new Vector3(11.5f, 0f, 11.5f),
            new Vector3(-11.5f, 0f, 11.5f),
            new Vector3(11.5f, 0f, -11.5f),
            new Vector3(-11.5f, 0f, -11.5f)
        };

        for (int i = 0; i < spots.Length; i++)
        {
            GameObject pole = Fx.Cyl("TrafficPole", spots[i] + Vector3.up * 2.2f, 0.09f, 4.4f, Palette.Metal, t);
            if (pole != null) pole.transform.SetParent(t, true);

            Vector3 headPos = spots[i] + Vector3.up * 4.3f;
            Fx.Prop("TrafficHead", headPos, new Vector3(0.36f, 1.05f, 0.36f), Palette.WallDark, t);

            GameObject lampRoot = new GameObject("Traffic" + i);
            lampRoot.transform.SetParent(t, false);
            lampRoot.transform.position = headPos;

            TrafficLight tl = lampRoot.AddComponent<TrafficLight>();
            tl.phase = i * 1.7f;
            tl.red = LampDot(lampRoot.transform, "Red", 0.34f, Palette.Alarm);
            tl.yellow = LampDot(lampRoot.transform, "Yellow", 0f, Palette.LampWarm);
            tl.green = LampDot(lampRoot.transform, "Green", -0.34f, Palette.Opened);

            GameObject lightGo = new GameObject("TrafficGlow");
            lightGo.transform.SetParent(lampRoot.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0f, -0.35f);

            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Palette.LampWarm;
            l.range = 6f;
            l.intensity = 1.2f;
            l.shadows = LightShadows.None;
        }
    }

    static Renderer LampDot(Transform parent, string name, float y, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, y, -0.2f);
        go.transform.localScale = new Vector3(0.2f, 0.2f, 0.08f);

        Collider c = go.GetComponent<Collider>();
        if (c != null) { c.enabled = false; Object.Destroy(c); }

        Renderer r = go.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = Fx.Mat(color, 0.4f, 0f);
        return r;
    }

    // Дальние башни за стеной: силуэт города вместо пустого горизонта.
    static void Skyline(Transform t)
    {
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "FarGround";
        floor.transform.SetParent(t, false);
        floor.transform.position = new Vector3(0f, -0.6f, 0f);
        floor.transform.localScale = new Vector3(600f, 1f, 600f);
        Renderer fr = floor.GetComponent<Renderer>();
        if (fr != null) fr.sharedMaterial = Fx.Mat(Palette.Shadow, 0.2f, 0f);
        Object.Destroy(floor.GetComponent<Collider>());

        Vector3[] towers =
        {
            new Vector3(-150f, 0f, 60f), new Vector3(-130f, 0f, -110f),
            new Vector3(150f, 0f, 40f), new Vector3(135f, 0f, -90f),
            new Vector3(-40f, 0f, 175f), new Vector3(60f, 0f, 160f),
            new Vector3(-170f, 0f, -30f), new Vector3(175f, 0f, -20f)
        };

        for (int i = 0; i < towers.Length; i++)
        {
            float h = 38f + (i % 4) * 14f;
            float wx = 18f + (i % 3) * 6f;
            float wz = 16f + (i % 2) * 8f;

            Texture2D tex = Tex.FacadeVariant(i + 1);
            Vector2 tiling = new Vector2(2.2f, h / 22f);
            Material mat = Fx.FacadeMat(tex, tiling, Color.white, 0.85f);

            GameObject tower = Fx.BoxMat("Tower" + i, towers[i] + Vector3.up * (h * 0.5f),
                new Vector3(wx, h, wz), mat, t);
            Object.Destroy(tower.GetComponent<Collider>());

            GameObject beacon = new GameObject("Beacon" + i);
            beacon.transform.SetParent(t, false);
            beacon.transform.position = towers[i] + Vector3.up * (h + 1f);

            Light l = beacon.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Palette.Alarm;
            l.range = 12f;
            l.intensity = 0f;
            l.shadows = LightShadows.None;

            Blink b = beacon.AddComponent<Blink>();
            b.rate = 0.7f + i * 0.11f;
        }
    }

    static void Lamps(Transform t)
    {
        Color metal = Palette.Metal;
        Color warm = Palette.LampWarm;

        // фонари вдоль обоих проспектов и по периметру центра
        for (int i = -3; i <= 3; i++)
        {
            float d = i * 24f;

            Lamp(t, new Vector3(9.5f, 0f, d), metal, warm);
            Lamp(t, new Vector3(-9.5f, 0f, d + 12f), metal, warm);
            Lamp(t, new Vector3(d, 0f, 9.5f), metal, warm);
            Lamp(t, new Vector3(d + 12f, 0f, -9.5f), metal, warm);
        }

        for (int i = -2; i <= 2; i++)
        {
            float d = i * 42f;
            Lamp(t, new Vector3(9.5f, 0f, d + 6f), metal, warm);
            Lamp(t, new Vector3(-9.5f, 0f, d - 6f), metal, warm);
            Lamp(t, new Vector3(d - 6f, 0f, 9.5f), metal, warm);
            Lamp(t, new Vector3(d + 6f, 0f, -9.5f), metal, warm);
        }

        // свет у входа в банк и у участка — чтобы читались точки интереса
        Lamp(t, new Vector3(-22f, 0f, 16.5f), metal, warm);
        Lamp(t, new Vector3(24f, 0f, 15.5f), metal, warm);
        Lamp(t, new Vector3(-26f, 0f, -27f), metal, warm);
    }

    // Вывеска с настоящим текстом: TextMesh на встроенном шрифте, без ассетов.
    static void Signboard(Transform t, string text, Vector3 pos, float yaw, Color color, float scale)
    {
        GameObject go = new GameObject("Sign_" + text);
        go.transform.SetParent(t, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontSize = 64;
        tm.characterSize = 0.12f * scale;
        tm.color = color;
        tm.fontStyle = FontStyle.Bold;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null)
        {
            tm.font = font;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null && font.material != null) mr.sharedMaterial = font.material;
        }

        GameObject lightGo = new GameObject("SignLight");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0f, -0.8f);

        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.range = 8f;
        l.intensity = 2f;
        l.shadows = LightShadows.None;
    }

    static void Lamp(Transform t, Vector3 basePos, Color metal, Color warm)
    {
        Fx.Cyl("LampPost", basePos + Vector3.up * 2.6f, 0.09f, 5.2f, metal, t);

        GameObject head = Fx.Prop("LampHead", basePos + Vector3.up * 5.15f, new Vector3(0.9f, 0.16f, 0.9f), warm, t);
        Renderer r = head.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = Fx.Glow(warm, 2.4f);

        GameObject lightGo = new GameObject("LampLight");
        lightGo.transform.SetParent(t, false);
        lightGo.transform.position = basePos + Vector3.up * 4.85f;

        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = warm;
        l.range = 17f;
        l.intensity = 6f;
        l.shadows = LightShadows.None;
    }

    static void Neon(Transform t)
    {
        Color[] palette =
        {
            Palette.NeonMagenta,
            Palette.NeonCyan,
            Palette.WindowWarm,
            Palette.NeonViolet,
            Palette.NeonGreen
        };

        // вывески с текстом: живые надписи поверх неоновых плашек
        // TextMesh смотрит в −Z, поэтому yaw 0 — это «лицом к улице»
        Signboard(t, "BANK", new Vector3(-32f, 6.4f, 15.4f), 0f, Palette.LampWarm, 1.1f);
        Signboard(t, "24/7", new Vector3(18f, 4.3f, -23.2f), 0f, Palette.NeonCyan, 0.9f);
        Signboard(t, "POLICE", new Vector3(34f, 8.2f, 12.9f), 0f, Palette.NeonCool, 1f);
        Signboard(t, "SKUP", new Vector3(-12f, 3.9f, -27.3f), 0f, Palette.LampWarm, 0.8f);
        Signboard(t, "CRIME BAY", new Vector3(0f, 7.5f, 30f), 0f, Palette.NeonMagenta, 1.4f);

        // вывески на стенах, обращённых к улице: позиция, размер, поворот
        Vector3[] pos =
        {
            new Vector3(-21f, 4.6f, 15.6f),
            new Vector3(18f, 3.4f, -22.4f),
            new Vector3(26.5f, 5.2f, 20f),
            new Vector3(-29f, 4.2f, -13.4f),
            new Vector3(-12f, 3.2f, -27.3f),
            new Vector3(56f, 8.5f, -5.9f),
            new Vector3(9.5f, 3.2f, 62f)
        };

        for (int i = 0; i < pos.Length; i++)
        {
            Color c = palette[i % palette.Length];
            bool alongX = i % 2 == 0;
            Vector3 size = alongX ? new Vector3(5f, 0.9f, 0.12f) : new Vector3(0.12f, 0.9f, 5f);

            GameObject sign = Fx.Prop("Neon" + i, pos[i], size, c, t);
            Renderer r = sign.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = Fx.Glow(c, 3.5f);

            GameObject lightGo = new GameObject("NeonLight" + i);
            lightGo.transform.SetParent(t, false);
            lightGo.transform.position = pos[i] + new Vector3(0f, 0f, alongX ? -1.2f : 0f) + (alongX ? Vector3.zero : new Vector3(1.2f, 0f, 0f));

            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = 10f;
            l.intensity = 3.2f;
            l.shadows = LightShadows.None;
        }
    }

    // ---------- триггеры тревоги ----------
    static void Zones(Transform parent)
    {
        Zone(parent, "БАНК", new Vector3(-32f, 0f, 24f), 16f, 2);
        Zone(parent, "МАГАЗИН", new Vector3(18f, 0f, -26f), 12f, 1);
        Zone(parent, "СКУПЩИК", new Vector3(-12f, 0f, -30f), 12f, 1);
        Zone(parent, "УЧАСТОК", new Vector3(34f, 0f, 20f), 14f, 2);
        Zone(parent, "УБЕЖИЩЕ", new Vector3(-36f, 0f, -20f), 12f, 1);
    }

    static void Zone(Transform parent, string label, Vector3 pos, float radius, int warps)
    {
        GameObject go = new GameObject("Zone_" + label);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        AlarmZone z = go.AddComponent<AlarmZone>();
        z.label = label;
        z.radius = radius;
        z.warps = warps;
        z.boostSeconds = 7f;
        z.cooldown = 10f;
    }
}
