using UnityEngine;

// * Cerdo: los golpes se acumulan hasta eliminarlo
public class Cerdo : MonoBehaviour
{
    public float resistencia = 4f;   // ~ normal 3, casco 5, rey 8
    public int puntos = 5000;
    public float golpeMinimo = 1f;    // ~ choques más suaves no lo dañan
    public Sprite[] frames;

    public static int Vivos { get; private set; }

    float vida;
    float tiempoGesto = 2f;
    float tiempoVolver = 0f;
    SpriteRenderer render;

    void Start()
    {
        render = GetComponent<SpriteRenderer>();
        vida = resistencia;
    }

    // ^ Se cuenta al aparecer y se descuenta al destruirse
    void OnEnable() => Vivos++;
    void OnDisable() => Vivos--;

    // ^ 0 = sano, 1 = con moretones, 2 = muy golpeado
    int NivelDanio()
    {
        float porcentaje = vida / resistencia;
        if (porcentaje > 0.66f) return 0;
        if (porcentaje > 0.33f) return 1;
        return 2;
    }

    void OnCollisionEnter2D(Collision2D choque)
    {
        float impacto = Pajaro.Impacto(choque);
        if (impacto >= golpeMinimo) RecibirGolpe(impacto);
    }

    public void RecibirGolpe(float golpe)
    {
        if (vida <= 0) return; // ! ya eliminado: no suma puntos dos veces

        vida -= golpe;
        if (vida <= 0)
        {
            Juego.instancia.SumarPuntos(puntos, transform.position, Juego.instancia.puntosCerdo);
            Instantiate(Juego.instancia.humo, transform.position, Quaternion.identity);
            Sonidos.Efecto("cerdo_muere");
            Bloque.DespertarVecinos(GetComponent<Collider2D>());
            Destroy(gameObject);
        }
        else if (golpe > 1f) Sonidos.Efecto("cerdo_golpe", 0.2f); // ~ los toques suaves no suenan
    }

    // ^ De vez en cuando parpadea o se ríe
    void Update()
    {
        if (transform.position.y < -7) RecibirGolpe(resistencia); // ! se cayó del mundo
        if (frames.Length < 9) return;
        int primero = NivelDanio() * 3;

        if (tiempoVolver > 0)
        {
            tiempoVolver -= Time.deltaTime;
            if (tiempoVolver <= 0) render.sprite = frames[primero];
            return;
        }

        render.sprite = frames[primero];
        tiempoGesto -= Time.deltaTime;
        if (tiempoGesto <= 0)
        {
            tiempoGesto = Random.Range(1.5f, 4f);
            bool parpadeo = Random.value < 0.7f;
            render.sprite = frames[primero + (parpadeo ? 1 : 2)];
            tiempoVolver = parpadeo ? 0.15f : 0.6f;
        }
    }
}
