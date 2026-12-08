using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

// * Generador: la máquina propone niveles y la persona elige, cambia y juega
public class Generador : MonoBehaviour
{
    public PiezasNivel piezas;
    public TextAsset ejemplos;
    public Slider sliderDificultad;
    public TMP_Text textoObjetivo;
    public TMP_Text textoInfo;
    public RectTransform panelInfo;
    public TMP_Text textoIntentos, textoVelocidad;
    public GameObject panelAyuda;
    public GameObject panelBot;
    public GameObject panelGusto;
    public TMP_Text textoGusto;
    public TMP_Text textoAviso;
    public TMP_Text[] textosCandidatos;
    public GameObject panelEdicion;
    public GameObject ayudaPilas;           // ~ dibujo y pista cuando no hay pila elegida
    public TMP_Text textoSeleccion;
    public TMP_Text textoFijar;
    public TMP_Text textoPajaros;
    public Image[] iconosPajaros;
    public GameObject panelNombre;
    public TMP_InputField campoNombre;
    public Sprite[] spritesPajaros;
    public Color colorFija = new Color(0.55f, 0.8f, 1f);
    public Color colorSeleccion = new Color(1f, 0.85f, 0.4f);
    public Color colorHover = new Color(0.75f, 1f, 0.6f);   // ~ pieza bajo el mouse
    public Color colorOtras = new Color(0.62f, 0.62f, 0.62f); // ~ pilas no elegidas: se oscurecen para que la elegida resalte
    public Pista pistaInfo;                 // ~ globo del recuadro de arriba: explica la dificultad
    public int nivelesBot = 15;             // ~ niveles por método para el bot

    const int ESPACIO_MAX = 10;
    const int PESO_ME_GUSTA = 3;
    const float VEL_VISTA = 8f;
    const float VISTA_IZQ = 11f;            // ~ cuánto se puede ir a la izquierda del inicio
    const float VISTA_DER = 5f;             // ~ y a la derecha del nivel
    const int PASOS_FISICA = 150;
    const int REVISAR_CADA = 5;
    const int MAX_DESHACER = 20;

    Markov markov;
    Genetico genetico;
    System.Random azar = new System.Random();
    List<NivelGenerado> candidatos = new List<NivelGenerado>();
    List<bool> estables = new List<bool>();
    NivelGenerado actual;
    List<bool> fijas = new List<bool>();
    int seleccion = -1;
    int piso = -1;
    bool pajarosFijos = false;
    Nivel vista;
    List<List<GameObject>> piezasPila;
    string ultimaGeneracion = "";
    bool detalles, ultimoEstable;     // ~ detalles: tecla I (métricas)
    List<NivelGenerado> datos;
    List<NivelGenerado> ejemplosBase;
    List<NivelGenerado> gustan;
    float xCamara, bordeDerecho;
    int pilaArrastrada = -1;                // ~ pila que se arrastra con el mouse
    float xArrastre;
    List<Estado> historial = new List<Estado>(); // ~ para Deshacer
    Estado ultimo;                          // ~ el estado que se ve ahora
    NivelGenerado sugerencia;               // ~ lo que propuso "¿Qué cambio?"
    string sugeridoSobre;
    Transform piezaElegida;                 // ~ pieza elegida, que late
    Vector3 escalaElegida;
    SpriteRenderer[] hover;                 // ~ pieza resaltada bajo el mouse
    Color[] coloresHover;
    Scene prueba;                           // ~ escena aparte para probar la física
    readonly Collider2D[] debajo = new Collider2D[8];

    void Start()
    {
        Sonidos.Musica("musica_menu");

        Camera.main.orthographicSize = Mathf.Max(4.9f, 8.71f / Camera.main.aspect);
        xCamara = Camera.main.transform.position.x;

        // ^ Entrena con los ejemplos y lo guardado
        datos = new List<NivelGenerado>();
        foreach (string linea in ejemplos.text.Split('\n'))
        {
            string limpia = linea.Split('#')[0].Trim();
            if (limpia.Length > 0) datos.Add(NivelGenerado.Leer(limpia));
        }
        datos.AddRange(NivelesCreados.Leer());
        ejemplosBase = new List<NivelGenerado>(datos);
        gustan = Gustos.Leer(true);
        for (int k = 0; k < PESO_ME_GUSTA; k++) datos.AddRange(gustan);
        markov = new Markov(datos);
        genetico = new Genetico(markov, System.Environment.TickCount);
        genetico.noGustan = Gustos.Leer(false);
        genetico.AprenderGustos(gustan, genetico.noGustan, ejemplosBase); // ! los 👍 y 👎 ajustan los premios
        genetico.estable = Estable; // ! la física cuenta en el fitness

        CambiarObjetivo(sliderDificultad.value);
        if (Progreso.generado != null)
        {
            candidatos.Add(Progreso.generado);
            estables.Add(Estable(Progreso.generado));
            Elegir(0);
        }
        else Generar();
        if (Tirador.resumen != null) { Avisar(Tirador.resumen); Tirador.resumen = null; }
        TextosBot();
    }

    // ! Estos los llaman los botones desde su On Click() en el Inspector
    public void Ayuda()
    {
        panelAyuda.SetActive(!panelAyuda.activeSelf);
        panelAyuda.transform.SetAsLastSibling(); // ~ encima de todos los paneles
    }

    // ^ Ícono del bot: abre o cierra su menú
    public void MenuBot()
    {
        Sonidos.Efecto("clic");
        panelBot.SetActive(!panelBot.activeSelf);
    }

    // ^ Abre la escena para revisar los Me gusta y No me gusta
    public void VerMisGustos()
    {
        Sonidos.Efecto("clic");
        Progreso.generado = actual.Clonar(); // ~ al volver sigue el mismo nivel
        SceneManager.LoadScene("MisGustos");
    }

    public void CerrarGusto()
    {
        Sonidos.Efecto("clic");
        panelGusto.SetActive(false);
    }

    // ^ Explica en simple qué aprendió la máquina con el 👍 o el 👎
    void ExplicarGusto(bool gusto)
    {
        string texto = gusto
            ? "<b>¡Te gustó este nivel!</b>\n\nLa máquina aprende de lo que eliges:\n- La <b>cadena de Markov</b> lo guarda como ejemplo y propondrá pilas parecidas.\n- El <b>genético</b> premia más lo que tiene este nivel."
            : "<b>No te gustó este nivel</b>\n\nLa máquina lo anotó:\n- El <b>genético</b> evitará niveles parecidos.\n- Ya te propuso 3 niveles nuevos.";
        texto += "\n\n<b>Lo que ahora busca el genético:</b>";
        for (int k = 0; k < Genetico.NOMBRES_FORMA.Length; k++)
        {
            float f = genetico.Factor(k);
            string cuanto = f >= 1.3f ? "<color=#7f7>mucho más</color>" : f > 1.05f ? "<color=#7f7>más</color>" : f <= 0.7f ? "<color=#f88>mucho menos</color>" : f < 0.95f ? "<color=#f88>menos</color>" : "igual";
            texto += "\n   " + char.ToUpper(Genetico.NOMBRES_FORMA[k][0]) + Genetico.NOMBRES_FORMA[k].Substring(1) + ": " + cuanto;
        }
        texto += "\n\n<size=80%>Llevas " + gustan.Count + " Me gusta y " + genetico.noGustan.Count + " No me gusta.</size>";
        textoGusto.text = texto;
        panelGusto.SetActive(true);
    }

