using UnityEngine;

// * Camara: muestra el nivel, se acerca para apuntar y sigue al pájaro
public class Camara : MonoBehaviour
{
    public float minX = -1f;
    public float suavidad = 3f;
    public float tamanoMax = 4.9f;
    public Vector2 fondoMin = new Vector2(-23.8f, -5f);  // ~ límites del fondo
    public Vector2 fondoMax = new Vector2(23.8f, 4.95f);

    const float ESPERA_INICIO = 2f;
    const float ADELANTE = 2.7f;
    const float MARGEN = 0.6f;
    const float FILA_PAJAROS = 4f;

    Camera cam;
    static float temblor = 0f;
    Vector3 sacudida;
    float tamanoBase;
    float tiempo = 0;

    void Start()
    {
        cam = GetComponent<Camera>();
        tamanoBase = cam.orthographicSize;
        temblor = 0f; // ! static: no pasa de un nivel a otro
    }

    // ^ La llaman la TNT y el pájaro negro
    public static void Temblar(float fuerza)
    {
        temblor = Mathf.Max(temblor, Mathf.Min(fuerza, 0.35f));
    }

    void LateUpdate()
    {
        transform.position -= sacudida;
        Juego juego = Juego.instancia;
        Bounds nivel = juego.Estructura;

        // ^ Tamaño para ver el nivel entero
        float tamanoNivel = Mathf.Max(tamanoBase, (nivel.max.y + MARGEN - fondoMin.y) / 2f, (nivel.size.x / 2f + MARGEN) / cam.aspect);
        tamanoNivel = Mathf.Min(tamanoNivel, tamanoMax);

        float objetivoX = nivel.center.x;
        float tamano = tamanoNivel;
        float objetivoY = fondoMin.y + tamano;
        if (tiempo >= ESPERA_INICIO)
        {
            if (juego.Apuntando || juego.Contando)
            {
                float izquierda = juego.XResortera - FILA_PAJAROS;
                float anchoNivel = nivel.max.x + MARGEN - izquierda;
                tamano = Mathf.Clamp(anchoNivel / 2f / cam.aspect, tamanoBase, tamanoMax);
                objetivoX = izquierda + tamano * cam.aspect;
                objetivoY = fondoMin.y + tamano;
            }
            else if (juego.Actual != null)
            {
                objetivoX = Mathf.Clamp(juego.Actual.position.x + ADELANTE, minX, nivel.center.x);
                objetivoY = Mathf.Max(objetivoY, juego.Actual.position.y - tamano + 1f);
            }
            else objetivoX = transform.position.x;
        }

        // ^ Se acerca de a poco
        float t = tiempo == 0 ? 1f : suavidad * Time.deltaTime;
        tiempo += Time.deltaTime;
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, tamano, t);

        float alto = cam.orthographicSize, ancho = alto * cam.aspect;
        float x = Mathf.Clamp(Mathf.Lerp(transform.position.x, objetivoX, t), fondoMin.x + ancho, fondoMax.x - ancho);
        float y = Mathf.Clamp(Mathf.Lerp(transform.position.y, objetivoY, t), fondoMin.y + alto, fondoMax.y - alto);
        transform.position = new Vector3(x, y, transform.position.z);

        // ^ Sacudida que se apaga sola
        sacudida = (Vector3)(Random.insideUnitCircle * temblor);
        transform.position += sacudida;
        temblor = Mathf.MoveTowards(temblor, 0f, Time.deltaTime * 0.8f);
    }
}
