using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class UISpriteSheetAnimator : MonoBehaviour
{
    [Header("Sprite Sheet Kareleri (64 Kare veya 24 Kare)")]
    public Sprite[] frames;

    [Header("Akýcýlýk ve Hýz Ayarlarý")]
    [Tooltip("64 karelik (8x8) sheet için 28-32 arasý, 24 karelik (6x4) sheet için 10-12 arasý idealdir.")]
    [Range(2f, 60f)]
    public float framesPerSecond = 28f;

    [Tooltip("AÇIKSA: Kareler arasýnda 144 FPS pürüzsüz geçiþ (Crossfade) yapar; 30 FPS kasma hissini %100 yok eder!")]
    public bool enableSmoothFrameBlending = true;

    public bool useUnscaledTime = true;

    private Image primaryImage;
    private Image blendOverlayImage;
    private float animProgress;

    private void Awake()
    {
        primaryImage = GetComponent<Image>();
        if (primaryImage != null)
        {
            primaryImage.preserveAspect = true;
        }

        if (enableSmoothFrameBlending)
        {
            EnsureBlendOverlayExists();
        }
    }

    private void EnsureBlendOverlayExists()
    {
        if (blendOverlayImage != null) return;

        Transform existing = transform.Find("SmoothBlend_Overlay");
        if (existing != null)
        {
            blendOverlayImage = existing.GetComponent<Image>();
            return;
        }

        GameObject overlayObj = new GameObject("SmoothBlend_Overlay");
        overlayObj.transform.SetParent(transform, false);

        RectTransform rt = overlayObj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        blendOverlayImage = overlayObj.AddComponent<Image>();
        blendOverlayImage.preserveAspect = true;
        blendOverlayImage.raycastTarget = false;
        blendOverlayImage.color = new Color(1f, 1f, 1f, 0f);
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0 || primaryImage == null) return;

        float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        animProgress += dt * Mathf.Max(1f, framesPerSecond);

        int totalFrames = frames.Length;
        if (animProgress >= totalFrames)
        {
            animProgress %= totalFrames;
        }

        int currentIdx = Mathf.FloorToInt(animProgress) % totalFrames;
        int nextIdx = (currentIdx + 1) % totalFrames;
        float subFrameLerp = animProgress - Mathf.Floor(animProgress);

        if (frames[currentIdx] != null)
        {
            primaryImage.sprite = frames[currentIdx];
        }

        if (enableSmoothFrameBlending)
        {
            EnsureBlendOverlayExists();
            if (blendOverlayImage != null && frames[nextIdx] != null)
            {
                if (!blendOverlayImage.gameObject.activeSelf)
                    blendOverlayImage.gameObject.SetActive(true);

                blendOverlayImage.sprite = frames[nextIdx];
                blendOverlayImage.color = new Color(1f, 1f, 1f, subFrameLerp);
            }
        }
        else if (blendOverlayImage != null && blendOverlayImage.gameObject.activeSelf)
        {
            blendOverlayImage.gameObject.SetActive(false);
        }
    }
}