    // ^ Bot: prueba el nivel de la pantalla o un lote de 30 (Markov y genético)
    public void ProbarEsteNivel()
    {
        Sonidos.Efecto("clic");
        if (actual.pajaros.Length == 0) { Avisar("Agrega al menos un pájaro (panel de la izquierda)"); return; }
        Tirador.Empezar(new List<NivelGenerado> { actual.Clonar() }, new List<string> { "propio" });
    }

    public void CambiarIntentos()
    {
        Tirador.intentosLote = Tirador.intentosLote % 5 + 1; // ~ 1 a 5
        TextosBot();
    }

    public void CambiarVelocidad()
    {
        Tirador.velocidadLote = Tirador.velocidadLote >= 4 ? 1 : Tirador.velocidadLote * 2; // ~ x1, x2, x4
        TextosBot();
    }

    void TextosBot()
    {
        if (textoIntentos != null) textoIntentos.text = "Intentos: " + Tirador.intentosLote;
        if (textoVelocidad != null) textoVelocidad.text = "Velocidad: x" + Tirador.velocidadLote;
    }

    public void ProbarConBot()
    {
        Sonidos.Efecto("clic");
        List<NivelGenerado> lote = new List<NivelGenerado>();
        List<string> metodos = new List<string>();
        for (int i = 0; i < nivelesBot; i++)
        {
            NivelGenerado n = markov.Muestrear(azar);
            for (int k = 0; k < 50 && Dificultad.Errores(n) > 0; k++) n = markov.Muestrear(azar);
            lote.Add(n);
            metodos.Add("markov");
        }
        genetico.pajarosFijos = null;
        for (int i = 0; i < nivelesBot; i++)
        {
            lote.Add(genetico.Ejecutar(null, null, Mathf.Lerp(0.2f, 0.8f, (float)i / Mathf.Max(1, nivelesBot - 1)), 1)[0]);
            metodos.Add("genetico");
        }
        Tirador.Empezar(lote, metodos);
    }

    public void Generar()
    {
        Sonidos.Efecto("clic");
        var reloj = System.Diagnostics.Stopwatch.StartNew();
        bool hayFijas = fijas.Contains(true);
        genetico.pajarosFijos = pajarosFijos && actual.pajaros.Length > 0 ? actual.pajaros : null;
        candidatos = genetico.Ejecutar(actual, hayFijas ? fijas.ToArray() : null, sliderDificultad.value, 3);
        long msGenetico = reloj.ElapsedMilliseconds;
        estables.Clear();
        foreach (NivelGenerado c in candidatos) estables.Add(Estable(c));
        ultimaGeneracion = "Genético: " + genetico.generaciones + " generaciones en " + msGenetico + " ms, con " + genetico.pruebasFisica + " pruebas de física adentro (revisión final " + (reloj.ElapsedMilliseconds - msGenetico) + " ms)";
        if (!hayFijas) fijas.Clear();
        Elegir(0);
    }

    public void Elegir(int i)
    {
        if (i >= candidatos.Count) return;
        actual = candidatos[i].Clonar();
        while (fijas.Count < actual.pilas.Count) fijas.Add(false);
        if (fijas.Count > actual.pilas.Count) fijas.RemoveRange(actual.pilas.Count, fijas.Count - actual.pilas.Count);
        if (seleccion >= actual.pilas.Count) seleccion = -1;
        for (int k = 0; k < textosCandidatos.Length; k++)
        {
            textosCandidatos[k].text = k < candidatos.Count ? "Opción " + (k + 1) + "\n<size=75%>" + NombreDificultad(Dificultad.Calcular(candidatos[k])) + "</size>" : "";
            textosCandidatos[k].transform.parent.gameObject.SetActive(k < candidatos.Count); // ~ sin botones vacíos
        }
        Avisar("");
        if (ultimo == null || ultimo.nivel.ToString() != actual.ToString()) Recordar(); // ~ cambiar de opción también se deshace
        Mostrar(estables[i]);
        CentrarCamara();
    }

    // ^ Pone la cámara en el centro de la construcción
    void CentrarCamara()
    {
        Bounds caja = new Bounds(vista.transform.position, Vector3.zero);
        foreach (Renderer r in vista.GetComponentsInChildren<Renderer>()) caja.Encapsulate(r.bounds);
        Transform cam = Camera.main.transform;
        float ancho = Camera.main.orthographicSize * Camera.main.aspect;
        float maxX = Mathf.Max(xCamara, bordeDerecho + 1f - ancho) + VISTA_DER;
        cam.position = new Vector3(Mathf.Clamp(caja.center.x, xCamara - VISTA_IZQ, maxX), cam.position.y, cam.position.z);
    }

    public void CambiarObjetivo(float valor)
    {
        textoObjetivo.text = "Dificultad buscada: " + NombreDificultad(valor) + " (" + valor.ToString("0.00") + ")";
    }

    static string Contar(int n, string cosa) => n + " " + cosa + (n == 1 ? "" : "s");

    static string NombreDificultad(float d) => d < 0.35f ? "Fácil" : d < 0.65f ? "Media" : "Difícil";

    public void Jugar()
    {
        if (!TienePajaros()) return;
        Sonidos.Efecto("clic");
        Progreso.generado = actual.Clonar();
        Progreso.creado = -1;
        Progreso.nombreGenerado = "Nivel generado";
        Progreso.volverA = "Generador";
        SceneManager.LoadScene("SampleScene");
    }

    // ^ Guardar: pide un nombre y la cadena aprende del nivel
    public void Guardar()
    {
        if (!TienePajaros()) return;
        Sonidos.Efecto("clic");
        campoNombre.text = "Creación " + (NivelesCreados.Leer().Count + 1);
        panelNombre.SetActive(true);
        campoNombre.Select();
    }

    public void ConfirmarNombre()
    {
        Sonidos.Efecto("clic");
        actual.nombre = campoNombre.text.Replace("|", "").Replace("#", "").Trim(); // ! | y # separan partes en el archivo
        int n = NivelesCreados.Agregar(actual);
        markov.Agregar(actual);
        panelNombre.SetActive(false);
        Avisar("<color=#9f9>\"" + actual.nombre + "\" quedó en Niveles creados como C" + n + ". La cadena ahora aprende de " + markov.Ejemplos + " niveles</color>");
    }

    // ^ Me gusta: la cadena aprende de este nivel con más peso
    public void MeGusta()
    {
        Sonidos.Efecto("clic");
        Gustos.Agregar(true, actual);
        for (int k = 0; k < PESO_ME_GUSTA; k++) markov.Agregar(actual);
        gustan.Add(actual.Clonar());
        genetico.AprenderGustos(gustan, genetico.noGustan, ejemplosBase);
        ExplicarGusto(true);
    }

