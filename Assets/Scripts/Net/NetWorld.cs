using System.Collections.Generic;
using Mirror;
using UnityEngine;

// Состояние мира для лута: сейфы (бург) и сумки с добычей.
// Вся логика на сервере: таймер бура, содержимое сумки, подбор.
// Клиенты видят только SyncList-состояния и рисуют по ним свои объекты,
// поэтому не нужно плодить сетевые префабы на каждую сумку.
[System.Serializable]
public struct SiteState
{
    public float progress;
    public byte flags;      // 1 = бур работает, 2 = вскрыт
}

[System.Serializable]
public struct BagState
{
    public int id;
    public Vector3 pos;
    public short itemA;
    public short itemB;
    public short itemC;
    public byte count;
}

[System.Serializable]
public struct InvSlotState
{
    public short itemIndex;
    public int count;
}

public class NetWorld : NetworkBehaviour
{
    public static NetWorld World;

    // Точки эвакуации: северные ворота, угол у стены и выход за магазином.
    public static readonly Vector3[] EvacPoints =
    {
        new Vector3(0f, 0.6f, 96f),
        new Vector3(96f, 0.6f, -96f),
        new Vector3(18f, 0.6f, -44f)
    };
    const float EvacRadius = 4.5f;

    // точки торговли ищутся в сцене: магазин и скупщик строятся городом
    public Shop ShopPoint { get; private set; }
    public Fence FencePoint { get; private set; }

    public readonly SyncList<SiteState> sites = new SyncList<SiteState>();
    public readonly SyncList<BagState> bags = new SyncList<BagState>();

    const byte FlagDrilling = 1;
    const byte FlagOpened = 2;

    DrillSite[] sitesRefs;
    readonly float[] progress = new float[16];
    readonly float[] timer = new float[16];
    int nextBagId = 1;

    readonly Dictionary<int, GameObject> bagViews = new Dictionary<int, GameObject>();
    readonly List<GameObject> drillViews = new List<GameObject>();

    void Awake()
    {
        World = this;
    }

    void OnDestroy()
    {
        if (World == this) World = null;
    }

    // ---------- сервер ----------
    public override void OnStartServer()
    {
        sitesRefs = FindSites();
        ShopPoint = Object.FindAnyObjectByType<Shop>();
        FencePoint = Object.FindAnyObjectByType<Fence>();

        sites.Clear();
        for (int i = 0; i < sitesRefs.Length; i++) sites.Add(new SiteState());

        Debug.Log("[World] сервер: сейфов " + sitesRefs.Length);
    }

    public override void OnStartClient()
    {
        sitesRefs = FindSites();
        ShopPoint = Object.FindAnyObjectByType<Shop>();
        FencePoint = Object.FindAnyObjectByType<Fence>();
        Debug.Log("[World] клиент: сейфов " + sitesRefs.Length + " сумок " + bags.Count);
    }

    static DrillSite[] FindSites()
    {
        DrillSite[] found = Object.FindObjectsByType<DrillSite>(FindObjectsSortMode.None);
        System.Array.Sort(found, (a, b) => string.CompareOrdinal(a.title, b.title));
        return found;
    }

    public DrillSite SiteAt(int index)
    {
        if (sitesRefs == null) sitesRefs = FindSites();
        if (index < 0 || index >= sitesRefs.Length) return null;
        return sitesRefs[index];
    }

    public int SiteCount
    {
        get { return sitesRefs != null ? sitesRefs.Length : 0; }
    }

    [Server]
    public bool ServerStartDrill(int index, NetworkPlayer player)
    {
        DrillSite site = SiteAt(index);
        if (site == null || player == null) return false;

        SiteState st = sites[index];
        if ((st.flags & FlagOpened) != 0 || (st.flags & FlagDrilling) != 0) return false;

        if (Vector3.Distance(player.transform.position, site.transform.position) > site.radius + 3.5f) return false;
        if (player.drills <= 0) { player.ServerNotify("Нет буров: купи в магазине"); return false; }

        player.drills--;
        progress[index] = 0f;
        timer[index] = Mathf.Max(6f, site.drillTime);

        sites[index] = new SiteState { progress = 0f, flags = FlagDrilling };

        CopResponse.Alarm(site.transform.position, 1, 6f);
        player.ServerNotify("Бур установлен: " + site.title + " — город слышит");
        Debug.Log("[World] бур на " + site.title + " у игрока " + player.netId);
        return true;
    }

    void Update()
    {
        if (isServer) ServerTick();
        ReconcileViews();
    }

    [Server]
    void ServerTick()
    {
        float dt = Time.deltaTime;

        for (int i = 0; i < sites.Count; i++)
        {
            SiteState st = sites[i];
            if ((st.flags & FlagDrilling) == 0) continue;

            progress[i] += dt;
            if (progress[i] >= timer[i])
            {
                sites[i] = new SiteState { progress = timer[i], flags = FlagOpened };
                SpawnBag(i);
                continue;
            }

            sites[i] = new SiteState { progress = progress[i], flags = FlagDrilling };
        }

        EvacTick();
    }

