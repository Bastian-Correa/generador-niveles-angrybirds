using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// * Tirador: bot que juega solo para probar si los niveles se pueden ganar
public class Tirador : MonoBehaviour
{
    public bool activo = false;           // ~ tecla B
    public float velocidad = 4f;
    public float esperaTiro = 1f;

    // ! static: el lote pasa de escena en escena
    public static List<NivelGenerado> lote;
    public static List<string> metodos;
    public static string resumen;
    public static int intentosLote = 2;      // ~ los elige el Generador
    public static float velocidadLote = 4f;
    static int indice, intento;
    static bool cargando;                    // ~ true solo si el nivel lo abrió el bot
    static StringBuilder csv;

    Resortera resortera;
    Transform blanco;
    float espera, esperaFin;
    int disparos, cerdosInicio;
    bool anotado;

    public static void Empezar(List<NivelGenerado> niveles, List<string> origen)
    {
        lote = niveles;
        metodos = origen;
        indice = 0;
        intento = 0;
        csv = new StringBuilder("metodo,nivel,intento,gano,pajaros_usados,pajaros_total,cerdos_inicio,cerdos_restantes,dificultad\n");
        CargarNivel();
    }

    static void CargarNivel()
    {
        Progreso.generado = lote[indice].Clonar();
        Progreso.creado = -1;
        Progreso.nombreGenerado = "Bot " + (indice + 1) + "/" + lote.Count + (intento > 0 ? ", intento " + (intento + 1) : "");
        Progreso.volverA = "Generador";
        cargando = true;
        SceneManager.LoadScene("SampleScene");
    }

    bool Jugando => activo || lote != null;

    void Start()
    {
        resortera = FindFirstObjectByType<Resortera>();
        // ! si se salió con pausa y se entró a otro nivel, el lote se cancela
        if (lote != null && !cargando) { lote = null; Time.timeScale = 1f; }
        cargando = false;
    }

    void Update()
    {
        if (Keyboard.current.bKey.wasPressedThisFrame)
        {
            activo = !activo;
            if (!activo && lote == null && Time.timeScale > 0) Time.timeScale = 1f;
        }
        Juego juego = Juego.instancia;
        if (!Jugando || juego == null) return;
        if (cerdosInicio == 0) cerdosInicio = Cerdo.Vivos;

        if (!juego.enabled)
        {
            esperaFin += Time.unscaledDeltaTime;
            if (lote != null && !anotado && esperaFin > 1f) Anotar();
            return;
        }
        if (Time.timeScale == 0) return;
        Time.timeScale = lote != null ? velocidadLote : velocidad;

        if (juego.Apuntando)
        {
            espera += Time.deltaTime;
            if (espera >= esperaTiro) { espera = 0; Tirar(); }
        }
        else Habilidad(juego.Actual);
    }

    // ^ Elige un cerdo y busca el ángulo que lo alcanza
    void Tirar()
    {
        blanco = ElegirCerdo();
        if (blanco == null) return;
        Vector2 reposo = resortera.puntoLanzamiento.position;
        Vector2 objetivo = (Vector2)blanco.position + Vector2.right * Random.Range(-0.15f, 0.15f);
        Vector2 g = Physics2D.gravity * resortera.pajaro.gravityScale;
        float bajoMax = resortera.BajoMaxActual;

        // ^ Prueba ángulos: donde el error cambia de signo, la parábola pasa por el cerdo
        List<Vector2> soluciones = new List<Vector2>();
        float errorAntes = 0, mejorError = float.MaxValue;
        Vector2 mejor = Vector2.zero;
        for (float a = -20f; a <= 80f; a += 0.25f)
        {
            Vector2 dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
            float m = resortera.estiramientoMax;
            if (dir.y > 0) m = Mathf.Min(m, bajoMax / dir.y);
            Vector2 inicio = reposo - dir * m, vel = dir * m * resortera.fuerza;
            float t = (objetivo.x - inicio.x) / vel.x;
            if (m < 0.2f || t <= 0) continue;
            float error = inicio.y + vel.y * t + g.y * t * t / 2 - objetivo.y;
            if (errorAntes < 0 && error >= 0 || errorAntes > 0 && error <= 0) soluciones.Add(-dir * m);
            if (Mathf.Abs(error) < mejorError) { mejorError = Mathf.Abs(error); mejor = -dir * m; }
            errorAntes = error;
        }
        bool alto = (disparos + intento) % 2 == 1; // ~ alterna tiro bajo y tiro alto
        Vector2 estirado = soluciones.Count == 0 ? mejor : alto ? soluciones[soluciones.Count - 1] : soluciones[0];
        disparos++;
        resortera.Disparar(estirado);
    }