    // ^ No me gusta: el genético evita los parecidos
    public void NoMeGusta()
    {
        Sonidos.Efecto("clic");
        Gustos.Agregar(false, actual);
        genetico.noGustan.Add(actual.Clonar());
        genetico.AprenderGustos(gustan, genetico.noGustan, ejemplosBase);
        Generar();
        ExplicarGusto(false);
    }

    public void CancelarNombre()
    {
        Sonidos.Efecto("clic");
        panelNombre.SetActive(false);
    }

    bool TienePajaros()
    {
        if (actual.pajaros.Length > 0) return true;
        Avisar("Agrega al menos un pájaro (panel de la izquierda)");
        return false;
    }

    public void Volver()
    {
        Sonidos.Efecto("clic");
        Progreso.generado = null;
        SceneManager.LoadScene("Menu");
    }

    // ^ Edición de la pila seleccionada (botones del panel izquierdo)
    public void MoverIzquierda() => Mover(-1);
    public void MoverDerecha() => Mover(1);

    void Mover(int lado)
    {
        if (!HaySeleccion()) return;
        int i = seleccion, ultima = actual.pilas.Count - 1;
        int antes = i > 0 ? i : -1;
        int despues = i < ultima ? i + 1 : -1;
        int quita = lado < 0 ? antes : despues, pone = lado < 0 ? despues : antes;
        if (quita >= 0 && actual.espacios[quita] == 0) { Avisar("Ya está pegada a su vecina"); return; }
        if (pone >= 0 && actual.espacios[pone] >= ESPACIO_MAX) { Avisar("No se puede separar más"); return; }
        if (quita < 0 && pone < 0) return;
        if (quita >= 0) actual.espacios[quita]--;
        if (pone >= 0) actual.espacios[pone]++;
        if (actual.Ancho() > NivelGenerado.ANCHO_MAX)
        {
            if (quita >= 0) actual.espacios[quita]++;
            if (pone >= 0) actual.espacios[pone]--;
            Avisar("No se puede separar más: el nivel no cabría");
            return;
        }
        Cambio("");
    }

    public void AgregarCubo()
    {
        if (!HaySeleccion()) return;
        string cuerpo = Cuerpo(Elegida);
        char arriba = UltimaPieza(cuerpo, 'M');
        char material = NivelGenerado.EsCasita(arriba) ? char.ToLower(arriba) : NivelGenerado.EsCubo(arriba) ? arriba : 'm';
        CambiarPila(cuerpo + material + Cerdo(Elegida));
    }

    public void AgregarCasita()
    {
        if (!HaySeleccion()) return;
        string cuerpo = Cuerpo(Elegida);
        char arriba = UltimaPieza(cuerpo, 'm');
        if (cuerpo.Length > 0 && !NivelGenerado.EsCasita(arriba)) { Avisar("Una casita solo va en el suelo o sobre otra casita"); return; }
        char material = cuerpo.Length > 0 ? arriba : 'M';
        CambiarPila(cuerpo + material + Cerdo(Elegida));
    }

    public void QuitarArriba()
    {
        if (!HaySeleccion()) return;
        string pila = Elegida;
        if (piso >= 0 && piso < pila.Length) // ! saca la pieza elegida y lo de encima baja
        {
            int largo = 1 + (piso + 1 < pila.Length && (NivelGenerado.EsForma(pila[piso + 1]) || NivelGenerado.EsModificador(pila[piso + 1])) ? 1 : 0);
            string nueva = pila.Remove(piso, largo);
            if (Cuerpo(nueva).Length == 0) { Avisar("Para sacarla entera usa Borrar pila"); return; }
            if (!Markov.PilaValida(nueva)) { Avisar("Si se saca esa pieza, lo de encima queda mal apoyado (una casita solo va en el suelo o sobre otra casita)"); return; }
            piso = -1;
            CambiarPila(nueva);
            return;
        }
        string cuerpo = Cuerpo(pila), cerdo = Cerdo(pila);
        if (cerdo != "" && cuerpo.Length > 0) { CambiarPila(cuerpo); return; } // ~ con el cerdo elegido, saca el cerdo
        if (cuerpo.Length == 0 || (cuerpo.Length == 1 && cerdo == "")) { Avisar("Para sacarla entera usa Borrar pila"); return; }
        int quitar = NivelGenerado.EsSufijo(cuerpo[cuerpo.Length - 1]) ? 2 : 1;
        if (cuerpo.Length == quitar && cerdo == "") { Avisar("Para sacarla entera usa Borrar pila"); return; }
        CambiarPila(cuerpo.Substring(0, cuerpo.Length - quitar) + cerdo);
    }

    public void CambiarMaterial()
    {
        if (!HaySeleccion()) return;
        string elegida = Elegida;
        if (piso >= 0 && piso < elegida.Length) // ! solo la pieza elegida
        {
            int m = "mvpmMVPM".IndexOf(elegida[piso]);
            if (m < 0) { Avisar("La TNT no cambia de material"); return; }
            CambiarPila(elegida.Substring(0, piso) + "mvpmMVPM"[m + 1] + elegida.Substring(piso + 1));
            return;
        }
        const string ciclo = "mvpm", cicloCasita = "MVPM"; // ~ madera -> vidrio -> piedra
        char[] pila = actual.pilas[seleccion].ToCharArray();
        for (int k = 0; k < pila.Length; k++)
        {
            if (NivelGenerado.EsCubo(pila[k])) pila[k] = ciclo[ciclo.IndexOf(pila[k]) + 1];
            else if (NivelGenerado.EsCasita(pila[k])) pila[k] = cicloCasita[cicloCasita.IndexOf(pila[k]) + 1];
        }
        CambiarPila(new string(pila));
    }

    // ^ Cambia el cerdo de la casita o el de arriba
    public void CambiarCerdo()
    {
        if (!HaySeleccion()) return;
        string pila = Elegida;
        if (piso >= 0 && piso < pila.Length && NivelGenerado.EsCasita(pila[piso]))
        {
            bool hayMarca = piso + 1 < pila.Length && NivelGenerado.EsModificador(pila[piso + 1]);
            char marca = hayMarca ? pila[piso + 1] : ' ';
            string siguienteMarca = marca == ' ' ? "+" : marca == '+' ? "-" : "";
            CambiarPila(pila.Substring(0, piso + 1) + siguienteMarca + pila.Substring(piso + 1 + (hayMarca ? 1 : 0)));
            return;
        }
        string cerdo = Cerdo(pila);
        string siguiente = cerdo == "" ? "n" : cerdo == "n" ? "k" : cerdo == "k" ? "r" : ""; // ~ sin cerdo -> normal -> casco -> rey
        if (siguiente == "r" && string.Join("", actual.pilas).Contains("r")) siguiente = ""; // ! ya hay un rey en el nivel
        string cuerpo = Cuerpo(pila);
        if (cuerpo.Length == 0 && siguiente == "") siguiente = "n";
        CambiarPila(cuerpo + siguiente);
    }

