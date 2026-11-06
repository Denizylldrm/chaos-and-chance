using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class MountainSlideHandler : MonoBehaviour
{
    [Header("daðdan kayma ayarlarý")]
    [Tooltip("kaç dereceden dik yamaçlarda kaymaya baþlasýn ? (rampalar ~10 derecedir, daðlar 22+ derecedir")]
    [SerializeField] private float slideSlopeAngle = 20f;
    [SerializeField] private float slideSpeed = 18f;
    [SerializeField] private float arenaPushForce = 8f;

    [Header("mutlak gökyüzü tavaný(Çoklu zýplama güvenliði)")]
    [Tooltip("En üst kat (12m)+ güvenli zýplama payý. Oyuncu 50m üzerine çýkarsa aþaðý bastýrýlýr")]
    [SerializeField] private float absoluteMaxCeilingY = 55f;

    private CharacterController controller;
    private Vector3 slideVelocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

    }
    private void LateUpdate()
    {
        if (controller == null || !controller.enabled) return;
        //1. mutlak tavan kontrolü ( oyunuc 20x zýplama alsa bile 55m üzerine çýkmasýn)
        if(transform.position.y > absoluteMaxCeilingY)
        {
            Vector3 clampedPos = transform.position;
            clampedPos.y = absoluteMaxCeilingY;
            transform.position = clampedPos;
        }
        // 2. karakterin bastýðý zemini kontrol et: dað yamacýysa aþaðý kaydýr
        CheckAndSlideFromMountain();
    }

    private void CheckAndSlideFromMountain()
    {
        Vector3 origin = transform.position + Vector3.up * 0.5f;

        if(Physics.SphereCast(origin, controller.radius * 0.9f, Vector3.down, out RaycastHit hit, 1.8f))
        {
            float slopeAngle = Vector3.Angle(hit.normal, Vector3.up);
            bool isMountain = hit.collider.GetComponent<MountainWallGenerator>() != null;

            //eðer bastýðý yer bir dað ise veya 20 dereceden dik bir yamaçsa
            if((isMountain && hit.point.y > 0.2f) || slopeAngle >= slideSlopeAngle)
            {
                //yamacýn eðim yönüne aþaðý doðru kayma vectorü hesapla
                Vector3 slopeDownDir = Vector3.ProjectOnPlane(Vector3.down, hit.normal).normalized;
                //ek olarak harinanýn merkezine doðru hafifçe it ki daða sýkýþmasýn
                Vector3 toCenterDir = new Vector3(-transform.position.x, 0f, -transform.position.z).normalized;

                Vector3 finalSlide = (slopeDownDir * slideSpeed) + (toCenterDir * arenaPushForce);
                slideVelocity = Vector3.Lerp(slideVelocity, finalSlide, Time.deltaTime * 10f);

                controller.Move(slideVelocity * Time.deltaTime);
                return;
            }
        }
        slideVelocity = Vector3.Lerp(slideVelocity, Vector3.zero, Time.deltaTime * 8f);
    }
}
