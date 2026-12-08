using UnityEngine;

public enum TipoMaterial { Vidrio, Madera, Piedra }

// * Bloque: pierde vida con los golpes y se rompe al llegar a 0
public class Bloque : MonoBehaviour
{
    public DatosMaterial datos;
    public Sprite[] estados;
    public float umbralDanio = 2.5f;  // ~ golpes más suaves no hacen daño
    public float factorDanio = 10f;

    float vida;
    SpriteRenderer render;

    public TipoMaterial material => datos.tipo;

    void Start()
    {
        render = GetComponent<SpriteRenderer>();
        vida = datos.vida;
    }

    void OnCollisionEnter2D(Collision2D choque)
    {
        float impacto = Pajaro.Impacto(choque);
        if (impacto <= umbralDanio) return;

        Pajaro pajaro = choque.gameObject.GetComponent<Pajaro>();
        float multiplicador = pajaro != null ? pajaro.MultiplicadorDanio(material) : 1f;
        float golpe = (impacto - umbralDanio) * multiplicador;
        float vidaAntes = vida;
        RecibirGolpe(golpe);
        if (pajaro != null && vida <= 0 && vidaAntes > 0) pajaro.Atravesar(vidaAntes / (golpe * factorDanio));
    }

    public void RecibirGolpe(float golpe)
    {
        if (vida <= 0) return; // ! ya roto: no suma puntos dos veces

        vida -= golpe * factorDanio;
        if (vida <= 0)
        {
            Juego.instancia.SumarPuntos(datos.puntos, transform.position, datos.colorPuntos);
            Instantiate(Juego.instancia.humo, transform.position, Quaternion.identity);
            if (datos.astillas != null) Instantiate(datos.astillas, transform.position, Quaternion.identity);
            Sonidos.Efecto("rompe_" + NombreMaterial());
            DespertarVecinos(GetComponent<Collider2D>());
            Destroy(gameObject);
            return;
        }

        Sonidos.Efecto("golpe_" + NombreMaterial(), 0.1f);

        // ^ Mientras menos vida, más trizado
        if (estados.Length > 0)
        {
            float danio = 1f - vida / datos.vida;
            int indice = Mathf.Min(estados.Length - 1, (int)(danio * estados.Length));
            render.sprite = estados[indice];
        }
    }

    // ^ Despierta a los vecinos: entre piezas dormidas Unity no registra contactos
    public static void DespertarVecinos(Collider2D propio)
    {
        if (propio == null) return;
        Bounds b = propio.bounds;
        foreach (Collider2D c in Physics2D.OverlapBoxAll(b.center, b.size + Vector3.one * 0.1f, 0f))
            if (c != propio && c.attachedRigidbody != null) c.attachedRigidbody.WakeUp();
    }

    string NombreMaterial() => material.ToString().ToLower();
}
