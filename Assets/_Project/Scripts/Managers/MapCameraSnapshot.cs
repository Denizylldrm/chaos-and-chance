using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Camera))]
public class MapCameraSnapshot : MonoBehaviour
{
 public static MapCameraSnapshot Instance { get; private set; }

    [Tooltip("Harita oluþtuktan sonra ilk fotoðrafýn çekilme gecikmesi")]
    [SerializeField] private float initialCaptureDelay = 0.25f;

    [Tooltip("jackpot scriptinden tetiklemek istemezsen, paraþüt indikten sonra otomatik 2. çekim yapýlacak süre (0 = kapalý)")]
    [SerializeField] private float fallbackSecondCaptureDelay = 10f;

    [Tooltip("Fotoðraf çekilirken o tek kare için gizlenecek tag'ler")]
    [SerializeField] private string[] hiddenTagsDuringCapture = { "Player1", "Player2", "Player3", "Player4", "Enemy" };

    private Camera mapCam;

    private void Awake()
    {
        Instance = this;
        mapCam = GetComponent<Camera>();
        mapCam.enabled = false;
    }

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(initialCaptureDelay);
        CaptureCleanMap();

        if(fallbackSecondCaptureDelay > 0)
        {
            yield return new WaitForSeconds(fallbackSecondCaptureDelay);
            CaptureCleanMap();
        }

    }

    public static void RefreshMapSnapshot()
    {
        if (Instance != null)
            Instance.CaptureCleanMap();
    }

    public void CaptureCleanMap()
    {
        if (mapCam == null) return;

        List<Renderer> hiddenRenderers = new List<Renderer>();

        foreach(string tagName in hiddenTagsDuringCapture)
        {
            GameObject[] objs;
            try
            {
                objs = GameObject.FindGameObjectsWithTag(tagName);
            }
            catch
            {
                continue;
            }

            foreach(GameObject obj in objs)
            {
                if (obj == null) continue;
                foreach (Renderer r in obj.GetComponentsInChildren<Renderer>())
                {
                    if(r.enabled)
                    {
                        r.enabled = false;
                        hiddenRenderers.Add(r);
                    }
                }
            }
        }
        mapCam.Render();
        foreach(Renderer r in hiddenRenderers)
        {
            if(r != null) r.enabled  = true;
        }
    }


}
