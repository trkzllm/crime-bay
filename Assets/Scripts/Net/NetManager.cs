using System.Collections.Generic;
using Mirror;
using UnityEngine;

// Менеджер сети: на сервере расставляет копов и присылает подкрепление.
// Префаб копа лежит в spawnPrefabs, его генерирует NetSetup.
public class NetManager : NetworkManager
{
    public int startCops = 3;
    public int maxCops = 8;
    public float reinforceCooldown = 20f;

    readonly List<CopNet> spawned = new List<CopNet>();
    float nextReinforce;

    public static NetManager Net
    {
        get { return singleton as NetManager; }
    }

    public override void OnStartServer()
    {
        base.OnStartServer();
        Debug.Log("[Net] сервер стартовал, порт " + (Transport.active is PortTransport pt ? pt.Port : 0));

        SpawnWorld();

        for (int i = 0; i < startCops; i++) SpawnCop();
    }

    GameObject PrefabOf<T>() where T : Component
    {
        for (int i = 0; i < spawnPrefabs.Count; i++)
        {
            GameObject p = spawnPrefabs[i];
            if (p != null && p.GetComponent<T>() != null) return p;
        }
        return null;
    }

    void SpawnWorld()
    {
        GameObject prefab = PrefabOf<NetWorld>();
        if (prefab == null)
        {
            Debug.LogError("[Net] в spawnPrefabs нет префаба с NetWorld — пересобери сцену через NetSetup");
            return;
        }

        GameObject go = Instantiate(prefab, Vector3.zero, Quaternion.identity);
        NetworkServer.Spawn(go);
        Debug.Log("[Net] мир заспавнен (сейфы/сумки)");
    }

    public override void OnStartClient()
    {
        base.OnStartClient();
        Debug.Log("[Net] клиент стартовал, адрес " + networkAddress);
    }

    public override void OnServerDisconnect(NetworkConnectionToClient conn)
    {
        Debug.Log("[Net] отключился игрок " + conn.connectionId);
        base.OnServerDisconnect(conn);
    }

    GameObject CopPrefab()
    {
        for (int i = 0; i < spawnPrefabs.Count; i++)
        {
            GameObject p = spawnPrefabs[i];
            if (p != null && p.GetComponent<CopNet>() != null) return p;
        }
        return null;
    }

    public CopNet SpawnCop()
    {
        GameObject prefab = CopPrefab();
        if (prefab == null)
        {
            Debug.LogError("[Net] в spawnPrefabs нет префаба с CopNet — пересобери сцену через NetSetup");
            return null;
        }

        if (spawned.Count >= maxCops) return null;

        Vector3 basePos = City.CopPoint;
        Vector3 offset = new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-4f, 4f));
        Vector3 pos = basePos + offset;

        GameObject go = Instantiate(prefab, pos, Quaternion.identity);
        CopNet cop = go.GetComponent<CopNet>();
        cop.home = pos;

        NetworkServer.Spawn(go);
        spawned.Add(cop);
        Debug.Log("[Net] коп заспавнен " + pos);
        return cop;
    }

    // Подкрепление: зовём, когда розыск держится высоко.
    public void Reinforce(Vector3 near)
    {
        if (!NetworkServer.active) return;
        if (Time.time < nextReinforce) return;
        if (spawned.Count >= maxCops) return;

        nextReinforce = Time.time + reinforceCooldown;

        CopNet cop = SpawnCop();
        if (cop == null) return;

        cop.Alert(near, 12f);

        if (GameHub.I != null) GameHub.I.Notify("Полиция вызвала подкрепление");
    }
}
