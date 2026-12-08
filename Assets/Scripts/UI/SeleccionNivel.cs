using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

// * SeleccionNivel: página 0 = los 10 niveles; las siguientes = niveles creados
public class SeleccionNivel : MonoBehaviour
{
    public GameObject caja;               // ~ prefab con hijos "Numero" y "Estrellas"
    public Transform grilla;
    public Sprite cajaNivel, cajaBloqueada;
    public Sprite[] estrellasChicas;
    public TMP_Text textoTotal;
    public TMP_Text titulo;
    public GameObject flechaDerecha, flechaIzquierda;
    public GameObject botonBorrar;
    public TMP_Text textoBotonBorrar;
    public GameObject panelBorrar;
    public TMP_Text textoPregunta;
    public Color colorBorrar = new Color(1f, 0.6f, 0.6f);

    const int POR_PAGINA = 10;
    static int pagina = 0;                // ~ static: recuerda la página
    List<NivelGenerado> creados;
    bool modoBorrar;
    int aBorrar = -1;

    int Paginas => 1 + Mathf.Max(1, Mathf.CeilToInt(creados.Count / (float)POR_PAGINA));

    void Start()
    {
        Sonidos.Musica("musica_menu"); // ~ no se reinicia si ya venía sonando desde la portada
        creados = NivelesCreados.Leer();
        pagina = Mathf.Clamp(pagina, 0, Paginas - 1);
        Mostrar();
    }

    void Mostrar()
    {
        foreach (Transform hijo in grilla) Destroy(hijo.gameObject);
        flechaIzquierda.SetActive(pagina > 0);
        flechaDerecha.SetActive(pagina < Paginas - 1);
        if (creados.Count == 0) modoBorrar = false;
        botonBorrar.SetActive(pagina > 0 && creados.Count > 0);
        textoBotonBorrar.text = modoBorrar ? "Listo" : "Borrar niveles";

        if (pagina == 0)
        {
            titulo.text = "Niveles";
            int total = 0;
            for (int n = 1; n <= Progreso.TOTAL_NIVELES; n++)
            {
                CrearCaja(n);
                total += Progreso.Estrellas(n);
            }
            textoTotal.text = "Estrellas: " + total + " / " + Progreso.TOTAL_NIVELES * 3;
            return;
        }

        titulo.text = "Niveles creados";
        int desde = (pagina - 1) * POR_PAGINA;
        for (int i = desde; i < Mathf.Min(creados.Count, desde + POR_PAGINA); i++) CrearCajaCreado(i);
        if (modoBorrar) { textoTotal.text = "Toca el nivel que quieres borrar"; return; }
        textoTotal.text = creados.Count == 0 ? "Aún no hay niveles creados: hazlos en el Generador de niveles y aprieta Guardar"
                                             : "Niveles creados: " + creados.Count + "   Estrellas: " + TotalCreados() + " / " + creados.Count * 3;
    }

    int TotalCreados()
    {
        int total = 0;
        for (int i = 0; i < creados.Count; i++) total += Progreso.EstrellasCreado(i);
        return total;
    }

    void CrearCaja(int n)
    {
        GameObject nueva = Instantiate(caja, grilla);
        bool bloqueado = n > Progreso.Desbloqueados;
        int estrellas = Progreso.Estrellas(n);

        nueva.GetComponent<Image>().sprite = bloqueado ? cajaBloqueada : cajaNivel;
        nueva.transform.Find("Numero").GetComponent<TMP_Text>().text = bloqueado ? "" : n.ToString();

        Image imagen = nueva.transform.Find("Estrellas").GetComponent<Image>();
        imagen.enabled = !bloqueado && estrellas > 0;
        if (estrellas > 0) imagen.sprite = estrellasChicas[estrellas - 1];

        Button boton = nueva.GetComponent<Button>();
        boton.interactable = !bloqueado;
        boton.onClick.AddListener(() => Jugar(n));
    }

    void CrearCajaCreado(int i)
    {
        GameObject nueva = Instantiate(caja, grilla);
        nueva.GetComponent<Image>().sprite = cajaNivel;
        nueva.transform.Find("Numero").GetComponent<TMP_Text>().text = "C" + (i + 1);
        int estrellas = Progreso.EstrellasCreado(i);
        Image imagen = nueva.transform.Find("Estrellas").GetComponent<Image>();
        imagen.enabled = estrellas > 0;
        if (estrellas > 0) imagen.sprite = estrellasChicas[estrellas - 1];
        if (modoBorrar) nueva.GetComponent<Image>().color = colorBorrar; // ~ rojizo: al tocarlo se borra
        nueva.GetComponent<Button>().onClick.AddListener(() => { if (modoBorrar) PreguntarBorrar(i); else JugarCreado(i); });
    }

    void Update()
    {
        if (panelBorrar.activeSelf)
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame) CancelarBorrar();
            return;
        }
        if (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.backspaceKey.wasPressedThisFrame) Atras();
        if (Keyboard.current.rightArrowKey.wasPressedThisFrame && pagina < Paginas - 1) PaginaSiguiente();
        if (Keyboard.current.leftArrowKey.wasPressedThisFrame && pagina > 0) PaginaAnterior();
        if (Application.isEditor && Keyboard.current.uKey.wasPressedThisFrame) // ! solo en el editor
        {
            Progreso.DesbloquearTodo();
            Mostrar();
        }
    }

    void Jugar(int n)
    {
        Sonidos.Efecto("clic");
        Progreso.nivel = n;
        Progreso.generado = null;
        Progreso.creado = -1;
        SceneManager.LoadScene("SampleScene");
    }

    void JugarCreado(int i)
    {
        Sonidos.Efecto("clic");
        Progreso.generado = creados[i];
        Progreso.creado = i;
        Progreso.nombreGenerado = creados[i].nombre.Length > 0 ? creados[i].nombre : "Creación C" + (i + 1); // ~ el nombre que le puso la persona
        Progreso.volverA = "Niveles";
        SceneManager.LoadScene("SampleScene");
    }

    // ! Estos los llaman los botones desde su On Click() en el Inspector
    public void PaginaSiguiente()
    {
        Sonidos.Efecto("clic");
        pagina++;
        Mostrar();
    }

    public void PaginaAnterior()
    {
        Sonidos.Efecto("clic");
        pagina--;
        Mostrar();
    }

    // ^ Borrar niveles creados: activa el modo y pide confirmar cada uno
    public void ModoBorrar()
    {
        Sonidos.Efecto("clic");
        modoBorrar = !modoBorrar;
        Mostrar();
    }

    void PreguntarBorrar(int i)
    {
        Sonidos.Efecto("clic");
        aBorrar = i;
        string nombre = creados[i].nombre.Length > 0 ? " \"" + creados[i].nombre + "\"" : "";
        textoPregunta.text = "¿Borrar el nivel C" + (i + 1) + nombre + "?\n<size=75%>No se puede deshacer. La máquina también deja de aprender de él.</size>";
        panelBorrar.SetActive(true);
    }

    public void ConfirmarBorrar()
    {
        Sonidos.Efecto("clic");
        NivelesCreados.Borrar(aBorrar);
        Progreso.BorrarCreado(aBorrar);
        creados = NivelesCreados.Leer();
        pagina = Mathf.Clamp(pagina, 0, Paginas - 1);
        panelBorrar.SetActive(false);
        Mostrar();
    }

    public void CancelarBorrar()
    {
        Sonidos.Efecto("clic");
        panelBorrar.SetActive(false);
    }

    public void Atras()
    {
        Sonidos.Efecto("clic");
        pagina = 0;
        SceneManager.LoadScene("Menu");
    }
}
