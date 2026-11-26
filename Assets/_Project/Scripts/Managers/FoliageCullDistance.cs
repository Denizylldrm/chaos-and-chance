using UnityEngine;

[RequireComponent(typeof(Camera))]
public class FoliageCullDistance : MonoBehaviour
{
    [Header("Render Distance Ayarlarý")]
    [SerializeField] private string foliageLayerName = "Foliage";
    [Tooltip("Kaç metreden sonrasýnda çim ve çiçekler renderlanmasýn")]
    [SerializeField] private float foliageRenderDistance = 45f;

    private void Start()
    {
        ApplyCullDistances();
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            ApplyCullDistances();
        }
    }

    public void ApplyCullDistances()
    {
        Camera cam = GetComponent<Camera>();
        if (cam == null) return;

        int layerIndex = LayerMask.NameToLayer(foliageLayerName);
        if(layerIndex < 0)
        {
            Debug.LogWarning($"[FoliageCullDistance] '{foliageLayerName}' adýnda bir layer bulunamadý! Layers menüsünden oluþturun.");
            return;
        }
        //0 býrakýlan diðer katmanlar kameranýn normal far clip plane mesafesini kullanýr
        float[] distances = new float[32];
        distances[layerIndex] = foliageRenderDistance;

        cam.layerCullDistances = distances;
       



    }

}
