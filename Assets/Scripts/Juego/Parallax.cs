using UnityEngine;

// * Parallax: la capa se mueve más lento que la cámara
[DefaultExecutionOrder(100)]
public class Parallax : MonoBehaviour
{
    [Range(0f, 1f)] public float factor = 0.5f; // ~ 0 = quieta, 1 = pegada a la cámara

    Transform cam;
    float xInicial, camInicial;

    void Start()
    {
        cam = Camera.main.transform;
        xInicial = transform.position.x;
        camInicial = cam.position.x;
    }

    void LateUpdate()
    {
        Vector3 p = transform.position;
        p.x = xInicial + (cam.position.x - camInicial) * factor;
        transform.position = p;
    }
}