    [Server]
    void SpawnBag(int siteIndex)
    {
        DrillSite site = SiteAt(siteIndex);
        if (site == null) return;

        ItemData[] set = site.lootSet;
        if (set == null || set.Length == 0)
            set = site.kind == DrillSite.Kind.Vault ? LootCatalog.Tier3 : LootCatalog.Tier1;

        int picks = Mathf.Clamp(site.lootCount, 1, 3);
        short a = PickIndex(set);
        short b = picks > 1 ? PickIndex(set) : (short)-1;
        short c = picks > 2 ? PickIndex(set) : (short)-1;

        Vector3 dropAt = site.transform.position + site.transform.forward * 1.2f + Vector3.up * 0.4f;

        bags.Add(new BagState
        {
            id = nextBagId++,
            pos = dropAt,
            itemA = a,
            itemB = b,
            itemC = c,
            count = (byte)picks
        });

        RpcBagSpawned(site.transform.position);
        Debug.Log("[World] сумка из " + site.title + " (" + picks + " предм.)");
    }

    static short PickIndex(ItemData[] set)
    {
        ItemData pick = set[Random.Range(0, set.Length)];
        if (pick == null) return -1;
        return (short)ItemCatalog.IndexOf(pick.id);
    }

    [ClientRpc]
    void RpcBagSpawned(Vector3 pos)
    {
        Sfx.Pickup();
    }

    [Server]
    public bool ServerPickup(int bagId, NetworkPlayer player)
    {
        int index = -1;
        for (int i = 0; i < bags.Count; i++)
            if (bags[i].id == bagId) { index = i; break; }

        if (index < 0 || player == null) return false;

        BagState bag = bags[index];
        if (Vector3.Distance(player.transform.position, bag.pos) > 3.5f) return false;

        if (bag.itemA >= 0) player.ServerAddItem(bag.itemA);
        if (bag.itemB >= 0) player.ServerAddItem(bag.itemB);
        if (bag.itemC >= 0) player.ServerAddItem(bag.itemC);

        bags.RemoveAt(index);
        player.ServerNotify("Сумка в рюкзаке");
        Debug.Log("[World] игрок " + player.netId + " подобрал сумку " + bagId);
        return true;
    }

    // ---------- эвакуация ----------
    readonly Dictionary<uint, float> evacTimers = new Dictionary<uint, float>();
    readonly List<GameObject> evacViews = new List<GameObject>();

    [Server]
    void EvacTick()
    {
        for (int i = 0; i < NetworkPlayer.All.Count; i++)
        {
            NetworkPlayer p = NetworkPlayer.All[i];
            if (p == null) continue;

            if (!p.IsAlive)
            {
                p.evacProgress = 0f;
                continue;
            }

            bool inside = false;
            for (int e = 0; e < EvacPoints.Length; e++)
            {
                if (Vector3.Distance(p.transform.position, EvacPoints[e]) < EvacRadius) { inside = true; break; }
            }

            float need = 5f + p.wanted * 1.5f;

            float t;
            evacTimers.TryGetValue(p.netId, out t);
            t = inside ? t + Time.deltaTime : 0f;
            evacTimers[p.netId] = t;

            p.evacProgress = Mathf.Clamp01(t / need);

            if (t >= need)
            {
                evacTimers[p.netId] = 0f;
                Extract(p);
            }
        }
    }

    [Server]
    void Extract(NetworkPlayer p)
    {
        int sum = p.LootValue();
        p.ServerExtract(sum);
        Debug.Log("[Raid] игрок " + p.netId + " эвакуирован, добыча $" + sum + ", счёт $" + p.money);
    }

