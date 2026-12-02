using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Applies the scene's lighting preview independently of the episode.</summary>
public sealed class FarmDayNightLighting : MonoBehaviour
{
    [SerializeField] private Light sun;
    [SerializeField] private Material nightSky;
    [SerializeField] private Light[] floodlights;
    [SerializeField] private Light[] tractorHeadlights;
    [SerializeField] private MeshRenderer[] floodlightLenses;
    [SerializeField] private Material dayLens;
    [SerializeField] private Material nightLens;
    [SerializeField] private Renderer lakeSurface;

    private static readonly int NightBlend = Shader.PropertyToID("_NightBlend");
    private MaterialPropertyBlock lakeProperties;
    private Material daySky;
    private AmbientMode dayAmbientMode;
    private Color daySkyColor;
    private Color dayEquatorColor;
    private Color dayGroundColor;
    private Color dayFogColor;
    private Color daySunColor;
    private float daySunIntensity;
    private float dayReflectionIntensity;

    public bool IsNight { get; private set; }

    private void Awake()
    {
        daySky = RenderSettings.skybox;
        dayAmbientMode = RenderSettings.ambientMode;
        daySkyColor = RenderSettings.ambientSkyColor;
        dayEquatorColor = RenderSettings.ambientEquatorColor;
        dayGroundColor = RenderSettings.ambientGroundColor;
        dayFogColor = RenderSettings.fogColor;
        dayReflectionIntensity = RenderSettings.reflectionIntensity;
        daySunColor = sun.color;
        daySunIntensity = sun.intensity;
        lakeProperties = new MaterialPropertyBlock();
    }

    public void SetNight(bool night)
    {
        if (night == IsNight)
            return;

        IsNight = night;
        RenderSettings.skybox = night ? nightSky : daySky;
        RenderSettings.ambientMode = night ? AmbientMode.Trilight : dayAmbientMode;
        RenderSettings.ambientSkyColor = night ? new Color(0.30f, 0.36f, 0.52f) : daySkyColor;
        RenderSettings.ambientEquatorColor = night ? new Color(0.22f, 0.26f, 0.35f) : dayEquatorColor;
        RenderSettings.ambientGroundColor = night ? new Color(0.14f, 0.16f, 0.22f) : dayGroundColor;
        RenderSettings.fogColor = night ? new Color(0.075f, 0.10f, 0.17f) : dayFogColor;
        RenderSettings.reflectionIntensity = night ? 0.25f : dayReflectionIntensity;

        sun.color = night ? new Color(0.64f, 0.74f, 1f) : daySunColor;
        sun.intensity = night ? 0.16f : daySunIntensity;
        foreach (Light lamp in floodlights)
            lamp.enabled = night;
        foreach (Light lamp in tractorHeadlights)
            lamp.enabled = night;
        foreach (MeshRenderer lens in floodlightLenses)
            lens.sharedMaterial = night ? nightLens : dayLens;

        lakeSurface.GetPropertyBlock(lakeProperties);
        lakeProperties.SetFloat(NightBlend, night ? 1f : 0f);
        lakeSurface.SetPropertyBlock(lakeProperties);
        DynamicGI.UpdateEnvironment();
    }
}
