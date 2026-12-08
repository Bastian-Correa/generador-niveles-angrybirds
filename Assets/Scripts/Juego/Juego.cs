using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

// * Juego: arma el nivel, maneja los pájaros, los turnos y el final
public class Juego : MonoBehaviour
{
    public static Juego instancia;

    public Resortera resortera;
    public Transform filaInicio;
    public Transform filaSiguiente;
    public GameObject[] prefabsPajaro;
    public Nivel[] niveles;
    public PiezasNivel piezas;
    public float piso = -3.78f;

    public TMP_Text textoPuntaje;
    public TMP_Text textoRecord;
    public TMP_Text textoNivel;
    public TMP_Text textoCerdos;
    public GameObject ventanaFin;
    public TMP_Text textoFin;
    public Image imagenEstrellas;
    public Sprite[] estrellas;
    public GameObject nuevoRecord;
    public GameObject botonSiguiente;
    public GameObject ventanaPausa;

    public GameObject humo;
    public GameObject explosion;
    public GameObject textoPuntos;
    public GameObject imagenPuntos;
    public Sprite puntosCerdo;
    public Sprite[] puntosPajaro;
    public int puntosPajaroSobrante = 10000;

    const float VEL_QUIETO = 0.3f;
    const float TIEMPO_QUIETO = 1f;
    const float TIEMPO_MAX_VUELO = 8f;
    const float ESPERA_FINAL = 2f;
    const int FILA_MAX = 5;           // ~ pájaros que caben con la separación normal
    const float VEL_FILA = 3f;
    const float VEL_CALMA = 0.5f;     // ~ idea de Science Birds
    const float ESPERA_MAX = 10f;
    const float PAUSA_SOBRANTE = 0.7f;

    Nivel nivel;
    Rigidbody2D[] pajaros;
    int siguiente = 0;
    bool pausado = false;
    Rigidbody2D actual;
    float tiempoVuelo, tiempoQuieto, tiempoFinal;
    float tiempoBonus = 1f;
    bool terminando = false;
    readonly List<Rigidbody2D> cuerpos = new List<Rigidbody2D>();
    readonly List<Collider2D> debajo = new List<Collider2D>();
    int puntaje = 0;

    public Rigidbody2D Actual => actual;
    public float XResortera => resortera.puntoLanzamiento.position.x;
    public Bounds Estructura { get; private set; }
    public bool Apuntando => resortera.pajaro != null;
    public bool Contando => terminando && Calmado && CerdosVivos() == 0;

    void Awake()
    {
        instancia = this;
    }

    void Start()
    {
        Time.timeScale = 1f;
        bool generado = Progreso.generado != null;
        nivel = generado ? Constructor.Construir(Progreso.generado, piezas, true, out _) : Instantiate(niveles[Progreso.nivel - 1]);
        Bounds limites = new Bounds(nivel.transform.position, Vector3.zero);
        foreach (Renderer r in nivel.GetComponentsInChildren<Renderer>()) limites.Encapsulate(r.bounds);
        Estructura = limites;
        CrearPajaros();
        cuerpos.AddRange(FindObjectsByType<Rigidbody2D>(FindObjectsSortMode.None));

        ventanaFin.SetActive(false);
        ventanaPausa.SetActive(false);
        textoNivel.text = generado ? Progreso.nombreGenerado : "Nivel " + Progreso.nivel;
        SumarPuntos(0);
        CargarSiguiente();

        // ^ En los niveles suena un ambiente, no música
        string[] ambientes = { "ambiente_sabana", "ambiente_selva", "ambiente_bosque" };
        Sonidos.Musica(ambientes[(Progreso.nivel - 1) % ambientes.Length]);
        Sonidos.Efecto("inicio_nivel");
    }

    // ^ Los pájaros esperan en fila, sin física hasta su turno
    void CrearPajaros()
    {
        TipoPajaro[] tipos = nivel.pajaros;
        pajaros = new Rigidbody2D[tipos.Length];
        siguiente = 0;
        for (int i = 0; i < tipos.Length; i++)
        {
            GameObject p = Instantiate(prefabsPajaro[(int)tipos[i]], new Vector3(XFila(i), piso, 0), Quaternion.identity);
            p.GetComponent<Pajaro>().molde = prefabsPajaro[(int)tipos[i]].GetComponent<Pajaro>();
            p.transform.position += Vector3.up * (piso - p.GetComponent<SpriteRenderer>().bounds.min.y);
            pajaros[i] = p.GetComponent<Rigidbody2D>();
            pajaros[i].simulated = false;
        }
    }

