using UnityEngine;

public class ShooterCameraSync : MonoBehaviour
{
    [Header("Niþancý Kamera Ayarlarý")]
    [Tooltip("Karakterin gövdesini kameranýn baktýðý yöne kilitler.")]
    public bool syncWithCamera = true;

    [Tooltip("Dönüþ yumuþaklýðý. Yüksek deðer daha hýzlý tepki verir.")]
    public float rotationSpeed = 25f;

    private PlayerStats stats;

    private void Awake()
    {
        stats = GetComponentInParent<PlayerStats>();
    }

    private void LateUpdate()
    {
        // Ana menü 3D sahnesindeyse (MenuProp) veya PlayerMovement devre dýþýysa ASLA rotasyona müdahale etme!
        PlayerMovement pm = GetComponent<PlayerMovement>();
        if ((pm != null && !pm.enabled) || gameObject.name.Contains("MenuProp") || transform.root.name.Contains("Menu_3D"))
        {
            enabled = false;
            return;
        }

        // Sadece yerel oyuncu VE ayaktayken (yerde knockdown deðilken) kameraya döner!
        if (stats != null && (!stats.isLocalPlayer || stats.IsIncapacitated)) return;

        // ESC Menüsü açýkken karakterin kendi ekseninde dönmesini kesin olarak durdur
        if (UIManager.IsGamePausedOrModalOpen) return;

        if (syncWithCamera && Camera.main != null)
        {
            Vector3 camForward = Camera.main.transform.forward;
            camForward.y = 0f;

            if (camForward.sqrMagnitude > 0.001f)
            {
                camForward.Normalize();
                Quaternion targetRotation = Quaternion.LookRotation(camForward);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
        }
    }
}