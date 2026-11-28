using Mirror;
using UnityEngine;

// Единственный скрипт, который надо повесить на объект в сцене.
// Город, свет, копы и сетевой UI строятся в рантайме. Игрок приходит из Mirror.
public class Bootstrap : MonoBehaviour
{
    void Awake()
    {
        Application.targetFrameRate = 60;

        // чистим сцену от стандартной камеры и света, чтобы не было дублей
#if UNITY_6000_0_OR_NEWER
        Camera[] cams = Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude);
#elif UNITY_2023_1_OR_NEWER
        Camera[] cams = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
#else
        Camera[] cams = Object.FindObjectsOfType<Camera>();
#endif
        for (int i = 0; i < cams.Length; i++) Object.Destroy(cams[i].gameObject);

#if UNITY_6000_0_OR_NEWER
        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude);
#elif UNITY_2023_1_OR_NEWER
        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
#else
        Light[] lights = Object.FindObjectsOfType<Light>();
#endif
        for (int i = 0; i < lights.Length; i++) Object.Destroy(lights[i].gameObject);

        SetupLighting();

        CityAnchors anchors = City.Build();

        GameObject hubGo = new GameObject("GameHub");
        GameHub hub = hubGo.AddComponent<GameHub>();
        hub.copSpawn = Point(anchors.copSpawn, "CopSpawn");
        hub.jailPoint = Point(anchors.jail, "Jail");
        hub.hospitalPoint = Point(anchors.hospital, "Hospital");

        // Копов расставляет сервер (NetManager.OnStartServer), локально их не создаём.
        hubGo.AddComponent<NetUI>();

        Diag.AttachIfRequested();

        if (NetworkManager.singleton == null)
            hub.Notify("NetworkManager не найден: меню Crime Bay → Настроить сеть");
        else
            hub.Notify("Нажми ХОСТ в левом верхнем углу");
    }

    static Transform Point(Vector3 pos, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.position = pos;
        return go.transform;
    }

    void SetupLighting()
    {
        // Луна вместо солнца: холодный контровой свет и мягкая тень,
        // а весь тёплый свет города дают фонари и неон в City.
        GameObject sun = new GameObject("Moon");
        Light l = sun.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = Palette.Moon;
        l.intensity = 0.95f;
        l.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(38f, -145f, 0f);

        // холодная подсветка с другой стороны: силуэты перестают быть чёрными пятнами
        GameObject fill = new GameObject("Fill");
        Light f = fill.AddComponent<Light>();
        f.type = LightType.Directional;
        f.color = Palette.Fill;
        f.intensity = 0.35f;
        f.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.Euler(14f, 40f, 0f);

        NightLook.SetupWorld();
    }

    // Сцену собирать руками не нужно: Play — и всё строится само.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBoot()
    {
#if UNITY_6000_0_OR_NEWER
        if (Object.FindObjectsByType<Bootstrap>(FindObjectsInactive.Exclude).Length > 0) return;
#elif UNITY_2023_1_OR_NEWER
        if (Object.FindObjectsByType<Bootstrap>(FindObjectsSortMode.None).Length > 0) return;
#else
        if (Object.FindObjectsOfType<Bootstrap>().Length > 0) return;
#endif
        GameObject go = new GameObject("Bootstrap");
        go.AddComponent<Bootstrap>();
    }
}