    // ~ el lugar de cada pájaro según cuántos quedan esperando; con muchos se juntan para caber
    float XFila(int i)
    {
        int primero = Mathf.Max(1, siguiente);
        int esperando = pajaros.Length - primero;
        float paso = filaSiguiente.position.x - filaInicio.position.x;
        if (esperando > FILA_MAX) paso *= (float)(FILA_MAX - 1) / (esperando - 1);
        return filaInicio.position.x + Mathf.Max(0, i - primero) * paso;
    }

    // ^ La fila sigue a FilaInicio y FilaSiguiente
    void AcomodarFila()
    {
        if (pajaros == null || terminando) return;
        for (int i = siguiente; i < pajaros.Length; i++)
        {
            Vector3 p = pajaros[i].transform.position;
            pajaros[i].transform.position = new Vector3(Mathf.MoveTowards(p.x, XFila(i), VEL_FILA * Time.deltaTime), p.y, p.z);
        }
    }

    public void SumarPuntos(int puntos)
    {
        puntaje += puntos;
        textoPuntaje.text = puntaje.ToString();
        int anterior = Progreso.creado >= 0 ? Progreso.RecordCreado(Progreso.creado) : Progreso.generado != null ? 0 : Progreso.Record(Progreso.nivel);
        textoRecord.text = "Record: " + Mathf.Max(anterior, puntaje);
    }

    public void SumarPuntos(int puntos, Vector3 donde, Color color)
    {
        SumarPuntos(puntos);
        TMP_Text texto = Instantiate(textoPuntos, donde, Quaternion.identity).GetComponent<TMP_Text>();
        texto.text = puntos.ToString();
        texto.color = color;
    }

    public void SumarPuntos(int puntos, Vector3 donde, Sprite imagen)
    {
        SumarPuntos(puntos);
        Instantiate(imagenPuntos, donde, Quaternion.identity).GetComponent<SpriteRenderer>().sprite = imagen;
    }

    void CargarSiguiente()
    {
        actual = pajaros[siguiente];
        siguiente++;
        resortera.Cargar(actual);
        if (siguiente > 1) Sonidos.Efecto("seleccion_" + actual.GetComponent<Pajaro>().NombreColor); // ~ cada pájaro "habla" al subir
        tiempoVuelo = 0;
        tiempoQuieto = 0;
    }

    void Update()
    {
        AcomodarFila();
        if (Keyboard.current.pKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (pausado) Continuar(); else Pausar();
        }
        if (Keyboard.current.rKey.wasPressedThisFrame) Reintentar();
        if (pausado) return;
        textoCerdos.text = "x " + CerdosVivos();

        // ! Sin cerdos se gana, aunque el pájaro siga volando
        if (!terminando && CerdosVivos() == 0)
        {
            terminando = true;
            if (resortera.pajaro != null)
            {
                resortera.pajaro = null;
                siguiente--;
            }
        }

        if (terminando)
        {
            tiempoFinal += Time.deltaTime;
            if (Calmado) ContarSobrantes();
            return;
        }

        if (resortera.pajaro != null) return;

        if (actual != null && Mouse.current.leftButton.wasPressedThisFrame && !SobreBoton())
        {
            Pajaro pajaro = actual.GetComponent<Pajaro>();
            if (pajaro != null) pajaro.UsarHabilidad();
        }

        // ^ El turno termina cuando el pájaro se detiene, se sale o vuela mucho
        tiempoVuelo += Time.deltaTime;
        bool fuera = actual == null || actual.position.y < -7 || Mathf.Abs(actual.position.x) > 25;
        if (!fuera) tiempoQuieto = actual.linearVelocity.magnitude < VEL_QUIETO ? tiempoQuieto + Time.deltaTime : 0;

        if (fuera || tiempoQuieto >= TIEMPO_QUIETO || tiempoVuelo >= TIEMPO_MAX_VUELO)
        {
            if (actual != null)
            {
                Instantiate(humo, actual.position, Quaternion.identity);
                Destroy(actual.gameObject);
                Sonidos.Efecto("pajaro_desaparece");
            }

            if (siguiente < pajaros.Length) CargarSiguiente();
            else terminando = true;
        }
    }

