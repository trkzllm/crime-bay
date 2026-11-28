#if UNITY_EDITOR
using Mirror;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Генерирует префаб сетевого игрока и объект NetworkManager в текущей сцене.
public static class NetSetup
{
    // Транспорт ищем среди всех загруженных сборок Mirror: не зависим от имени сборки,
    // потому что KcpTransport живёт в Mirror.Transports, а TelepathyTransport — в Mirror.
    static bool TryAddTransport(GameObject go)
    {
        if (go.GetComponent<Transport>() != null) return true;

        System.Type fallback = null;
        System.Reflection.Assembly[] asms = System.AppDomain.CurrentDomain.GetAssemblies();

        for (int a = 0; a < asms.Length; a++)
        {
            System.Type[] types;
            try { types = asms[a].GetTypes(); }
            catch { continue; }

            for (int i = 0; i < types.Length; i++)
            {
                System.Type t = types[i];
                if (t == null || t.IsAbstract || !typeof(Transport).IsAssignableFrom(t)) continue;
                if (t.GetConstructor(System.Type.EmptyTypes) == null) continue;

                // KcpTransport — основной, у него есть порт и надёжный канал из коробки.
                if (t.Name == "KcpTransport")
                {
                    go.AddComponent(t);
                    Debug.Log("[NetSetup] Транспорт: " + t.FullName + " (" + asms[a].GetName().Name + ")");
                    return true;
                }

                if (fallback == null) fallback = t;
            }
        }

        if (fallback != null)
        {
            go.AddComponent(fallback);
            Debug.LogWarning("[NetSetup] KcpTransport не найден, взял " + fallback.FullName);
            return true;
        }

        Debug.LogError("[NetSetup] Транспорт Mirror не найден. Добавь KcpTransport на объект NetworkManager вручную.");
        return false;
    }

    [MenuItem("Crime Bay/1. Настроить сеть в сцене")]
    public static void Setup()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        // ---------- префаб игрока ----------
        GameObject template = new GameObject("NetPlayerTemplate");

        CharacterController cc = template.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.4f;
        cc.center = new Vector3(0f, 0.9f, 0f);

        template.AddComponent<NetworkIdentity>();

        GameObject camGo = new GameObject("PlayerCamera");
        camGo.transform.SetParent(template.transform, false);
        Camera cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 65f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 500f;
        camGo.AddComponent<AudioListener>();
        camGo.SetActive(false);

        template.AddComponent<NetworkPlayer>();

        string path = "Assets/Prefabs/NetPlayer.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(template, path);
        Object.DestroyImmediate(template);

        // ---------- префаб копа ----------
        GameObject copTemplate = new GameObject("CopTemplate");

        CharacterController ccc = copTemplate.AddComponent<CharacterController>();
        ccc.height = 1.8f;
        ccc.radius = 0.4f;
        ccc.center = new Vector3(0f, 0.9f, 0f);

        copTemplate.AddComponent<NetworkIdentity>();
        copTemplate.AddComponent<CopNet>();

        string copPath = "Assets/Prefabs/Cop.prefab";
        GameObject copPrefab = PrefabUtility.SaveAsPrefabAsset(copTemplate, copPath);
        Object.DestroyImmediate(copTemplate);

        // ---------- префаб мира (сейфы и сумки) ----------
        GameObject worldTemplate = new GameObject("WorldTemplate");
        worldTemplate.AddComponent<NetworkIdentity>();
        worldTemplate.AddComponent<NetWorld>();

        string worldPath = "Assets/Prefabs/World.prefab";
        GameObject worldPrefab = PrefabUtility.SaveAsPrefabAsset(worldTemplate, worldPath);
        Object.DestroyImmediate(worldTemplate);

        // ---------- менеджер ----------
        NetworkManager old = Object.FindFirstObjectByType<NetworkManager>();
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject nmGo = new GameObject("NetworkManager");
        TryAddTransport(nmGo);
        NetManager nm = nmGo.AddComponent<NetManager>();

        nm.playerPrefab = prefab;
        nm.autoCreatePlayer = true;
        nm.networkAddress = "localhost";

        nm.spawnPrefabs.Clear();
        nm.spawnPrefabs.Add(copPrefab);
        nm.spawnPrefabs.Add(worldPrefab);

        // ---------- точки спавна ----------
        NetworkStartPosition[] oldStarts = Object.FindObjectsByType<NetworkStartPosition>(FindObjectsSortMode.None);
        for (int i = 0; i < oldStarts.Length; i++) Object.DestroyImmediate(oldStarts[i].gameObject);

        Vector3[] spawns =
        {
            City.SpawnPoint,
            City.SpawnPoint + new Vector3(3f, 0f, 0f),
            City.SpawnPoint + new Vector3(-3f, 0f, 1.5f),
            City.SpawnPoint + new Vector3(1.5f, 0f, -2.5f)
        };

        for (int i = 0; i < spawns.Length; i++)
        {
            GameObject spawnGo = new GameObject("SpawnPoint" + (i + 1));
            spawnGo.transform.position = spawns[i];
            spawnGo.AddComponent<NetworkStartPosition>();
        }

        if (nm.offlineScene != string.Empty) nm.offlineScene = string.Empty;
        if (nm.onlineScene != string.Empty) nm.onlineScene = string.Empty;

        EditorSceneManager.MarkSceneDirty(nm.gameObject.scene);
        EditorSceneManager.SaveScene(nm.gameObject.scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[NetSetup] Готово: NetPlayer.prefab + Cop.prefab созданы, NetManager настроен");
    }
}
#endif
