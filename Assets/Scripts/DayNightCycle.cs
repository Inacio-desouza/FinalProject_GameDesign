using UnityEngine;
using UnityEngine.Rendering;

public class DayNightCycle : MonoBehaviour
{
    public BikeController bike;
    public Light sun;

    [Header("Timing")]
    public float dayLength = 1000f;
    public float nightLength = 1000f;
    public float fadeLength = 300f;

    [Header("Sunset")]
    public Color sunsetLight = new Color(1f, 0.6f, 0.3f);
    public float sunsetIntensity = 0.9f;
    public Color sunsetAmbient = new Color(0.55f, 0.38f, 0.28f);
    public Color sunsetFog = new Color(0.95f, 0.6f, 0.35f);
    public Color sunsetSkyTint = new Color(0.9f, 0.45f, 0.25f);
    public float sunsetExposure = 0.9f;

    [Header("Night")]
    public Color nightLight = new Color(0.45f, 0.55f, 0.9f);
    public float nightIntensity = 0.25f;
    public Color nightAmbient = new Color(0.06f, 0.08f, 0.18f);
    public Color nightFog = new Color(0.05f, 0.06f, 0.12f);
    public Color nightSkyTint = new Color(0.1f, 0.12f, 0.35f);
    public float nightExposure = 0.12f;

    [Header("Night only objects")]
    public GameObject[] nightOnly;

    [Range(0f, 1f)] public float night;

    Material sky;
    Color dayLight, dayFog, daySkyTint;
    float dayIntensity, dayExposure;
    SphericalHarmonicsL2 dayProbe, sunsetProbe, nightProbe;

    void Start()
    {
        dayLight = sun.color;
        dayIntensity = sun.intensity;
        dayFog = RenderSettings.fogColor;
        dayProbe = RenderSettings.ambientProbe;

        if (RenderSettings.skybox != null)
        {
            sky = new Material(RenderSettings.skybox);
            RenderSettings.skybox = sky;
            if (sky.HasProperty("_Exposure")) dayExposure = sky.GetFloat("_Exposure");
            if (sky.HasProperty("_SkyTint")) daySkyTint = sky.GetColor("_SkyTint");
        }

        sunsetProbe = new SphericalHarmonicsL2();
        sunsetProbe.AddAmbientLight(sunsetAmbient);
        nightProbe = new SphericalHarmonicsL2();
        nightProbe.AddAmbientLight(nightAmbient);
    }

    void Update()
    {
        float cycle = dayLength + nightLength;
        float d = bike.distance % cycle;

        float target;
        if (d < dayLength)
            target = Mathf.InverseLerp(dayLength - fadeLength, dayLength, d);
        else
            target = 1f - Mathf.InverseLerp(cycle - fadeLength, cycle, d);

        night = Mathf.MoveTowards(night, target, Time.deltaTime * 2f);
        Apply(night);
    }

    void Apply(float n)
    {
        // 0 = day, 0.5 = sunset, 1 = night
        float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(n * 2f));
        float b = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(n * 2f - 1f));

        sun.color = Three(dayLight, sunsetLight, nightLight, n, a, b);
        sun.intensity = n < 0.5f ? Mathf.Lerp(dayIntensity, sunsetIntensity, a)
                                 : Mathf.Lerp(sunsetIntensity, nightIntensity, b);

        RenderSettings.fogColor = Three(dayFog, sunsetFog, nightFog, n, a, b);

        RenderSettings.ambientProbe = n < 0.5f
            ? dayProbe * (1f - a) + sunsetProbe * a
            : sunsetProbe * (1f - b) + nightProbe * b;

        if (sky != null)
        {
            if (sky.HasProperty("_Exposure"))
                sky.SetFloat("_Exposure", n < 0.5f ? Mathf.Lerp(dayExposure, sunsetExposure, a)
                                                   : Mathf.Lerp(sunsetExposure, nightExposure, b));
            if (sky.HasProperty("_SkyTint"))
                sky.SetColor("_SkyTint", Three(daySkyTint, sunsetSkyTint, nightSkyTint, n, a, b));
        }

        bool isNight = n > 0.75f;
        foreach (GameObject g in nightOnly)
            if (g != null && g.activeSelf != isNight) g.SetActive(isNight);
    }

    Color Three(Color day, Color mid, Color end, float n, float a, float b)
    {
        return n < 0.5f ? Color.Lerp(day, mid, a) : Color.Lerp(mid, end, b);
    }

    void OnDestroy()
    {
        RenderSettings.ambientProbe = dayProbe;
    }
}