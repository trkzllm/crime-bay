using UnityEngine;

// Живость улицы: светофоры и мигающие маяки на дальних башнях.
// Всё чисто визуальное, поэтому не требует синхронизации по сети.
public class TrafficLight : MonoBehaviour
{
    public Renderer red;
    public Renderer yellow;
    public Renderer green;

    public float phase;

    Material redOn, redOff, yellowOn, yellowOff, greenOn, greenOff;
    int state = -1;

    void Start()
    {
        redOn = Fx.Glow(Palette.Alarm, 2.4f);
        redOff = Fx.Mat(Palette.WallDark, 0.3f, 0f);
        yellowOn = Fx.Glow(Palette.LampWarm, 2.2f);
        yellowOff = Fx.Mat(Palette.WallDark, 0.3f, 0f);
        greenOn = Fx.Glow(Palette.Opened, 2.2f);
        greenOff = Fx.Mat(Palette.WallDark, 0.3f, 0f);
    }

    void Update()
    {
        float t = Mathf.Repeat(Time.time + phase, 13f);
        int now = t < 6f ? 0 : (t < 7.5f ? 1 : 2);

        if (now == state) return;
        state = now;

        if (red != null) red.sharedMaterial = now == 0 ? redOn : redOff;
        if (yellow != null) yellow.sharedMaterial = now == 1 ? yellowOn : yellowOff;
        if (green != null) green.sharedMaterial = now == 2 ? greenOn : greenOff;
    }
}

// Мигающий маяк: красная точка на крыше дальней башни.
public class Blink : MonoBehaviour
{
    Light lamp;
    public float rate = 0.9f;

    void Start()
    {
        lamp = GetComponent<Light>();
    }

    void Update()
    {
        if (lamp == null) return;
        lamp.intensity = Mathf.Repeat(Time.time * rate, 1f) < 0.18f ? 3.5f : 0f;
    }
}