    // ^ Cambia la forma del cubo elegido
    public void CambiarForma()
    {
        if (!HaySeleccion()) return;
        string pila = Elegida;
        if (piso < 0 || piso >= pila.Length || !NivelGenerado.EsCubo(pila[piso])) { Avisar("Elige un cubo de la pila para cambiarle la forma"); return; }
        const string ciclo = " =wotq^";
        bool tiene = piso + 1 < pila.Length && NivelGenerado.EsForma(pila[piso + 1]);
        int actualForma = tiene ? ciclo.IndexOf(pila[piso + 1]) : 0;
        string resto = pila.Substring(piso + 1 + (tiene ? 1 : 0));
        for (int k = 1; k < ciclo.Length; k++)
        {
            char f = ciclo[(actualForma + k) % ciclo.Length];
            string nueva = pila.Substring(0, piso + 1) + (f == ' ' ? "" : f.ToString()) + resto;
            if (Markov.PilaValida(nueva) && actual.Ancho() - NivelGenerado.AnchoPila(pila) + NivelGenerado.AnchoPila(nueva) <= NivelGenerado.ANCHO_MAX) { CambiarPila(nueva); return; }
        }
        Avisar("Esa pieza no puede cambiar de forma aquí");
    }

    public void Fijar()
    {
        if (!HaySeleccion()) return;
        fijas[seleccion] = !fijas[seleccion];
        for (int i = seleccion; i + 1 < actual.pilas.Count && NivelGenerado.Puente(actual.pilas[i]) != ""; i++) fijas[i + 1] = fijas[seleccion];
        for (int i = seleccion - 1; i >= 0 && NivelGenerado.Puente(actual.pilas[i]) != ""; i--) fijas[i] = fijas[seleccion];
        Cambio(fijas[seleccion] ? "Fijada: al generar, la máquina no la cambia" : "");
    }

    public void OtraPila()
    {
        if (!HaySeleccion()) return;
        string izq = seleccion > 0 ? actual.pilas[seleccion - 1] : Markov.INICIO;
        string der = seleccion < actual.pilas.Count - 1 ? actual.pilas[seleccion + 1] : Markov.FIN;
        CambiarPila(markov.Reemplazo(izq, der, Elegida, azar));
    }

    // ^ Puente hacia la pila de la derecha
    public void CambiarPuente()
    {
        if (!HaySeleccion()) return;
        if (seleccion + 1 >= actual.pilas.Count) { Avisar("El puente va hacia la pila de la derecha: elige otra pila"); return; }
        string[] ciclo = { "", "m", "mn", "v", "vn", "p", "pn" };
        string antes = actual.pilas[seleccion];
        int k = System.Array.IndexOf(ciclo, NivelGenerado.Puente(antes));
        actual.pilas[seleccion] = NivelGenerado.ConPuente(Elegida, ciclo[(k + 1) % ciclo.Length]);
        if (!actual.PuenteValido(seleccion))
        {
            actual.pilas[seleccion] = antes;
            Avisar(!NivelGenerado.TopePlano(Elegida) || !NivelGenerado.TopePlano(actual.pilas[seleccion + 1]) ? "El puente necesita las dos cimas planas (sin cerdo, bola ni TNT)"
                : "Para un puente, las dos pilas deben tener casi la misma altura y estar cerca");
            return;
        }
        Cambio("");
    }

    public void BorrarPila()
    {
        if (!HaySeleccion()) return;
        if (actual.pilas.Count <= 1) { Avisar("El nivel necesita al menos una pila"); return; }
        actual.pilas.RemoveAt(seleccion);
        actual.espacios.RemoveAt(seleccion);
        fijas.RemoveAt(seleccion);
        actual.espacios[0] = 0;
        seleccion = -1;
        Cambio("");
    }

    // ^ Pila nueva, propuesta por la cadena de Markov
    public void NuevaPila()
    {
        int donde = HaySeleccion(false) ? seleccion + 1 : actual.pilas.Count;
        string izq = donde > 0 ? actual.pilas[donde - 1] : Markov.INICIO;
        string der = donde < actual.pilas.Count ? actual.pilas[donde] : Markov.FIN;
        actual.pilas.Insert(donde, markov.Reemplazo(izq, der, null, azar));
        actual.espacios.Insert(donde, donde == 0 ? 0 : 1);
        fijas.Insert(donde, false);
        if (actual.Ancho() > NivelGenerado.ANCHO_MAX)
        {
            actual.pilas.RemoveAt(donde); actual.espacios.RemoveAt(donde); fijas.RemoveAt(donde);
            Avisar("No cabe otra pila: junta o borra alguna");
            return;
        }
        seleccion = donde;
        Cambio("");
    }

    // ^ Pájaros: la persona los elige (quedan fijos) o los deja a la máquina
    public void AgregarRojo() => AgregarPajaro('R');
    public void AgregarAmarillo() => AgregarPajaro('A');
    public void AgregarNegro() => AgregarPajaro('N');

    void AgregarPajaro(char tipo)
    {
        if (actual.pajaros.Length >= NivelGenerado.MAX_PAJAROS) { Avisar("Máximo " + NivelGenerado.MAX_PAJAROS + " pájaros"); return; }
        actual.pajaros += tipo;
        pajarosFijos = true;
        Cambio("");
    }

    public void QuitarPajaro(int i)
    {
        if (i >= actual.pajaros.Length) return;
        actual.pajaros = actual.pajaros.Remove(i, 1);
        pajarosFijos = true;
        Cambio("");
    }

    public void PajarosAuto()
    {
        pajarosFijos = !pajarosFijos;
        Cambio(pajarosFijos ? "Pájaros fijos: el genético no los cambia" : "La máquina elige los pájaros al generar");
    }

    bool HaySeleccion(bool avisar = true)
    {
        bool hay = actual != null && seleccion >= 0 && seleccion < actual.pilas.Count;
        if (!hay && avisar) Avisar("Primero haz clic en una pila");
        return hay;
    }

    static char UltimaPieza(string cuerpo, char siVacio)
    {
        for (int k = cuerpo.Length - 1; k >= 0; k--) if (!NivelGenerado.EsSufijo(cuerpo[k])) return cuerpo[k];
        return siVacio;
    }

    string Elegida => NivelGenerado.SinPuente(actual.pilas[seleccion]);

    static string Cerdo(string pila) => pila.Length > 0 && NivelGenerado.EsCerdo(pila[pila.Length - 1]) ? pila.Substring(pila.Length - 1) : "";
    static string Cuerpo(string pila) => pila.Substring(0, pila.Length - Cerdo(pila).Length);

    // ^ Cambia la pila elegida, solo si sigue las reglas y cabe
    void CambiarPila(string nueva)
    {
        string puente = NivelGenerado.Puente(actual.pilas[seleccion]);
        bool sinPuente = nueva.IndexOf(NivelGenerado.PUENTE) < 0 && puente != "" && !NivelGenerado.TopePlano(nueva); // ~ con cerdo o bola arriba ya no aguanta el puente
        if (nueva.IndexOf(NivelGenerado.PUENTE) < 0 && !sinPuente) nueva = NivelGenerado.ConPuente(nueva, puente);
        if (!Markov.PilaValida(nueva)) { Avisar(NivelGenerado.AltoPila(nueva) > NivelGenerado.ALTO_MAX ? "Muy alta: no cabe en la pantalla" : "Esa pila rompe las reglas de construcción"); return; }
        string antes = actual.pilas[seleccion];
        actual.pilas[seleccion] = nueva;
        if (actual.Ancho() > NivelGenerado.ANCHO_MAX) { actual.pilas[seleccion] = antes; Avisar("Muy ancha: no cabe"); return; }
        Cambio(sinPuente ? "Se quitó el puente: su cima ya no es plana" : "");
    }

