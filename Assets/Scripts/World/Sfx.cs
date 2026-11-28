using UnityEngine;

// Звук без ассетов: клипы синтезируются в коде (шум, тон, огибающая).
// Один 2D-источник на интерфейсные звуки, позиционные — через PlayClipAtPoint,
// дождь — отдельный зацикленный источник на камере.
public static class Sfx
{
    const int Rate = 44100;

    // Три независимые шины: эффекты, сирена, эмбиент (дождь). Раздельные громкости
    // дают нормальный микс без AudioMixer-ассета.
    public static float SfxVolume = 0.9f;
    public static float SirenVolume = 0.8f;
    public static float AmbienceVolume = 0.8f;

    static AudioSource ui;
    static AudioSource sirenSrc;
    static AudioSource rainSource;

    static AudioClip shot;
    static AudioClip copShot;
    static AudioClip hit;
    static AudioClip arrest;
    static AudioClip pickup;
    static AudioClip down;
    static AudioClip step;
    static AudioClip siren;
    static AudioClip sirenLoop;
    static AudioClip rain;

    static bool ready;

    public static void Init(Camera cam)
    {
        if (ready) return;
        ready = true;

        GameObject go = new GameObject("Sfx");
        Object.DontDestroyOnLoad(go);
        ui = go.AddComponent<AudioSource>();
        ui.playOnAwake = false;
        ui.spatialBlend = 0f;
        ui.volume = SfxVolume;

        GameObject sirenGo = new GameObject("SirenAudio");
        sirenGo.transform.SetParent(go.transform, false);
        sirenSrc = sirenGo.AddComponent<AudioSource>();
        sirenSrc.playOnAwake = false;
        sirenSrc.spatialBlend = 0f;
        sirenSrc.loop = true;
        sirenSrc.volume = SirenVolume;

        shot = Shot("sfx_shot", 0.26f, 34f, 95f, 1.3f);
        copShot = Shot("sfx_copshot", 0.2f, 46f, 150f, 0.9f);
        hit = NoiseBurst("sfx_hit", 0.09f, 70f, 0.8f);
        step = NoiseBurst("sfx_step", 0.07f, 60f, 0.45f);
        arrest = TwoTone("sfx_arrest", 0.55f, 620f, 940f);
        pickup = Sweep("sfx_pickup", 0.28f, 520f, 1180f);
        down = Sweep("sfx_down", 0.55f, 320f, 70f);
        siren = Sweep("sfx_siren", 1.9f, 640f, 1180f);
        sirenLoop = Looped(siren, "sfx_siren_loop", 0.9f);
        rain = NoiseLoop("sfx_rain", 2.5f, 0.35f);

        if (cam != null)
        {
            GameObject rainGo = new GameObject("RainAudio");
            rainGo.transform.SetParent(cam.transform, false);
            rainSource = rainGo.AddComponent<AudioSource>();
            rainSource.clip = rain;
            rainSource.loop = true;
            rainSource.volume = 0.3f * AmbienceVolume;
            rainSource.spatialBlend = 0f;
            rainSource.Play();
        }

        Debug.Log("[Sfx] клипы созданы: shot=" + (shot != null) + " rain=" + (rain != null) +
                  " siren=" + (sirenLoop != null) + " шагов=" + (step != null));
    }

    // ---------- игровые события ----------
    public static void Gunshot() { One(shot, 0.5f); }
    public static void Hit() { One(hit, 0.55f); }
    public static void Arrest() { One(arrest, 0.5f); }
    public static void Pickup() { One(pickup, 0.45f); }
    public static void Step() { One(step, 0.25f); }

    public static void CopShotAt(Vector3 pos) { PlayAt(copShot, pos, 0.5f); }
    public static void CopDownAt(Vector3 pos) { PlayAt(down, pos, 0.6f); }

    public static void Siren(bool on)
    {
        if (sirenSrc == null) return;

        if (on && !sirenSrc.isPlaying)
        {
            sirenSrc.clip = sirenLoop;
            sirenSrc.volume = SirenVolume;
            sirenSrc.Play();
        }
        else if (!on && sirenSrc.isPlaying)
        {
            sirenSrc.Stop();
        }
    }

