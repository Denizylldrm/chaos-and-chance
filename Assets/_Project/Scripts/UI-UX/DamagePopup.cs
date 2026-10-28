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

    public void Setup(int damageAmount)
    {
        if (textMesh == null) textMesh = GetComponentInChildren<TMP_Text>();

        textMesh.SetText(damageAmount.ToString());
        textColor = initialColor;
        textColor.a = 1f;
        textMesh.color = textColor;

        transform.localScale = initialScale;
        disappearTimer = DISAPPEAR_TIME_MAX;

        // MegaBonk tarzý yukarý ve rastgele saða/sola fýrlama ivmesi
        moveVelocity = new Vector3(Random.Range(-1.8f, 1.8f), 4.5f, Random.Range(-1.8f, 1.8f));
    }

    private void LateUpdate()
    {
        // 1. Yazýyý her zaman aktif kameraya doðru döndür (Billboard)
        if (Camera.main != null)
        {
            transform.rotation = Camera.main.transform.rotation;
        }

        // 2. Yukarý zýplama ve yerçekimi ile süzülme
        transform.position += moveVelocity * Time.deltaTime;
        moveVelocity += Vector3.down * (9.5f * Time.deltaTime);

        // 3. Ýlk yarýda hafif büyüme, ikinci yarýda küçülme (Pop efekti)
        if (disappearTimer > DISAPPEAR_TIME_MAX * 0.5f)
        {
            transform.localScale += Vector3.one * (1.2f * Time.deltaTime);
        }
        else
        {
            transform.localScale -= Vector3.one * (0.8f * Time.deltaTime);
        }

        // 4. Süre bitince þeffaflaþýp havuza dönme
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