    void BuildEvacViews()
    {
        if (evacViews.Count > 0) return;

        for (int i = 0; i < EvacPoints.Length; i++)
        {
            GameObject root = new GameObject("Evac" + i);
            root.transform.position = EvacPoints[i];

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Ring";
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            ring.transform.localScale = new Vector3(EvacRadius * 1.5f, 0.02f, EvacRadius * 1.5f);
            Renderer r = ring.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = Fx.Glow(Palette.NeonCyan, 0.45f);
            Object.Destroy(ring.GetComponent<Collider>());

            // столбики по кругу: площадка читается как посадочная, а не как лужа света
            for (int k = 0; k < 8; k++)
            {
                float ang = k * Mathf.PI * 2f / 8f;
                Vector3 p = new Vector3(Mathf.Sin(ang) * EvacRadius, 0.35f, Mathf.Cos(ang) * EvacRadius);

                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = "Post";
                post.transform.SetParent(root.transform, false);
                post.transform.localPosition = p;
                post.transform.localScale = new Vector3(0.18f, 0.7f, 0.18f);
                Renderer pr = post.GetComponent<Renderer>();
                if (pr != null) pr.sharedMaterial = Fx.Glow(Palette.NeonCyan, 1.6f);
                Object.Destroy(post.GetComponent<Collider>());
            }

            GameObject lightGo = new GameObject("EvacLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 2f, 0f);
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Palette.NeonCyan;
            l.range = EvacRadius * 2f;
            l.intensity = 2.4f;
            l.shadows = LightShadows.None;

            evacViews.Add(root);
        }
    }

    // ---------- клиентская отрисовка ----------
    void ReconcileViews()
    {
        BuildEvacViews();

        if (sitesRefs == null) sitesRefs = FindSites();

        if (drillViews.Count == 0 && sitesRefs.Length > 0)
        {
            for (int i = 0; i < sitesRefs.Length; i++) drillViews.Add(null);
        }

        for (int i = 0; i < sites.Count && i < drillViews.Count; i++)
        {
            SiteState st = sites[i];
            bool drilling = (st.flags & FlagDrilling) != 0;
            bool opened = (st.flags & FlagOpened) != 0;

            if (drilling && drillViews[i] == null && sitesRefs[i] != null)
            {
                drillViews[i] = BuildDrill(sitesRefs[i].transform);
            }
            else if (!drilling && drillViews[i] != null)
            {
                Destroy(drillViews[i]);
                drillViews[i] = null;
            }

            if (drillViews[i] != null)
            {
                GameObject bit = drillViews[i].transform.Find("Bit").gameObject;
                if (bit != null) bit.transform.Rotate(0f, 720f * Time.deltaTime, 0f);
            }

            if (opened && sitesRefs[i] != null)
            {
                Renderer r = sitesRefs[i].GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = Fx.Glow(Palette.Opened, 0.9f);
            }
        }

        // сумки: создаём/двигаем/удаляем по списку
        List<int> alive = new List<int>(bagViews.Keys);

        for (int i = 0; i < bags.Count; i++)
        {
            BagState bag = bags[i];
            alive.Remove(bag.id);

            GameObject view;
            if (!bagViews.TryGetValue(bag.id, out view) || view == null)
            {
                view = BuildBag(bag);
                bagViews[bag.id] = view;
                Debug.Log("[World] клиент: сумка " + bag.id + " появилась в " + bag.pos.ToString("F1"));
            }

            float bob = Mathf.Sin(Time.time * 2f + bag.id) * 0.06f;
            view.transform.position = bag.pos + Vector3.up * (0.35f + bob);
        }

        for (int i = 0; i < alive.Count; i++)
        {
            GameObject view;
            if (bagViews.TryGetValue(alive[i], out view) && view != null) Destroy(view);
            bagViews.Remove(alive[i]);
            Debug.Log("[World] клиент: сумка " + alive[i] + " подобрана");
        }
    }

    GameObject BuildDrill(Transform site)
    {
        GameObject root = new GameObject("DrillView");
        root.transform.SetParent(site, false);
        root.transform.localPosition = new Vector3(0f, 0f, 1.1f);

        Material metal = Fx.Mat(Palette.Metal, 0.5f, 0.6f);

        GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frame.name = "Frame";
        frame.transform.SetParent(root.transform, false);
        frame.transform.localPosition = new Vector3(0f, 0.75f, 0f);
        frame.transform.localScale = new Vector3(0.7f, 1.5f, 0.7f);
        frame.GetComponent<Renderer>().sharedMaterial = metal;
        Object.Destroy(frame.GetComponent<Collider>());

        GameObject bit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bit.name = "Bit";
        bit.transform.SetParent(root.transform, false);
        bit.transform.localPosition = new Vector3(0f, 1.45f, 0f);
        bit.transform.localScale = new Vector3(0.18f, 0.45f, 0.18f);
        bit.GetComponent<Renderer>().sharedMaterial = Fx.Glow(Palette.LampWarm, 1.2f);
        Object.Destroy(bit.GetComponent<Collider>());

        GameObject lightGo = new GameObject("DrillLight");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = Palette.LampWarm;
        l.range = 4f;
        l.intensity = 2f;
        l.shadows = LightShadows.None;

        return root;
    }

    GameObject BuildBag(BagState bag)
    {
        GameObject root = new GameObject("Bag" + bag.id);
        root.transform.position = bag.pos;

        ItemData first = ItemCatalog.GetByIndex(bag.itemA);
        Color rarity = RarityColor(first);

        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.transform.SetParent(root.transform, false);
        box.transform.localScale = new Vector3(0.5f, 0.4f, 0.32f);
        Renderer r = box.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = Fx.Glow(rarity, 2.2f);
        Object.Destroy(box.GetComponent<Collider>());

        GameObject lightGo = new GameObject("BagLight");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = rarity;
        l.range = 3.2f;
        l.intensity = 1.6f;
        l.shadows = LightShadows.None;

        return root;
    }

    public static Color RarityColor(ItemData item)
    {
        if (item == null) return Palette.HudDim;
        switch (item.rarity)
        {
            case "legendary": return Palette.RarityLegendary;
            case "epic": return Palette.RarityEpic;
            case "rare": return Palette.RarityRare;
            case "uncommon": return Palette.RarityUncommon;
            default: return Palette.RarityCommon;
        }
    }
}
