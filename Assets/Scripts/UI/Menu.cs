using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// * Menu: la portada
public class Menu : MonoBehaviour
{
    void Start()
    {
        Sonidos.Musica("musica_menu");
    }

    void Update()
    {
        if (Keyboard.current.enterKey.wasPressedThisFrame) Jugar();
    }

    public void Jugar()
    {
        Sonidos.Efecto("clic");
        SceneManager.LoadScene("Niveles");
    }

    public void Generador()
    {
        Sonidos.Efecto("clic");
        SceneManager.LoadScene("Generador");
    }
}
