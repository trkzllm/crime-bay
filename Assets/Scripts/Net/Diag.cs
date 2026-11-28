using System.Collections;
using UnityEngine;

// Диагностика мира: CrimeBay.exe -diag пишет в лог, что видит камера и где стоит город.
public class Diag : MonoBehaviour
{
    public static bool Requested
    {
        get
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i].ToLowerInvariant() == "-diag") return true;
            return false;
        }
    }

    public static void AttachIfRequested()
    {
        if (!Requested) return;
        GameObject go = new GameObject("Diag");
        go.AddComponent<Diag>();
    }

    void Start()
    {
        StartCoroutine(Dump());
    }

    IEnumerator Dump()
    {
        yield return new WaitForSeconds(3f);

        Camera cam = Camera.main;
        if (cam == null)
        {
            Camera[] all = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            cam = all.Length > 0 ? all[0] : null;
        }

        Debug.Log("[Diag] камера: " + (cam != null
            ? cam.name + " pos=" + cam.transform.position.ToString("F2") + " culling=" + cam.cullingMask + " fov=" + cam.fieldOfView
            : "нет"));

        string[] names = { "Ground", "RoadX", "BankFloor", "BankWallN", "Police", "B7", "WallN" };

        for (int i = 0; i < names.Length; i++)
        {
            GameObject go = GameObject.Find(names[i]);
            if (go == null) { Debug.Log("[Diag] нет объекта " + names[i]); continue; }

            Renderer r = go.GetComponent<Renderer>();
            string mat = "нет рендерера";
            if (r != null)
            {
                mat = r.enabled + " shader=" + (r.sharedMaterial != null && r.sharedMaterial.shader != null ? r.sharedMaterial.shader.name : "null") +
                      " visible=" + r.isVisible + " layer=" + go.layer;
            }

            Debug.Log("[Diag] " + names[i] + " pos=" + go.transform.position.ToString("F2") +
                      " scale=" + go.transform.localScale.ToString("F2") + " " + mat);
        }

        RenderSettings rs = null;
        Debug.Log("[Diag] fog=" + RenderSettings.fog + " density=" + RenderSettings.fogDensity +
                  " ambient=" + RenderSettings.ambientLight + " sky=" + (RenderSettings.skybox != null ? RenderSettings.skybox.name : "нет"));
    }
}
