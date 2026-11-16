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

    public void Setup(int damageAmount, bool isCrit = false, bool isArmoredHit = false, bool isBurnDamage = false)
    {
        if (textMesh == null) textMesh = GetComponentInChildren<TMP_Text>();

        textMesh.SetText(isCrit ? $"{damageAmount}!" : damageAmount.ToString());

        if (isBurnDamage)
        {
            // Magma Yanma (Fire DoT) Hasarý: Anlýk küçük sarý ve koyu alev turuncusu tonlarý
            textColor = (Random.value > 0.45f)
                ? new Color(1.00f, 0.80f, 0.14f, 1f)  // Parlak Alev Sarýsý
                : new Color(1.00f, 0.36f, 0.05f, 1f); // Koyu Alev Turuncusu
        }
        else if (isCrit)
        {
            textColor = new Color(1f, 0.78f, 0.15f, 1f);
        }
        else if (isArmoredHit)
        {
            textColor = new Color(0.35f, 0.82f, 1f, 1f);
        }
        else
        {
            textColor = initialColor;
        }

        textColor.a = 1f;
        textMesh.color = textColor;

        // Yanma hasarý popuplarý küçük ve seri görünür (0.68x boyut)
        float scaleMult = isCrit ? 1.35f : (isBurnDamage ? 0.68f : 1f);
        transform.localScale = initialScale * scaleMult;
        disappearTimer = isBurnDamage ? 0.45f : DISAPPEAR_TIME_MAX;

        float upVel = isCrit ? 5.4f : (isBurnDamage ? 3.2f : 4.5f);
        moveVelocity = new Vector3(Random.Range(-1.4f, 1.4f), upVel, Random.Range(-1.4f, 1.4f));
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