    void Cambio(string aviso)
    {
        Sonidos.Efecto("clic");
        if (actual.QuitarPuentesRotos() > 0 && aviso == "") aviso = "Se quitó un puente: sus dos pilas ya no quedaban parejas";
        float antes = ultimo != null ? Dificultad.Calcular(ultimo.nivel) : 0, ahora = Dificultad.Calcular(actual);
        Recordar();
        if (aviso == "" && Mathf.Abs(ahora - antes) >= 0.005f) // ~ dificultad en vivo
            aviso = "Dificultad: pasa de " + NombreDificultad(antes) + " " + antes.ToString("0.00") + " a " + (ahora > antes ? "<color=#f99>" : "<color=#9f9>") + NombreDificultad(ahora) + " " + ahora.ToString("0.00") + "</color>";
        Avisar(aviso);
        Mostrar(Estable(actual));
    }

    // ^ A/D mueven la vista
    void MoverVista()
    {
        float dir = 0;
        bool libres = seleccion < 0;
        if (Keyboard.current.ctrlKey.isPressed) return; // ~ Ctrl+D duplica, no mueve
        if (Keyboard.current.aKey.isPressed || (libres && Keyboard.current.leftArrowKey.isPressed)) dir -= 1;
        if (Keyboard.current.dKey.isPressed || (libres && Keyboard.current.rightArrowKey.isPressed)) dir += 1;
        Transform cam = Camera.main.transform;
        float ancho = Camera.main.orthographicSize * Camera.main.aspect;
        float maxX = Mathf.Max(xCamara, bordeDerecho + 1f - ancho) + VISTA_DER;
        float x = Mathf.Clamp(cam.position.x + dir * VEL_VISTA * Time.deltaTime, xCamara - VISTA_IZQ, maxX);
        cam.position = new Vector3(x, cam.position.y, cam.position.z);
    }

    void Avisar(string texto)
    {
        if (textoAviso != null) textoAviso.text = texto;
    }

    void LateUpdate()
    {
        if (piezaElegida != null) piezaElegida.localScale = escalaElegida * (1 + 0.07f * Mathf.Abs(Mathf.Sin(Time.time * 5)));
        if (panelEdicion != null && panelEdicion.activeSelf && seleccion >= 0 && vista != null) AcercarPanel();
    }

    // ^ El panel de edición sigue a la pila elegida (a su derecha, o a su izquierda si no cabe)
    void AcercarPanel()
    {
        RectTransform panel = (RectTransform)panelEdicion.transform;
        float escala = panel.GetComponentInParent<Canvas>().scaleFactor;
        Vector2 tam = panel.rect.size * escala;
        float centro = vista.transform.TransformPoint(new Vector3(actual.Centros()[seleccion], 0, 0)).x;
        float medio = NivelGenerado.AnchoPila(actual.pilas[seleccion]) / 2 * vista.transform.localScale.x;
        float der = Camera.main.WorldToScreenPoint(new Vector3(centro + medio, 0, 0)).x;
        float izq = Camera.main.WorldToScreenPoint(new Vector3(centro - medio, 0, 0)).x;
        float minX = Screen.width * 0.255f, maxX = Screen.width * 0.75f - tam.x; // ~ entre las columnas de botones
        float x = der + 25 * escala;
        if (x > maxX) x = izq - 25 * escala - tam.x;
        panel.pivot = new Vector2(0, 1);
        panel.position = new Vector3(Mathf.Clamp(x, minX, maxX), Screen.height - 105 * escala, 0);
    }

