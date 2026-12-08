using UnityEngine;

// * TNT: explota con un golpe fuerte o con otra explosión
public class TNT : MonoBehaviour
{
    public Sprite puntos;
    public int valor = 1000;
    public float golpeParaExplotar = 2f;
    public float radio = 2.2f;
    public float fuerza = 12.5f;

    bool explotada = false;

    void OnCollisionEnter2D(Collision2D choque)
    {
        if (Pajaro.Impacto(choque) > golpeParaExplotar) Explotar();
    }

    public void Explotar()
    {
        if (explotada) return;
        explotada = true; // ! se marca antes: la onda puede tocarla de nuevo

        Sonidos.Efecto("tnt");
        Instantiate(Juego.instancia.explosion, transform.position, Quaternion.identity);
        Juego.instancia.SumarPuntos(valor, transform.position, puntos);
        Onda(transform.position, radio, fuerza, GetComponent<Rigidbody2D>(), null);
        Destroy(gameObject);
    }

    // ^ Empuja y daña todo lo cercano. También la usa el pájaro negro
    public static void Onda(Vector2 centro, float radio, float fuerza, Rigidbody2D origen, Pajaro pajaro)
    {
        Camara.Temblar(0.3f);
        foreach (Collider2D c in Physics2D.OverlapCircleAll(centro, radio))
        {
            Rigidbody2D otro = c.attachedRigidbody;
            if (otro == null || otro == origen || otro.bodyType != RigidbodyType2D.Dynamic) continue;

            Vector2 dir = otro.position - centro;
            float golpe = fuerza * Mathf.Max(0f, 1 - dir.magnitude / radio);
            otro.linearVelocity += dir.normalized * golpe;

            Bloque bloque = otro.GetComponent<Bloque>();
            if (bloque != null) bloque.RecibirGolpe(golpe * (pajaro != null ? pajaro.MultiplicadorDanio(bloque.material) : 1f));
            Cerdo cerdo = otro.GetComponent<Cerdo>();
            if (cerdo != null) cerdo.RecibirGolpe(golpe);
            TNT tnt = otro.GetComponent<TNT>();
            if (tnt != null) tnt.Explotar(); // ~ reacción en cadena
        }
    }
}
