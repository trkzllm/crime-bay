using System.Collections.Generic;
using UnityEngine;

public interface IDamageable
{
    void TakeDamage(float amount, Vector3 from);
    bool IsAlive { get; }
}

// Общее состояние забега: игрок, тревога, счёт в убежище, лента событий.
public class GameHub : MonoBehaviour
{
    public static GameHub I;

    public ThirdPersonPlayer player;
    public Camera cam;
    public Transform jailPoint;
    public Transform hospitalPoint;
    public Transform copSpawn;

    public int account;
    public float alarmTimer;
    public string prompt = "";

    public readonly List<string> feed = new List<string>();

    void Awake()
    {
        I = this;
    }

    void Update()
    {
        if (alarmTimer > 0f) alarmTimer = Mathf.Max(0f, alarmTimer - Time.deltaTime);
    }

    public bool AlarmActive
    {
        get { return alarmTimer > 0f; }
    }

    public void Notify(string text)
    {
        feed.Insert(0, text);
        while (feed.Count > 7) feed.RemoveAt(feed.Count - 1);
    }

    public void RaiseAlarm(float seconds)
    {
        bool idle = alarmTimer <= 0.05f;
        if (seconds > alarmTimer) alarmTimer = seconds;

        if (!idle) return;

        Notify("Тревога");

        NetManager net = NetManager.Net;
        if (net != null) net.Reinforce(copSpawn != null ? copSpawn.position : transform.position);
    }
}
