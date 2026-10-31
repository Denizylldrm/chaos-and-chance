using UnityEngine;

public class ShooterCameraSync : MonoBehaviour
{
    [Header("Niþancý Kamera Ayarlarý")]
    [Tooltip("Karakterin gövdesini kameranýn baktýðý yöne kilitler.")]
    public bool syncWithCamera = true;

    [Tooltip("Dönüþ yumuþaklýðý. Yüksek deðer daha hýzlý tepki verir.")]
    public float rotationSpeed = 25f;

    private void LateUpdate()
    {
        // Sadece ayar açýksa ve sahnede ana kamera varsa çalýþýr
        if (syncWithCamera && Camera.main != null)
        {
            // Kameranýn sadece yatay (X ve Z) eksenindeki yönünü al, Y (yukarý/aþaðý) eksenini sýfýrla
            Vector3 camForward = Camera.main.transform.forward;
            camForward.y = 0f;

            if (camForward.sqrMagnitude > 0.001f)
            {
                camForward.Normalize();
                Quaternion targetRotation = Quaternion.LookRotation(camForward);

                // Karakteri kameranýn baktýðý yöne döndür
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
        }
    }
}