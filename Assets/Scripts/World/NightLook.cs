using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Ночной вид города без единого ассета: небо, туман, свет и постобработка
// создаются кодом. Название NightLook, чтобы не конфликтовать с методом Look() у игрока.
public static class NightLook
{
    static Volume volume;

    public static void SetupWorld()
    {
        Sky();
        Fog();
        Ambient();
        Post();
    }

    static void Sky()
    {
        Shader sh = Shader.Find("Skybox/Procedural");
        if (sh == null) return;

        Material sky = new Material(sh);
        sky.SetFloat("_SunDisk", 2f);
        sky.SetFloat("_SunSize", 0.035f);
        sky.SetFloat("_SunSizeConvergence", 5f);
        sky.SetFloat("_AtmosphereThickness", 0.85f);
        sky.SetColor("_SkyTint", Palette.SkyTint);
        sky.SetColor("_GroundColor", Palette.SkyGround);
        sky.SetFloat("_Exposure", 0.85f);

        RenderSettings.skybox = sky;
        RenderSettings.sun = null;
    }

    static void Fog()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Palette.Fog;
        RenderSettings.fogDensity = 0.011f;
    }

    static void Ambient()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Palette.AmbientSky;
        RenderSettings.ambientEquatorColor = Palette.AmbientEquator;
        RenderSettings.ambientGroundColor = Palette.AmbientGround;
        RenderSettings.ambientIntensity = 1.5f;

        RenderSettings.reflectionIntensity = 0.7f;
    }

    // Глобальный Volume: тонмаппинг, блум от неона и фонарей, виньетка, цветокор.
    static void Post()
    {
        if (volume != null) return;

        GameObject go = new GameObject("GlobalVolume");
        volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        volume.sharedProfile = BuildProfile();
        Object.DontDestroyOnLoad(go);
    }

    static VolumeProfile BuildProfile()
    {
        VolumeProfile p = ScriptableObject.CreateInstance<VolumeProfile>();

        Tonemapping tone = p.Add<Tonemapping>(true);
        tone.mode.value = TonemappingMode.ACES;

        Bloom bloom = p.Add<Bloom>(true);
        bloom.threshold.value = 1.05f;
        bloom.intensity.value = 0.45f;
        bloom.scatter.value = 0.7f;
        bloom.tint.value = Palette.WindowCool;
        bloom.highQualityFiltering.value = true;

        ColorAdjustments color = p.Add<ColorAdjustments>(true);
        color.postExposure.value = 0.35f;
        color.contrast.value = 9f;
        color.saturation.value = 10f;
        color.colorFilter.value = Color.white;

        Vignette vignette = p.Add<Vignette>(true);
        vignette.intensity.value = 0.25f;
        vignette.smoothness.value = 0.45f;

        FilmGrain grain = p.Add<FilmGrain>(true);
        grain.type.value = FilmGrainLookup.Thin1;
        grain.intensity.value = 0.14f;
        grain.response.value = 0.8f;

        ChromaticAberration ca = p.Add<ChromaticAberration>(true);
        ca.intensity.value = 0.08f;

        return p;
    }

    // У камеры игрока постобработка должна быть включена явно.
    public static void EnablePostFx(Camera cam)
    {
        if (cam == null) return;

        UniversalAdditionalCameraData data = cam.GetComponent<UniversalAdditionalCameraData>();
        if (data == null) data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();

        data.renderPostProcessing = true;
        data.renderShadows = true;
    }
}
