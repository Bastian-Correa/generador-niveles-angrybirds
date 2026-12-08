using UnityEngine;
using UnityEngine.InputSystem;

// * Resortera: se arrastra el pájaro con el mouse y al soltar sale disparado
public class Resortera : MonoBehaviour
{
    public Rigidbody2D pajaro;
    public Transform puntoLanzamiento;
    public float estiramientoMax = 1.4f;
    public float fuerza = 12f;

    public LineRenderer bandaAtras;
    public LineRenderer bandaFrente;
    public Transform amarreAtras;
    public Transform amarreFrente;
    public Transform trayectoria;

    bool arrastrando = false;
    Vector2 ajuste;
    Pajaro datosPajaro;
    float bajoMax;                       // ~ cuánto puede bajar sin tocar el suelo

    void Start()
    {
        trayectoria.gameObject.SetActive(false);
        if (pajaro != null) Cargar(pajaro);
    }

    public void Cargar(Rigidbody2D nuevo)
    {
        pajaro = nuevo;
        pajaro.simulated = true;
        pajaro.bodyType = RigidbodyType2D.Kinematic;
        pajaro.linearVelocity = Vector2.zero;
        pajaro.angularVelocity = 0;
        pajaro.transform.rotation = Quaternion.identity;
        datosPajaro = pajaro.GetComponent<Pajaro>();
        ajuste = datosPajaro.Ajuste;
        if (datosPajaro.datos != null)
            foreach (SpriteRenderer punto in trayectoria.GetComponentsInChildren<SpriteRenderer>(true)) punto.color = datosPajaro.datos.color;
        pajaro.transform.position = (Vector2)puntoLanzamiento.position - ajuste;
        bajoMax = BajoMax();
    }

    // ^ Busca el suelo bajo la resortera
    float BajoMax()
    {
        Vector2 reposo = puntoLanzamiento.position;
        float radio = pajaro.GetComponent<Collider2D>().bounds.extents.y;
        foreach (RaycastHit2D golpe in Physics2D.RaycastAll(reposo, Vector2.down, 10f))
        {
            if (golpe.collider.isTrigger || golpe.collider.GetComponent<Pajaro>() != null || golpe.transform.IsChildOf(transform)) continue;
            return Mathf.Max(0, reposo.y - golpe.point.y - radio - 0.05f);
        }
        return estiramientoMax;
    }

    void Update()
    {
        if (pajaro == null || Time.timeScale == 0) return;

        Vector2 mouse = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        Vector2 reposo = puntoLanzamiento.position;
        ajuste = datosPajaro.Ajuste;
        if (!arrastrando) pajaro.transform.position = reposo - ajuste;

        // ^ Solo si se hace clic sobre el pájaro
        if (Mouse.current.leftButton.wasPressedThisFrame && Vector2.Distance(mouse, reposo) < 0.6f)
        {
            arrastrando = true;
            Sonidos.Efecto("estirar");
        }

        if (!arrastrando) return;

        if (Mouse.current.leftButton.isPressed)
        {
            Vector2 estirado = Vector2.ClampMagnitude(mouse - reposo, estiramientoMax);
            estirado.y = Mathf.Max(estirado.y, -bajoMax);
            pajaro.transform.position = reposo + estirado - ajuste;
            MostrarTrayectoria(reposo + estirado, -estirado * fuerza);
        }
        else
        {
            Lanzar();
        }
    }

    void LateUpdate()
    {
        // ^ Las bandas van de cada brazo al pájaro
        Vector3 destino = puntoLanzamiento.position;
        if (pajaro != null) destino = (Vector2)pajaro.transform.position + ajuste + Vector2.left * 0.15f;

        bandaAtras.SetPosition(0, amarreAtras.position);
        bandaAtras.SetPosition(1, destino);
        bandaFrente.SetPosition(0, amarreFrente.position);
        bandaFrente.SetPosition(1, destino);
    }

    // ^ Parábola: p = p0 + v*t + g*t²/2
    void MostrarTrayectoria(Vector2 desde, Vector2 velocidad)
    {
        Vector2 gravedad = Physics2D.gravity * pajaro.gravityScale;
        trayectoria.gameObject.SetActive(true);
        for (int i = 0; i < trayectoria.childCount; i++)
        {
            float t = (i + 1) * 0.07f;
            trayectoria.GetChild(i).position = desde + velocidad * t + gravedad * t * t / 2;
        }
    }

    public float BajoMaxActual => bajoMax;

    // ^ Lanza sin mouse (lo usa el bot)
    public void Disparar(Vector2 estirado)
    {
        if (pajaro == null) return;
        estirado = Vector2.ClampMagnitude(estirado, estiramientoMax);
        estirado.y = Mathf.Max(estirado.y, -bajoMax);
        pajaro.transform.position = (Vector2)puntoLanzamiento.position + estirado - ajuste;
        Lanzar();
    }

    // ^ Sale al lado contrario del estiramiento
    void Lanzar()
    {
        trayectoria.gameObject.SetActive(false);

        Vector2 estirado = (Vector2)puntoLanzamiento.position - ((Vector2)pajaro.transform.position + ajuste);
        pajaro.bodyType = RigidbodyType2D.Dynamic;
        pajaro.linearVelocity = estirado * fuerza;

        Sonidos.Efecto("lanzar");
        Sonidos.Efecto("grito_" + pajaro.GetComponent<Pajaro>().NombreColor);

        pajaro = null;
        arrastrando = false;
    }
}
