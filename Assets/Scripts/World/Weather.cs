using UnityEngine;
using UnityEngine.Rendering;

// Дождь: система частиц, привязанная к камере игрока. Ночь + мокрый асфальт
// без дождя читаются как студия, а не как улица.
public static class Weather
{
    public static void AttachRain(Camera cam)
    {
        if (cam == null) return;
        if (cam.transform.Find("Rain") != null) return;

        GameObject go = new GameObject("Rain");
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(0f, 9f, 0f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.duration = 2f;
        main.startLifetime = 1.15f;
        main.startSpeed = 24f;
        main.startSize = 0.022f;
        main.startColor = Palette.Alpha(Palette.WindowCool, 0.55f);
        main.maxParticles = 2600;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0.22f;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 900f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(46f, 1f, 46f);

        ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.lengthScale = 2.8f;
        r.velocityScale = 0.08f;
        r.material = RainMaterial();
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;

        ps.Play();
    }

    static Material RainMaterial()
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");

        Material m = new Material(sh);
        m.name = "RainMaterial";

        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Palette.Alpha(Palette.WindowCool, 0.5f));
        if (m.HasProperty("_Color")) m.SetColor("_Color", Palette.Alpha(Palette.WindowCool, 0.5f));

        // прозрачный режим URP-шейдера частиц
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
        if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;

        return m;
    }
}
