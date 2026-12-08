using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// * MisGustos: revisa los niveles con Me gusta y No me gusta (borrar, cambiar de lista o editar)
public class MisGustos : MonoBehaviour
{
    public PiezasNivel piezas;
    public TMP_Text textoContador;
    public TMP_Text textoCambiar;
    public Image pestanaGusta, pestanaNoGusta;
    public GameObject botonesNivel;
    public GameObject botonAnterior, botonSiguiente;
    public GameObject panelBorrar;
    public Color colorApagada = new Color(0.55f, 0.55f, 0.55f);

    static bool verGustan = true;          // ~ static: recuerda la pestaña
    List<NivelGenerado> lista;
    int indice;
    Nivel vista;

    void Start()
    {
        Sonidos.Musica("musica_menu");
        Camera.main.orthographicSize = Mathf.Max(4.9f, 8.71f / Camera.main.aspect);
        Cargar();
    }

    void Cargar()
    {
        lista = Gustos.Leer(verGustan);
        indice = Mathf.Clamp(indice, 0, Mathf.Max(0, lista.Count - 1));
        Mostrar();
    }

    void Mostrar()
    {
        if (vista != null) Destroy(vista.gameObject);
        pestanaGusta.color = verGustan ? Color.white : colorApagada;
        pestanaNoGusta.color = verGustan ? colorApagada : Color.white;
        bool hay = lista.Count > 0;
        botonesNivel.SetActive(hay);
        botonAnterior.SetActive(hay && indice > 0);
        botonSiguiente.SetActive(hay && indice < lista.Count - 1);
        if (!hay)
        {
            textoContador.text = verGustan ? "Aún no le das Me gusta a ningún nivel" : "Aún no le das No me gusta a ningún nivel";
            return;
        }
        textoContador.text = (verGustan ? "Me gusta: " : "No me gusta: ") + "nivel " + (indice + 1) + " de " + lista.Count;
        textoCambiar.text = verGustan ? "Pasar a No me gusta" : "Pasar a Me gusta";
        vista = Constructor.Construir(lista[indice], piezas, false, out _);
        // ~ centra la cámara en el nivel
        Bounds caja = new Bounds(vista.transform.position, Vector3.zero);
        foreach (Renderer r in vista.GetComponentsInChildren<Renderer>()) caja.Encapsulate(r.bounds);
        Transform cam = Camera.main.transform;
        cam.position = new Vector3(caja.center.x, cam.position.y, cam.position.z);
    }

    // ! Estos los llaman los botones desde su On Click() en el Inspector
    public void VerGustan() => Pestana(true);
    public void VerNoGustan() => Pestana(false);

    void Pestana(bool gustan)
    {
        Sonidos.Efecto("clic");
        verGustan = gustan;
        indice = 0;
        Cargar();
    }

    public void Anterior()
    {
        if (indice <= 0) return;
        Sonidos.Efecto("clic");
        indice--;
        Mostrar();
    }

    public void Siguiente()
    {
        if (indice >= lista.Count - 1) return;
        Sonidos.Efecto("clic");
        indice++;
        Mostrar();
    }

    public void PreguntarBorrar()
    {
        Sonidos.Efecto("clic");
        panelBorrar.SetActive(true);
    }

    public void Borrar()
    {
        Sonidos.Efecto("clic");
        Gustos.Borrar(verGustan, indice);
        panelBorrar.SetActive(false);
        Cargar();
    }

    public void CancelarBorrar()
    {
        Sonidos.Efecto("clic");
        panelBorrar.SetActive(false);
    }

    // ^ Lo mueve a la otra lista
    public void Cambiar()
    {
        Sonidos.Efecto("clic");
        NivelGenerado n = lista[indice];
        Gustos.Borrar(verGustan, indice);
        Gustos.Agregar(!verGustan, n);
        Cargar();
    }

    // ^ Lo abre en el generador para arreglarlo (después se marca de nuevo con Me gusta)
    public void Editar()
    {
        Sonidos.Efecto("clic");
        Progreso.generado = lista[indice].Clonar();
        Progreso.creado = -1;
        SceneManager.LoadScene("Generador");
    }

    public void Volver()
    {
        Sonidos.Efecto("clic");
        SceneManager.LoadScene("Generador");
    }

    void Update()
    {
        if (panelBorrar.activeSelf)
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame) CancelarBorrar();
            return;
        }
        if (Keyboard.current.escapeKey.wasPressedThisFrame) Volver();
        if (Keyboard.current.leftArrowKey.wasPressedThisFrame) Anterior();
        if (Keyboard.current.rightArrowKey.wasPressedThisFrame) Siguiente();
    }
}