    Transform ElegirCerdo()
    {
        Cerdo[] cerdos = FindObjectsByType<Cerdo>(FindObjectsSortMode.None);
        if (cerdos.Length == 0) return null;
        if (intento > 0 && disparos % 2 == 1) return cerdos[Random.Range(0, cerdos.Length)].transform;
        Cerdo cerca = cerdos[0];
        foreach (Cerdo c in cerdos) if (c.transform.position.x < cerca.transform.position.x) cerca = c;
        return cerca.transform;
    }

    // ^ Amarillo: turbo antes del cerdo. Negro: explota al llegar
    void Habilidad(Rigidbody2D actual)
    {
        if (actual == null || blanco == null) return;
        Pajaro p = actual.GetComponent<Pajaro>();
        if (p == null) return;
        float falta = blanco.position.x - actual.position.x;
        if (p.tipo == TipoPajaro.Amarillo && falta < 2.5f) p.UsarHabilidad();
        if (p.tipo == TipoPajaro.Negro && Vector2.Distance(actual.position, blanco.position) < 0.8f) p.UsarHabilidad();
    }

    // ^ Guarda el resultado y pasa al siguiente nivel
    void Anotar()
    {
        anotado = true;
        bool gano = Cerdo.Vivos == 0;
        NivelGenerado n = lote[indice];
        csv.AppendLine(metodos[indice] + "," + (indice + 1) + "," + (intento + 1) + "," + (gano ? 1 : 0) + "," + disparos + "," + n.pajaros.Length + "," + cerdosInicio + "," + Cerdo.Vivos + "," + Dificultad.Calcular(n).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
        int usado = intento;
        if (!gano && intento + 1 < intentosLote) intento++;
        else { indice++; intento = 0; }
        if (indice < lote.Count) { CargarNivel(); return; }

        if (lote.Count == 1)
        {
            // ~ un solo nivel: el resumen va directo y vuelve a ese nivel
            resumen = gano ? "<color=#9f9>Bot: ganó en el intento " + (usado + 1) + " usando " + disparos + " de " + n.pajaros.Length + " pájaros</color>"
                           : "<color=#f99>Bot: no pudo ganar en " + intentosLote + (intentosLote == 1 ? " intento" : " intentos") + " (quedaron " + Cerdo.Vivos + " de " + cerdosInicio + " cerdos)</color>";
            Progreso.generado = n;
        }
        else
        {
            string carpeta = Application.isEditor ? Path.Combine(Application.dataPath, "../Experimentos") : Application.persistentDataPath;
            Directory.CreateDirectory(carpeta);
            File.WriteAllText(Path.Combine(carpeta, "bot.csv"), csv.ToString());
            resumen = Resumir(csv.ToString());
            File.WriteAllText(Path.Combine(carpeta, "bot_resumen.txt"), resumen);
            Progreso.generado = null;
        }
        lote = null;
        Time.timeScale = 1f;
        SceneManager.LoadScene("Generador");
    }

    static string Resumir(string datos)
    {
        Dictionary<string, int[]> cuenta = new Dictionary<string, int[]>();
        foreach (string linea in datos.Split('\n'))
        {
            string[] c = linea.Trim().Split(',');
            if (c.Length < 9 || c[0] == "metodo") continue;
            if (!cuenta.ContainsKey(c[0])) cuenta[c[0]] = new int[4];
            int[] k = cuenta[c[0]];
            if (c[2] == "1") k[0]++;
            if (c[3] == "1") { k[2]++; k[3] += int.Parse(c[4]); if (c[2] == "1") k[1]++; }
        }
        StringBuilder s = new StringBuilder("BOT: ");
        foreach (var par in cuenta)
        {
            int[] k = par.Value;
            s.Append(par.Key + " (" + k[0] + " niveles): ganados al 1er intento " + (100f * k[1] / k[0]).ToString("0") + "%, ganables " + (100f * k[2] / k[0]).ToString("0") + "%, pájaros al ganar " + (k[2] == 0 ? 0 : (float)k[3] / k[2]).ToString("0.0") + ". ");
        }
        return s.ToString();
    }
}
