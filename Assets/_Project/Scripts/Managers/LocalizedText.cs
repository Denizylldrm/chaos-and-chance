using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [Tooltip("LocalizationManager içindeki karþýlýk gelen kelime anahtarý. Örn: BTN_SINGLEPLAYER")]
    public string translationKey;

    private TMP_Text textComponent;

    private void Awake()
    {
        textComponent = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += UpdateText;
        UpdateText();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= UpdateText;
    }

    public void SetKey(string key)
    {
        translationKey = key;
        UpdateText();
    }

    public void UpdateText()
    {
        if (textComponent == null) textComponent = GetComponent<TMP_Text>();

        if (textComponent != null)
        {
            LocalizationManager.EnsureFontSupportForText(textComponent);
            if (!string.IsNullOrEmpty(translationKey))
            {
                textComponent.text = LocalizationManager.Get(translationKey);
            }
        }
    }
}