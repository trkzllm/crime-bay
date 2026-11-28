using UnityEngine;
using Mirror;

// Триггер тревоги в городе: игрок с розыском входит в радиус — копы телепортируются
// к зоне и получают ускорение. Работает только на сервере, поэтому одинаково
// годится и для ботов, и для копов-игроков (через CopResponse → IResponder).
public class AlarmZone : MonoBehaviour
{
    public string label = "зона";
    public float radius = 14f;
    public float cooldown = 10f;
    public int warps = 2;
    public float boostSeconds = 7f;

    float next;
    Light beacon;

    void Start()
    {
        // маячок: горящая зона видна всем, это же и обратная связь для игрока
        GameObject go = new GameObject("Beacon");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        beacon = go.AddComponent<Light>();
        beacon.type = LightType.Point;
        beacon.color = Palette.Alarm;
        beacon.range = radius * 0.9f;
        beacon.intensity = 0f;
        beacon.shadows = LightShadows.None;
    }

    void Update()
    {
        bool hot = false;

        for (int i = 0; i < NetworkPlayer.All.Count; i++)
        {
            NetworkPlayer p = NetworkPlayer.All[i];
            if (p == null || !p.IsAlive || p.wanted <= 0) continue;
            if (Vector3.Distance(p.transform.position, transform.position) > radius) continue;
            hot = true;

            if (!NetworkServer.active || Time.time < next) continue;

            next = Time.time + cooldown;
            Debug.Log("[Zone] тревога: " + label + " (розыск " + p.wanted + ")");
            CopResponse.Alarm(transform.position, warps, boostSeconds);
            break;
        }

        if (beacon != null)
            beacon.intensity = Mathf.Lerp(beacon.intensity, hot ? 2.2f : 0f, Time.deltaTime * 5f);
    }
}