    // Громкости из меню паузы: три шины пересчитываются сразу.
    public static void ApplyVolumes()
    {
        if (ui != null) ui.volume = SfxVolume;
        if (sirenSrc != null) sirenSrc.volume = SirenVolume;
        if (rainSource != null) rainSource.volume = 0.3f * AmbienceVolume;
    }

    static void One(AudioClip clip, float volume)
    {
        if (ui == null || clip == null) return;
        ui.PlayOneShot(clip, volume * SfxVolume);
    }

    static void PlayAt(AudioClip clip, Vector3 pos, float volume)
    {
        if (clip == null) return;
        AudioSource.PlayClipAtPoint(clip, pos, volume * SfxVolume);
    }

    // ---------- синтез ----------
    static AudioClip Shot(string name, float seconds, float decay, float toneHz, float toneMix)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        float[] data = new float[n];
        System.Random rnd = new System.Random(name.GetHashCode());
        float phase = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float env = Mathf.Exp(-t * decay);
            float noise = (float)(rnd.NextDouble() * 2.0 - 1.0) * env;

            phase += 2f * Mathf.PI * toneHz / Rate;
            float tone = Mathf.Sin(phase) * Mathf.Exp(-t * (decay * 0.7f));

            data[i] = Mathf.Clamp((noise + tone * toneMix) * 0.55f, -1f, 1f);
        }

        return Build(name, data);
    }

    static AudioClip NoiseBurst(string name, float seconds, float decay, float gain)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        float[] data = new float[n];
        System.Random rnd = new System.Random(name.GetHashCode());
        float last = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float env = Mathf.Exp(-t * decay);
            float raw = (float)(rnd.NextDouble() * 2.0 - 1.0);
            last = last * 0.55f + raw * 0.45f;
            data[i] = Mathf.Clamp(last * env * gain, -1f, 1f);
        }

        return Build(name, data);
    }

    static AudioClip Sweep(string name, float seconds, float fromHz, float toHz)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        float[] data = new float[n];
        float phase = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float hz = Mathf.Lerp(fromHz, toHz, t);
            phase += 2f * Mathf.PI * hz / Rate;
            float env = Mathf.Sin(Mathf.PI * t);
            data[i] = Mathf.Clamp(Mathf.Sin(phase) * env * 0.4f, -1f, 1f);
        }

        return Build(name, data);
    }

    static AudioClip TwoTone(string name, float seconds, float low, float high)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        float[] data = new float[n];
        float phase = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float hz = t < 0.5f ? low : high;
            phase += 2f * Mathf.PI * hz / Rate;
            float env = t < 0.06f ? t / 0.06f : Mathf.Exp(-(t - 0.06f) * 2.2f);
            data[i] = Mathf.Clamp(Mathf.Sin(phase) * env * 0.35f, -1f, 1f);
        }

        return Build(name, data);
    }

    static AudioClip Looped(AudioClip src, string name, float volume)
    {
        if (src == null) return null;
        float[] data = new float[src.samples];
        src.GetData(data, 0);

        for (int i = 0; i < data.Length; i++) data[i] *= volume;

        return Build(name, data);
    }

    static AudioClip NoiseLoop(string name, float seconds, float gain)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        float[] data = new float[n];
        System.Random rnd = new System.Random(name.GetHashCode());
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float raw = (float)(rnd.NextDouble() * 2.0 - 1.0);
            lp = lp * 0.92f + raw * 0.08f;

            // плавные края, чтобы шов петли не щёлкал
            float edge = 1f;
            int fade = Rate / 10;
            if (i < fade) edge = i / (float)fade;
            if (i > n - fade) edge = (n - i) / (float)fade;

            data[i] = Mathf.Clamp(lp * gain * edge, -1f, 1f);
        }

        return Build(name, data);
    }

    static AudioClip Build(string name, float[] data)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
