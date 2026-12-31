using UnityEngine;
using UnityEngine.UI;

public class UIButtonJuice : MonoBehaviour,
    UnityEngine.EventSystems.IPointerEnterHandler,
    UnityEngine.EventSystems.IPointerExitHandler,
    UnityEngine.EventSystems.IPointerDownHandler,
    UnityEngine.EventSystems.IPointerUpHandler
{
    public float hoverScale = 1.07f;
    public float pressScale = 0.93f;
    public float smoothSpeed = 16f;

    private Vector3 baseScale = Vector3.one;
    private float targetMultiplier = 1f;
    private bool isHovered = false;
    private bool initialized = false;
    private Button btn;

    private void Awake()
    {
        // Aynı düğmedeki eski kayıtlar tek bir animasyon ve ses tetiklemeli.
        if (GetComponent<UIButtonJuice>() != this)
        {
            enabled = false;
            return;
        }

        InitScale();
    }

    private void InitScale()
    {
        if (initialized) return;
        initialized = true;
        baseScale = transform.localScale;
        if (baseScale.sqrMagnitude < 0.001f) baseScale = Vector3.one;
        btn = GetComponent<Button>();
    }

    private void OnEnable()
    {
        InitScale();
        targetMultiplier = 1f;
        isHovered = false;
        transform.localScale = baseScale;
    }

    private void OnDisable()
    {
        if (initialized)
            transform.localScale = baseScale;
    }

    private void Update()
    {
        if (btn != null && !btn.interactable)
        {
            targetMultiplier = 1f;
        }
        Vector3 desired = baseScale * targetMultiplier;
        transform.localScale = Vector3.Lerp(transform.localScale, desired, Time.unscaledDeltaTime * smoothSpeed);
    }

    public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (btn != null && !btn.interactable) return;
        isHovered = true;
        targetMultiplier = hoverScale;
        AudioManager.PlayUIHover();
    }

    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData)
    {
        isHovered = false;
        targetMultiplier = 1f;
    }

    public void OnPointerDown(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (btn != null && !btn.interactable) return;
        targetMultiplier = pressScale;
        AudioManager.PlayUIClick();
    }

    public void OnPointerUp(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (btn != null && !btn.interactable) return;
        targetMultiplier = isHovered ? hoverScale : 1f;
    }
}
