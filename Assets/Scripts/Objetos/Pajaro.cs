using System.Collections.Generic;
using UnityEngine;

public enum TipoPajaro { Rojo, Amarillo, Negro }

// * Pajaro: cada tipo tiene su habilidad al hacer clic en pleno vuelo
public class Pajaro : MonoBehaviour
{
    public TipoPajaro tipo = TipoPajaro.Rojo;
    public Sprite[] frames;
    public Transform puntoResortera;      // ! la parte del pájaro que queda en la resortera
    public DatosPajaro datos;
    public GameObject plumas;
    public ParticleSystem estela;

    [HideInInspector] public Pajaro molde;

    public Vector2 Ajuste
    {
        get
        {
            Transform p = molde != null ? molde.puntoResortera : puntoResortera;
            return p != null ? (Vector2)transform.TransformVector(p.localPosition) : Vector2.zero;
        }
    }

    public string NombreColor => tipo.ToString().ToLower();
    public Vector2 VelocidadAntes { get; private set; } // ~ en el choque Unity ya la frenó


    static readonly List<GameObject> estelasAnteriores = new();
    bool lanzado = false;
    bool habilidadUsada = false;
    bool choco = false;
    float mecha = -1f;
    float tiempoVuelo = 0f;
    bool golpeado = false;
    float tiempoParpadeo = 2f;
    Rigidbody2D rb;
    SpriteRenderer render;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        render = GetComponent<SpriteRenderer>();
        if (estela != null && datos != null)
        {
            var principal = estela.main;
            principal.startColor = datos.color;
        }
    }

    // ^ Habilidad: solo funciona una vez
    public void UsarHabilidad()
    {
        if (habilidadUsada) return;
        if (tipo == TipoPajaro.Amarillo && choco) return; // ! el turbo solo antes de chocar
        habilidadUsada = true;

        if (tipo == TipoPajaro.Amarillo)
        {
            rb.linearVelocity *= 2f;
            Sonidos.Efecto("turbo");
        }
        if (tipo == TipoPajaro.Negro) Explotar();
    }

    public float MultiplicadorDanio(TipoMaterial material) => datos != null ? datos.Multiplicador(material) : 1f;

    void OnCollisionEnter2D(Collision2D choque)
    {
        if (rb.bodyType != RigidbodyType2D.Dynamic) return; // ! en la resortera no cuenta
        choco = true;

        // ^ Al primer choque suelta su estela
        if (estela != null && estela.transform.parent == transform)
        {
            estela.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            estela.transform.SetParent(null);
            Destroy(estela.gameObject, 60f);
        }

        // ^ Al primer golpe fuerte: su voz y plumas
        if (!golpeado && choque.relativeVelocity.magnitude > 0.7f)
        {
            golpeado = true;
            Sonidos.Efecto("pajaro_golpe_" + NombreColor);
            if (plumas != null) Instantiate(plumas, render.bounds.center, Quaternion.identity);
        }
        if (tipo == TipoPajaro.Negro && mecha < 0 && !habilidadUsada && tiempoVuelo > 0.1f) mecha = datos.mecha; // ! un roce al salir no prende la mecha
    }

    void FixedUpdate()
    {
        VelocidadAntes = rb.linearVelocity;
        if (rb.simulated && rb.bodyType == RigidbodyType2D.Dynamic) tiempoVuelo += Time.fixedDeltaTime;
    }

    // ^ Fuerza de un choque
    public static float Impacto(Collision2D choque)
    {
        float impacto = choque.relativeVelocity.magnitude;
        Pajaro pajaro = choque.gameObject.GetComponent<Pajaro>();
        return pajaro != null ? Mathf.Max(impacto, pajaro.VelocidadAntes.magnitude) : impacto;
    }

    // ^ Atraviesa lo que rompe con la energía que le sobró
    public void Atravesar(float gastado)
    {
        VelocidadAntes *= Mathf.Sqrt(Mathf.Clamp01(1f - gastado));
        rb.linearVelocity = VelocidadAntes;
    }

    void Update()
    {
        if (mecha > 0)
        {
            mecha -= Time.deltaTime;
            if (mecha <= 0) UsarHabilidad();
        }

        if (estela != null && !choco)
        {
            if (!lanzado && rb.simulated && rb.bodyType == RigidbodyType2D.Dynamic) // ~ recién lanzado: borra la estela anterior
            {
                lanzado = true;
                foreach (GameObject e in estelasAnteriores) if (e != null) Destroy(e);
                estelasAnteriores.Clear();
                estelasAnteriores.Add(estela.gameObject);
            }
            var emision = estela.emission;
            emision.enabled = rb.simulated && rb.bodyType == RigidbodyType2D.Dynamic && !choco;
        }
        if (frames.Length > 0) render.sprite = frames[ElegirFrame()];
    }

    // ^ Qué cara poner según lo que le pasa
    int ElegirFrame()
    {
        if (mecha > 0) return 4 + Mathf.Min(2, (int)((datos.mecha - mecha) / 0.5f)); // ~ el negro se infla
        if (golpeado) return tipo == TipoPajaro.Rojo ? 4 : tipo == TipoPajaro.Amarillo ? 5 : 3;
        if (tipo == TipoPajaro.Amarillo && habilidadUsada) return 4;
        if (rb.bodyType == RigidbodyType2D.Dynamic && rb.simulated) return 2;

        tiempoParpadeo -= Time.deltaTime;
        if (tiempoParpadeo > 0) return tiempoParpadeo < 0.15f ? 1 : 0;
        tiempoParpadeo = Random.Range(1.5f, 3.5f);
        return 0;
    }

    // ! la onda es la misma de la TNT
    void Explotar()
    {
        Sonidos.Efecto("explosion");
        Instantiate(Juego.instancia.explosion, transform.position, Quaternion.identity);
        TNT.Onda(rb.position, datos.radioExplosion, datos.fuerzaExplosion, rb, this);
        Destroy(gameObject);
    }

    // ~ cruz amarilla en la escena
    void OnDrawGizmos()
    {
        if (puntoResortera == null) return;
        Gizmos.color = Color.yellow;
        Vector3 p = puntoResortera.position;
        Gizmos.DrawLine(p + Vector3.left * 0.1f, p + Vector3.right * 0.1f);
        Gizmos.DrawLine(p + Vector3.down * 0.1f, p + Vector3.up * 0.1f);
    }
}
