using UnityEngine;
using UnityEngine.UI;

public class CameraFeed : MonoBehaviour
{
    private RawImage background;
    private WebCamTexture webCamTexture;

    void Start()
    {
        background = GetComponent<RawImage>();
        WebCamDevice[] devices = WebCamTexture.devices;

        if (devices.Length > 0)
        {
            // Standard resolution for smooth WebGL performance
            webCamTexture = new WebCamTexture(devices[0].name, 640, 480);
            background.texture = webCamTexture;
            webCamTexture.Play();
        }
    }

    void Update()
    {
        if (webCamTexture != null && webCamTexture.isPlaying)
        {
            // WebGL camera feeds often mirror backwards. This flips the X-axis so it acts like a mirror.
            //background.uvRect = new Rect(1, 0, -1, 1);
        }
    }
}