    void Update()
    {
        if (panelNombre != null && panelNombre.activeSelf)
        {
            if (Keyboard.current.enterKey.wasPressedThisFrame) ConfirmarNombre();
            if (Keyboard.current.escapeKey.wasPressedThisFrame) CancelarNombre();
            return;
        }
        if (panelGusto != null && panelGusto.activeSelf)
        {
            if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame) CerrarGusto();
            return;
        }
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (panelBot.activeSelf) panelBot.SetActive(false);
            else if (panelAyuda.activeSelf) panelAyuda.SetActive(false);
            else Volver();
        }
        if (Keyboard.current.gKey.wasPressedThisFrame) Generar();
        if (Keyboard.current.jKey.wasPressedThisFrame) Jugar();
        if (Keyboard.current.digit1Key.wasPressedThisFrame) Elegir(0);
        if (Keyboard.current.digit2Key.wasPressedThisFrame) Elegir(1);
        if (Keyboard.current.digit3Key.wasPressedThisFrame) Elegir(2);
        if (seleccion >= 0 && Keyboard.current.leftArrowKey.wasPressedThisFrame) MoverIzquierda();
        if (seleccion >= 0 && Keyboard.current.rightArrowKey.wasPressedThisFrame) MoverDerecha();
        MoverVista();
        bool ctrl = Keyboard.current.ctrlKey.isPressed;
        if (ctrl && Keyboard.current.zKey.wasPressedThisFrame) Deshacer();
        if (ctrl && Keyboard.current.dKey.wasPressedThisFrame) DuplicarPila();
        if (Keyboard.current.fKey.wasPressedThisFrame) Fijar();
        if (Keyboard.current.sKey.wasPressedThisFrame) Sugerir();
        if (Keyboard.current.deleteKey.wasPressedThisFrame) BorrarPila();
        if (Keyboard.current.hKey.wasPressedThisFrame) Ayuda();
        if (Keyboard.current.iKey.wasPressedThisFrame) { detalles = !detalles; Mostrar(ultimoEstable); }
        // ! F9 y F12 solo en el editor: en la web el experimento congelaría el juego
        if (Application.isEditor && Keyboard.current.f9Key.wasPressedThisFrame) textoInfo.text = Experimento.Correr(markov, datos, Estable);
        if (Keyboard.current.f10Key.wasPressedThisFrame) ProbarConBot();
        if (Application.isEditor && Keyboard.current.f12Key.wasPressedThisFrame) ScreenCapture.CaptureScreenshot("Experimentos/captura_" + System.DateTime.Now.ToString("HHmmss") + ".png"); // ~ fotos para el informe

        Arrastrar();
        Resaltar();
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        Rueda();
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            int pila = PilaBajoMouse();
            pilaArrastrada = pila;
            xArrastre = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()).x;
            int pisoNuevo = pila >= 0 ? PisoBajoMouse(pila) : -1;
            if (pila == seleccion && pisoNuevo == piso) pila = -1;
            seleccion = pila;
            piso = pisoNuevo;
            Avisar("");
            Mostrar(Estable(actual));
        }
        else if (Mouse.current.rightButton.wasPressedThisFrame && PilaBajoMouse() >= 0)
        {
            seleccion = PilaBajoMouse();
            OtraPila();
        }
    }

    // ^ Arrastrar una pila a los lados la mueve de a un espacio
    void Arrastrar()
    {
        if (!Mouse.current.leftButton.isPressed) { pilaArrastrada = -1; return; }
        if (pilaArrastrada < 0) return;
        float paso = 0.3f * vista.transform.localScale.x; // ~ un espacio "_1"
        float dx = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()).x - xArrastre;
        if (Mathf.Abs(dx) < paso) return;
        if (seleccion != pilaArrastrada) { seleccion = pilaArrastrada; piso = -1; }
        Mover(dx > 0 ? 1 : -1);
        xArrastre += dx > 0 ? paso : -paso;
    }

    // ^ Índice en piezasPila de la pieza del texto en "piso" (-1 = el cerdo de arriba)
    static int PiezaDePiso(string texto, int piso)
    {
        if (piso < 0) piso = Cerdo(texto) != "" ? texto.Length - 1 : -1;
        if (piso < 0) return -1;
        int k = 0;
        for (int j = 0; j < texto.Length; j++)
        {
            char c = texto[j];
            if (NivelGenerado.EsForma(c)) continue;
            if (NivelGenerado.EsModificador(c)) { if (c == '+') k++; continue; } // ~ el cerdo con casco es una pieza aparte
            if (j == piso) return k;
            k++;
        }
        return -1;
    }

    // ^ Pieza bajo el mouse (-1 = el cerdo de arriba)
    int PisoBajoMouse(int i)
    {
        Vector2 mouse = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        float yMouse = (mouse.y - vista.transform.position.y) / vista.transform.localScale.y;
        string pila = NivelGenerado.SinPuente(actual.pilas[i]);
        float y = 0;
        for (int k = 0; k < pila.Length; k++)
        {
            float alto = NivelGenerado.AltoEn(pila, k);
            if (alto <= 0) continue;
            if (yMouse < y + alto) return k;
            y += alto + 0.0025f;
        }
        return -1;
    }

    int PilaBajoMouse()
    {
        if (actual == null) return -1;
        Vector2 mouse = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        float x = (mouse.x - vista.transform.position.x) / vista.transform.localScale.x;
        List<float> centros = actual.Centros();
        for (int i = 0; i < centros.Count; i++)
            if (Mathf.Abs(x - centros[i]) <= NivelGenerado.AnchoPila(actual.pilas[i]) / 2 + 0.1f) return i;
        return -1;
    }

    // ^ Dibuja el nivel actual (sin física)
    void Mostrar(bool estable)
    {
        ultimoEstable = estable;
        if (panelInfo != null) panelInfo.sizeDelta = new Vector2(panelInfo.sizeDelta.x, detalles ? 132 : 84);
        hover = null; // ~ las piezas viejas se borran
        if (vista != null) Destroy(vista.gameObject);
        vista = Constructor.Construir(actual, piezas, false, out piezasPila);
        bordeDerecho = vista.transform.position.x;
        foreach (Renderer r in vista.GetComponentsInChildren<Renderer>()) bordeDerecho = Mathf.Max(bordeDerecho, r.bounds.max.x);
        piezaElegida = null;
        for (int i = 0; i < piezasPila.Count; i++)
        {
            if (!fijas[i] && i != seleccion && seleccion < 0) continue;
            Color color = i == seleccion ? (fijas[i] ? Color.Lerp(colorSeleccion, colorFija, 0.5f) : Color.Lerp(Color.white, colorSeleccion, 0.6f))
                : fijas[i] ? colorFija : colorOtras;
            if (seleccion >= 0 && i != seleccion && fijas[i]) color *= colorOtras; // ~ las fijas también se oscurecen
            foreach (GameObject p in piezasPila[i])
                foreach (SpriteRenderer r in p.GetComponentsInChildren<SpriteRenderer>()) r.color = color;
        }
        int elegida = seleccion >= 0 ? PiezaDePiso(Elegida, piso) : -1; // ! la pieza elegida: color fuerte y late
        if (elegida >= 0 && elegida < piezasPila[seleccion].Count)
        {
            piezaElegida = piezasPila[seleccion][elegida].transform;
            escalaElegida = piezaElegida.localScale;
            foreach (SpriteRenderer r in piezaElegida.GetComponentsInChildren<SpriteRenderer>()) r.color = colorSeleccion;
        }

        List<string> rotas = new List<string>();
        Dificultad.Errores(actual, rotas);
        float dif = Dificultad.Calcular(actual);
        if (pistaInfo != null) pistaInfo.texto = (rotas.Count > 0 ? "<color=#f99><b>Reglas que faltan:</b></color>\n   - " + string.Join("\n   - ", rotas) + "\n\n" : "") + Dificultad.Explicar(actual);
        textoInfo.text =
            "<b>" + NombreDificultad(dif) + "</b> (" + dif.ToString("0.00") + "): " + Contar(actual.Cerdos(), "cerdo") + ", " + Contar(actual.pajaros.Length, "pájaro") + (actual.Puentes() > 0 ? ", " + Contar(actual.Puentes(), "puente") : "") +
            "\n" + (rotas.Count == 0 ? "<color=#9f9>Cumple las reglas</color>" : "<color=#f99>" + rotas[0] + (rotas.Count > 1 ? " (y " + (rotas.Count - 1) + " más)" : "") + "</color>") + ", " + (estable ? "<color=#9f9>física estable</color>" : "<color=#f99>se cae</color>") +
            (markov.EsCopia(actual) ? ", <color=#ff9>igual a un ejemplo</color>" : "") +
            (detalles ? "\n<size=70%><color=#ddd>Fidelidad " + markov.Estilo(actual).ToString("0.00") + "   Dureza " + Dificultad.Dureza(actual).ToString("0.00") + "   Orden " + Dificultad.Orden(actual).ToString("0.00") + "   Pilas nuevas " + Nuevas() + " de " + actual.pilas.Count +
            "\n" + ultimaGeneracion + "</color></size>" : "");

        if (panelEdicion != null) panelEdicion.SetActive(seleccion >= 0);
        if (ayudaPilas != null) ayudaPilas.SetActive(seleccion < 0);
        if (textoSeleccion != null) textoSeleccion.text = seleccion >= 0 ? "Pila " + (seleccion + 1) + Etiquetas() + ": " + DescribirPieza() : "";
        if (textoFijar != null && seleccion >= 0) textoFijar.text = fijas[seleccion] ? "Soltar" : "Fijar";
        if (textoPajaros != null) textoPajaros.text = pajarosFijos ? "Pájaros: los eliges tú (clic en uno lo quita)" : "Pájaros: aleatorios (los elige la máquina)";
        for (int k = 0; k < iconosPajaros.Length; k++)
        {
            iconosPajaros[k].gameObject.SetActive(k < actual.pajaros.Length);
            if (k >= actual.pajaros.Length) continue;
            iconosPajaros[k].sprite = spritesPajaros[Mathf.Max(0, "RAN".IndexOf(actual.pajaros[k]))];
        }
    }

    // ^ "(fijada, con puente)" junto al número de la pila
    string Etiquetas()
    {
        List<string> e = new List<string>();
        if (fijas[seleccion]) e.Add("fijada");
        if (NivelGenerado.Puente(actual.pilas[seleccion]) != "") e.Add("con puente");
        return e.Count == 0 ? "" : " (" + string.Join(", ", e) + ")";
    }

    static string NombreMaterial(char c) => "mM".IndexOf(c) >= 0 ? "madera" : "vV".IndexOf(c) >= 0 ? "vidrio" : "pP".IndexOf(c) >= 0 ? "piedra" : "";

    string DescribirPieza()
    {
        string pila = Elegida;
        if (piso < 0 || piso >= pila.Length) return Cerdo(pila) == "" ? "sin cerdo arriba" : "cerdo " + NombreCerdo(Cerdo(pila)) + " arriba";
        char c = pila[piso];
        string material = NombreMaterial(c);
        if (c == 'T') return "TNT";
        if (NivelGenerado.EsCubo(c)) return NombreForma(piso + 1 < pila.Length ? pila[piso + 1] : ' ') + " de " + material;
        char marca = piso + 1 < pila.Length ? pila[piso + 1] : ' ';
        return "casita de " + material + (marca == '+' ? " con cerdo con casco" : marca == '-' ? " vacía" : " con cerdo");
    }

    static string NombreForma(char f) => f == '=' ? "tabla" : f == 'w' ? "bloque ancho" : f == 'o' ? "bola" : f == 't' ? "triángulo" : f == 'q' ? "marco hueco" : f == '^' ? "triángulo hueco" : "cubo";

    static string NombreCerdo(string c) => c == "n" ? "normal" : c == "k" ? "con casco" : c == "r" ? "rey" : "ninguno";

    int Nuevas()
    {
        int c = 0;
        foreach (string p in actual.pilas) if (!markov.Conocida(p)) c++;
        return c;
    }

    // ^ Prueba de física: arma el nivel en una escena aparte y mira si se mueve
    public bool Estable(NivelGenerado n) => Estable(n, false);

    public bool Estable(NivelGenerado n, bool despiertas)
    {
        if (!prueba.IsValid() || !prueba.isLoaded)
            prueba = SceneManager.CreateScene("Prueba" + azar.Next(), new CreateSceneParameters(LocalPhysicsMode.Physics2D));
        Scene activa = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(prueba); // ! así todo nace en la escena de prueba
        Nivel nivel = Constructor.Construir(n, piezas, true, out _);
        foreach (MonoBehaviour m in nivel.GetComponentsInChildren<MonoBehaviour>())
            if (m is Cerdo || m is Bloque || m is TNT) DestroyImmediate(m); // ! solo física, sin la lógica del juego
        GameObject suelo = new GameObject("Suelo");
        suelo.AddComponent<BoxCollider2D>().size = new Vector2(40, 2);
        suelo.transform.position = new Vector3(6.5f, -4.78f, 0);
        SceneManager.SetActiveScene(activa);

        Rigidbody2D[] cuerpos = nivel.GetComponentsInChildren<Rigidbody2D>();
        Vector2[] antes = new Vector2[cuerpos.Length];
        float[] giroAntes = new float[cuerpos.Length];
        for (int i = 0; i < cuerpos.Length; i++)
        {
            antes[i] = cuerpos[i].transform.position;
            giroAntes[i] = cuerpos[i].transform.eulerAngles.z;
        }

        if (despiertas) foreach (Rigidbody2D c in cuerpos) c.WakeUp();
        Physics2D.SyncTransforms();
        PhysicsScene2D fisica = prueba.GetPhysicsScene2D();
        bool estable = true;
        for (int paso = 0; paso < PASOS_FISICA; paso++)
        {
            if (paso % REVISAR_CADA == 0)
            {
                bool todosDormidos = true;
                for (int i = 0; i < cuerpos.Length; i++)
                {
                    Rigidbody2D c = cuerpos[i];
                    if (c.IsSleeping() && !Apoyado(c, fisica)) c.WakeUp(); // ! lo que queda en el aire se cae, como en el Juego
                    if (!c.IsSleeping()) todosDormidos = false;
                    if (Vector2.Distance(antes[i], c.position) >= 0.15f || Mathf.Abs(Mathf.DeltaAngle(giroAntes[i], c.rotation)) >= 10f) estable = false;
                }
                if (!estable || todosDormidos) break;
            }
            fisica.Simulate(0.02f);
        }
        if (estable)
            for (int i = 0; i < cuerpos.Length; i++)
                if (Vector2.Distance(antes[i], cuerpos[i].position) >= 0.15f || Mathf.Abs(Mathf.DeltaAngle(giroAntes[i], cuerpos[i].rotation)) >= 10f) estable = false;
        foreach (GameObject g in prueba.GetRootGameObjects()) DestroyImmediate(g); // ! si no, la cámara alcanza a dibujarla
        return estable;
    }

    bool Apoyado(Rigidbody2D r, PhysicsScene2D fisica)
    {
        Collider2D propio = r.GetComponent<Collider2D>();
        if (propio == null) return true;
        Bounds b = propio.bounds;
        int cuantos = fisica.OverlapBox(new Vector2(b.center.x, b.min.y), new Vector2(b.size.x * 0.9f, 0.1f), 0f, debajo);
        for (int k = 0; k < cuantos; k++)
            if (debajo[k].attachedRigidbody != r && !debajo[k].isTrigger) return true;
        return false;
    }

    // ! Iniciativa mixta: la IA busca el cambio de UNA pila que más acerca el nivel a la dificultad buscada
    public void Sugerir()
    {
        Sonidos.Efecto("clic");
        if (sugerencia != null && sugeridoSobre == actual.ToString()) // ~ segunda vez: aplicarla
        {
            int pila = seleccion;
            actual = sugerencia;
            sugerencia = null;
            seleccion = pila;
            Cambio("");
            return;
        }
        float objetivo = sliderDificultad.value, ahora = Dificultad.Calcular(actual);
        List<(NivelGenerado nivel, int pila, string que, float dif)> opciones = new List<(NivelGenerado, int, string, float)>();
        for (int i = 0; i < actual.pilas.Count; i++)
        {
            if (fijas[i]) continue; // ~ respeta las fijadas
            foreach ((string nueva, string que) in Variantes(actual.pilas[i]))
            {
                NivelGenerado n = actual.Clonar();
                n.pilas[i] = nueva;
                n.QuitarPuentesRotos();
                if (!Markov.PilaValida(nueva) || n.Ancho() > NivelGenerado.ANCHO_MAX || Dificultad.Errores(n) > 0) continue;
                opciones.Add((n, i, que, Dificultad.Calcular(n)));
            }
        }
        opciones.Sort((a, b) => Mathf.Abs(a.dif - objetivo).CompareTo(Mathf.Abs(b.dif - objetivo)));
        foreach (var o in opciones)
        {
            if (Mathf.Abs(o.dif - objetivo) > Mathf.Abs(ahora - objetivo) - 0.01f) break; // ~ ninguna ayuda
            if (!Estable(o.nivel)) continue;
            sugerencia = o.nivel;
            sugeridoSobre = actual.ToString();
            seleccion = o.pila;
            piso = -1;
            Mostrar(ultimoEstable);
            Avisar("<color=#ff9>La IA sugiere:</color> pila " + (o.pila + 1) + ", " + o.que + ". Dificultad: " + NombreDificultad(ahora) + " " + ahora.ToString("0.00") + " a " + NombreDificultad(o.dif) + " " + o.dif.ToString("0.00") +
                "\n<size=80%>Presiona \"¿Qué cambio?\" (o S) otra vez para aplicarlo</size>");
            return;
        }
        sugerencia = null;
        Avisar(Mathf.Abs(ahora - objetivo) < 0.03f ? "<color=#9f9>Ya está en la dificultad buscada</color>" : "No encontré un cambio de una sola pila que ayude: prueba Generar");
    }

    // ^ Cambios simples de una pila: material, un bloque más o menos, el cerdo
    IEnumerable<(string, string)> Variantes(string original)
    {
        string pila = NivelGenerado.SinPuente(original), puente = NivelGenerado.Puente(original);
        string cuerpo = Cuerpo(pila), cerdo = Cerdo(pila);
        foreach (char m in "mvp")
        {
            char[] c = pila.ToCharArray();
            for (int k = 0; k < c.Length; k++)
            {
                if (NivelGenerado.EsCubo(c[k])) c[k] = m;
                else if (NivelGenerado.EsCasita(c[k])) c[k] = char.ToUpper(m);
            }
            string nueva = new string(c);
            if (nueva != pila) yield return (NivelGenerado.ConPuente(nueva, puente), "dejarla toda de " + NombreMaterial(m));
        }
        char arriba = UltimaPieza(cuerpo, 'M');
        char material = NivelGenerado.EsCasita(arriba) ? char.ToLower(arriba) : NivelGenerado.EsCubo(arriba) ? arriba : 'm';
        yield return (NivelGenerado.ConPuente(cuerpo + material + cerdo, puente), "ponerle un bloque de " + NombreMaterial(material) + " arriba");
        if (cuerpo.Length > 1)
        {
            int quitar = NivelGenerado.EsSufijo(cuerpo[cuerpo.Length - 1]) ? 2 : 1;
            if (cuerpo.Length > quitar) yield return (NivelGenerado.ConPuente(cuerpo.Substring(0, cuerpo.Length - quitar) + cerdo, puente), "sacarle la pieza de arriba");
        }
        bool hayRey = string.Join("", actual.pilas).Contains("r");
        foreach (string otro in new[] { "", "n", "k", "r" })
        {
            if (otro == cerdo || (otro == "" && cuerpo.Length == 0) || (otro == "r" && hayRey)) continue;
            yield return (otro == "" ? NivelGenerado.ConPuente(cuerpo, puente) : cuerpo + otro, otro == "" ? "quitarle el cerdo" : "ponerle un cerdo " + (otro == "n" ? "normal" : NombreCerdo(otro)) + " arriba"); // ~ con cerdo arriba no va puente
        }
    }

    // ^ Una foto del nivel para poder deshacer
    class Estado
    {
        public NivelGenerado nivel;
        public List<bool> fijas;
        public bool pajarosFijos;
    }

    Estado Foto() => new Estado { nivel = actual.Clonar(), fijas = new List<bool>(fijas), pajarosFijos = pajarosFijos };

    // ^ Guarda cómo estaba antes del cambio
    void Recordar()
    {
        if (ultimo != null) historial.Add(ultimo);
        if (historial.Count > MAX_DESHACER) historial.RemoveAt(0);
        ultimo = Foto();
    }

    public void Deshacer()
    {
        if (historial.Count == 0) { Avisar("No hay nada que deshacer"); return; }
        Sonidos.Efecto("clic");
        Estado e = historial[historial.Count - 1];
        historial.RemoveAt(historial.Count - 1);
        actual = e.nivel.Clonar();
        fijas = new List<bool>(e.fijas);
        pajarosFijos = e.pajarosFijos;
        ultimo = e;
        if (seleccion >= actual.pilas.Count) seleccion = -1;
        piso = -1;
        Avisar("Deshecho (quedan " + historial.Count + ")");
        Mostrar(Estable(actual));
    }

    // ^ Ctrl+D: copia la pila elegida a su derecha
    public void DuplicarPila()
    {
        if (!HaySeleccion()) return;
        int donde = seleccion + 1;
        actual.pilas.Insert(donde, Elegida);
        actual.espacios.Insert(donde, 1);
        fijas.Insert(donde, false);
        if (actual.Ancho() > NivelGenerado.ANCHO_MAX)
        {
            actual.pilas.RemoveAt(donde); actual.espacios.RemoveAt(donde); fijas.RemoveAt(donde);
            Avisar("No cabe otra pila: junta o borra alguna");
            return;
        }
        seleccion = donde;
        piso = -1;
        Cambio("Pila copiada");
    }

    // ^ Rueda sobre una pieza: material (con Shift, la forma)
    void Rueda()
    {
        if (Mouse.current.scroll.ReadValue().y == 0) return;
        int pila = PilaBajoMouse();
        if (pila < 0) return;
        seleccion = pila;
        piso = PisoBajoMouse(pila);
        if (Keyboard.current.shiftKey.isPressed) { CambiarForma(); return; }
        string p = Elegida;
        if (piso < 0 || piso >= p.Length) { CambiarCerdo(); return; }
        const string ciclo = "mvpmMVPM";
        int k = ciclo.IndexOf(p[piso]);
        if (k < 0) { Avisar("La TNT no cambia de material"); Mostrar(ultimoEstable); return; }
        CambiarPila(p.Substring(0, piso) + ciclo[k + 1] + p.Substring(piso + 1));
    }

    // ^ Resalta la pieza que está bajo el mouse
    void Resaltar()
    {
        SpriteRenderer[] nuevo = null;
        bool libre = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
        int pila = libre ? PilaBajoMouse() : -1;
        if (pila >= 0 && pila < piezasPila.Count)
        {
            Vector2 mouse = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            foreach (GameObject g in piezasPila[pila])
            {
                if (g == null) continue;
                Renderer r = g.GetComponentInChildren<Renderer>();
                if (r != null && r.bounds.Contains(new Vector3(mouse.x, mouse.y, r.bounds.center.z))) nuevo = g.GetComponentsInChildren<SpriteRenderer>();
            }
        }
        if (hover != null && nuevo != null && nuevo.Length > 0 && hover.Length > 0 && nuevo[0] == hover[0]) return;
        QuitarResalte();
        if (nuevo == null) return;
        hover = nuevo;
        coloresHover = new Color[nuevo.Length];
        for (int k = 0; k < nuevo.Length; k++)
        {
            coloresHover[k] = nuevo[k].color;
            nuevo[k].color = Color.Lerp(nuevo[k].color, colorHover, 0.55f);
        }
    }

    void QuitarResalte()
    {
        if (hover != null)
            for (int k = 0; k < hover.Length; k++)
                if (hover[k] != null) hover[k].color = coloresHover[k];
        hover = null;
    }
}
