using UnityEngine;

public class BossAtmosphereController : MonoBehaviour
{
    [Header("Sahne Referanslarý")]
    [Tooltip("Boþ býrakýlýrsa sahnedeki Directional Light otomatik bulunur.")]
    public Light directionalLight;

    [Header("Geçiþ Hýzý")]
    [Tooltip("Normalden Boss atmosferine geçiþ süresi (saniye)")]
    public float transitionDuration = 3.0f;

    [Header("Boss Atmosferi Hedef Renkleri")]
    [Tooltip("Skybox/Cubemap _Tint rengi (Overcast Low için kan kýrmýzýsý)")]
    public Color bossSkyTint = new Color(0.35f, 0.10f, 0.10f, 1f);
    public float bossSkyExposure = 0.65f;

    [Tooltip("Oynanýþ okunabilirliðini bozmayan kýzýl savaþ ýþýðý")]
    public Color bossLightColor = new Color(0.72f, 0.47f, 0.45f, 1f);
    public float bossLightIntensityMultiplier = 0.65f;

    [Header("Boss Sis (Linear Fog) Ayarlarý")]
    public Color bossFogColor = new Color(0.15f, 0.05f, 0.055f, 1f);
    public float bossFogStart = 35f;
    public float bossFogEnd = 180f;

    [Header("Test (Inspector'dan Elle Tetikleme)")]
    public bool forceBossAtmosphere = false;

    private static readonly int TintProp = Shader.PropertyToID("_Tint");
    private static readonly int ExposureProp = Shader.PropertyToID("_Exposure");

    private Material originalSkybox;
    private Material runtimeSkybox;

    private Color normalSkyTint = Color.gray;
    private float normalSkyExposure = 1f;

    private Color normalLightColor = Color.white;
    private float normalLightIntensity = 1f;

    private Color normalFogColor;
    private float normalFogStart;
    private float normalFogEnd;

    private float currentBlend = 0f;
    private bool isBossActive = false;
    private float nextCheckTime = 0f;

    private void Start()
    {
        if (directionalLight == null)
        {
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    directionalLight = lights[i];
                    break;
                }
            }
        }

        // Orijinal .mat asset'ini bozmamak için Skybox'ýn çalýþma aný kopyasýný oluþtur
        if (RenderSettings.skybox != null)
        {
            originalSkybox = RenderSettings.skybox;
            runtimeSkybox = new Material(originalSkybox);
            RenderSettings.skybox = runtimeSkybox;

            if (runtimeSkybox.HasProperty(TintProp))
                normalSkyTint = runtimeSkybox.GetColor(TintProp);
            if (runtimeSkybox.HasProperty(ExposureProp))
                normalSkyExposure = runtimeSkybox.GetFloat(ExposureProp);
        }

        if (directionalLight != null)
        {
            normalLightColor = directionalLight.color;
            normalLightIntensity = directionalLight.intensity;
        }

        normalFogColor = RenderSettings.fogColor;
        normalFogStart = RenderSettings.fogStartDistance;
        normalFogEnd = RenderSettings.fogEndDistance;
    }

    private void Update()
    {
        // Saniyede 4 kez aktif boss kontrolü yap (sýfýra yakýn CPU yükü)
        if (Time.time >= nextCheckTime)
        {
            nextCheckTime = Time.time + 0.25f;
            isBossActive = forceBossAtmosphere || HasLivingBoss();
        }

        float targetBlend = isBossActive ? 1f : 0f;
        if (Mathf.Approximately(currentBlend, targetBlend)) return;

        float step = Time.deltaTime / Mathf.Max(0.1f, transitionDuration);
        currentBlend = Mathf.MoveTowards(currentBlend, targetBlend, step);

        // Yumuþak S-eðrisi geçiþi
        float smoothT = Mathf.SmoothStep(0f, 1f, currentBlend);
        ApplyAtmosphere(smoothT);
    }

    private bool HasLivingBoss()
    {
        for (int i = 0; i < Enemy.ActiveEnemies.Count; i++)
        {
            Enemy e = Enemy.ActiveEnemies[i];
            if (e != null && e.isBoss && e.gameObject.activeInHierarchy)
                return true;
        }
        return false;
    }

    private void ApplyAtmosphere(float t)
    {
        if (runtimeSkybox != null)
        {
            if (runtimeSkybox.HasProperty(TintProp))
                runtimeSkybox.SetColor(TintProp, Color.Lerp(normalSkyTint, bossSkyTint, t));

            if (runtimeSkybox.HasProperty(ExposureProp))
                runtimeSkybox.SetFloat(ExposureProp, Mathf.Lerp(normalSkyExposure, bossSkyExposure, t));
        }

        if (directionalLight != null)
        {
            directionalLight.color = Color.Lerp(normalLightColor, bossLightColor, t);
            directionalLight.intensity = Mathf.Lerp(normalLightIntensity, normalLightIntensity * bossLightIntensityMultiplier, t);
        }

        if (RenderSettings.fog)
        {
            RenderSettings.fogColor = Color.Lerp(normalFogColor, bossFogColor, t);
            if (RenderSettings.fogMode == FogMode.Linear)
            {
                RenderSettings.fogStartDistance = Mathf.Lerp(normalFogStart, bossFogStart, t);
                RenderSettings.fogEndDistance = Mathf.Lerp(normalFogEnd, bossFogEnd, t);
            }
        }
    }

    private void OnDestroy()
    {
        // Sahne kapanýrken veya Play modundan çýkarken orijinal deðerleri geri yükle
        if (originalSkybox != null)
            RenderSettings.skybox = originalSkybox;

        if (runtimeSkybox != null)
            Destroy(runtimeSkybox);

        RenderSettings.fogColor = normalFogColor;
        RenderSettings.fogStartDistance = normalFogStart;
        RenderSettings.fogEndDistance = normalFogEnd;
    }
}
