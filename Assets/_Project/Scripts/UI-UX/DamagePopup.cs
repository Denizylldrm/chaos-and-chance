using UnityEngine;
using TMPro;

public class DamagePopUp : MonoBehaviour
{
    private TMP_Text textMesh;
    private Vector3 moveVelocity;
    private float disappearTimer;
    private Color textColor;
    private Color initialColor;
    private Vector3 initialScale;

    private const float DISAPPEAR_TIME_MAX = 0.65f;

    private void Awake()
    {
        textMesh = GetComponentInChildren<TMP_Text>();
        if (textMesh != null)
        {
            initialColor = textMesh.color;
        }
        initialScale = transform.localScale;
    }

    public void Setup(int damageAmount, bool isCrit = false, bool isArmoredHit = false)
    {
        if (textMesh == null) textMesh = GetComponentInChildren<TMP_Text>();

        textMesh.SetText(isCrit ? $"{damageAmount}!" : damageAmount.ToString());

        if (isCrit)
        {
            // Kritik Vuruþ: Parlak Altýn Sarýsý
            textColor = new Color(1f, 0.78f, 0.15f, 1f);
        }
        else if (isArmoredHit)
        {
            // Zýrhlý Tank / Kalkanlý Ýskelet Vuruþu: Çelik Mavisi - Turkuaz
            textColor = new Color(0.35f, 0.82f, 1f, 1f);
        }
        else
        {
            // Normal Vuruþ: Standart renk
            textColor = initialColor;
        }

        textColor.a = 1f;
        textMesh.color = textColor;

        transform.localScale = isCrit ? (initialScale * 1.35f) : initialScale;
        disappearTimer = DISAPPEAR_TIME_MAX;

        moveVelocity = new Vector3(Random.Range(-1.8f, 1.8f), isCrit ? 5.4f : 4.5f, Random.Range(-1.8f, 1.8f));
    }

    private void LateUpdate()
    {
        if (Camera.main != null)
        {
            transform.rotation = Camera.main.transform.rotation;
        }

        transform.position += moveVelocity * Time.deltaTime;
        moveVelocity += Vector3.down * (9.5f * Time.deltaTime);

        if (disappearTimer > DISAPPEAR_TIME_MAX * 0.5f)
        {
            transform.localScale += Vector3.one * (1.2f * Time.deltaTime);
        }
        else
        {
            transform.localScale -= Vector3.one * (0.8f * Time.deltaTime);
        }

        disappearTimer -= Time.deltaTime;
        if (disappearTimer <= 0f)
        {
            float fadeSpeed = 4f;
            textColor.a -= fadeSpeed * Time.deltaTime;
            textMesh.color = textColor;

            if (textColor.a <= 0f)
            {
                if (ObjectPoolManager.Instance != null)
                    ObjectPoolManager.Instance.Despawn(gameObject);
                else
                    Destroy(gameObject);
            }
        }
    }
}