    // ^ Al ganar, cada pájaro que sobró da puntos extra
    void ContarSobrantes()
    {
        tiempoBonus -= Time.deltaTime;
        if (tiempoBonus > 0) return;

        if (CerdosVivos() > 0 || siguiente >= pajaros.Length)
        {
            Terminar();
            return;
        }

        Pajaro p = pajaros[siguiente].GetComponent<Pajaro>();
        siguiente++;
        SumarPuntos(puntosPajaroSobrante, p.transform.position + Vector3.up * 0.7f, puntosPajaro[(int)p.tipo]);
        Instantiate(humo, p.transform.position, Quaternion.identity);
        Sonidos.Efecto("grito_" + p.NombreColor);
        Destroy(p.gameObject);
        tiempoBonus = PAUSA_SOBRANTE;
    }

    // ^ Se gana o pierde cuando todo dejó de moverse
    bool calmado;
    bool Calmado => calmado || (calmado = tiempoFinal >= ESPERA_FINAL && (NivelQuieto() || tiempoFinal >= ESPERA_MAX));

    bool NivelQuieto()
    {
        float total = 0;
        foreach (Rigidbody2D r in cuerpos)
            if (r != null && r.simulated && r.bodyType == RigidbodyType2D.Dynamic) total += r.linearVelocity.magnitude;
        return total < VEL_CALMA;
    }

    // ^ Borra lo que se cayó del mundo y despierta lo que quedó en el aire
    void FixedUpdate()
    {
        cuerpos.RemoveAll(r => r == null);
        foreach (Rigidbody2D r in cuerpos)
        {
            if (!r.simulated || r.bodyType != RigidbodyType2D.Dynamic) continue;
            if (r.position.y < -7 && r != actual && r.GetComponent<Cerdo>() == null) Destroy(r.gameObject);
            else if (r.IsSleeping() && !Apoyado(r)) r.WakeUp();
        }
    }

    bool Apoyado(Rigidbody2D r)
    {
        Collider2D propio = r.GetComponent<Collider2D>();
        if (propio == null) return true;
        Bounds b = propio.bounds;
        Physics2D.OverlapBox(new Vector2(b.center.x, b.min.y), new Vector2(b.size.x * 0.9f, 0.1f), 0f, ContactFilter2D.noFilter, debajo);
        foreach (Collider2D c in debajo)
            if (c.attachedRigidbody != r && !c.isTrigger) return true;
        return false;
    }

    int CerdosVivos()
    {
        return Cerdo.Vivos;
    }

    bool SobreBoton() => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

    void Terminar()
    {
        bool gano = CerdosVivos() == 0;
        int ganadas = 0;
        bool record = false;
        if (gano)
        {
            ganadas = puntaje >= nivel.tresEstrellas ? 3 : puntaje >= nivel.dosEstrellas ? 2 : 1;
            if (Progreso.creado >= 0) record = Progreso.RegistrarCreado(Progreso.creado, puntaje, ganadas);
            else if (Progreso.generado == null) record = Progreso.RegistrarVictoria(Progreso.nivel, puntaje, ganadas);
        }

        Sonidos.DetenerMusica();
        Sonidos.Efecto(gano ? "victoria" : "derrota");
        string nombre = Progreso.generado != null ? Progreso.nombreGenerado : "Nivel " + Progreso.nivel;
        textoFin.text = (gano ? "¡" + nombre + " superado!" : "Los cerdos ganaron") + "\nPuntaje: " + puntaje;
        imagenEstrellas.sprite = estrellas[ganadas];
        imagenEstrellas.gameObject.SetActive(gano);
        nuevoRecord.SetActive(record);
        botonSiguiente.SetActive(gano && Progreso.generado == null && Progreso.nivel < Progreso.TOTAL_NIVELES);
        ventanaFin.SetActive(true);
        enabled = false;
    }

    // ! Estos los llaman los botones de las ventanas
    public void Pausar()
    {
        if (ventanaFin.activeSelf) return;
        Sonidos.Efecto("clic");
        pausado = true;
        Time.timeScale = 0f;
        ventanaPausa.SetActive(true);
    }

    public void Continuar()
    {
        Sonidos.Efecto("clic");
        pausado = false;
        Time.timeScale = 1f;
        ventanaPausa.SetActive(false);
    }

    public void Reintentar()
    {
        Sonidos.Efecto("clic");
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void Siguiente()
    {
        Progreso.nivel++;
        Reintentar();
    }

    public void IrAlMenu()
    {
        Sonidos.Efecto("clic");
        Time.timeScale = 1f;
        SceneManager.LoadScene(Progreso.generado != null ? Progreso.volverA : "Niveles"); // ~ el generado vuelve al generador; el creado, a Niveles
    }
}
