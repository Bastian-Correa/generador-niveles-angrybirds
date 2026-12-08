using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

// * Pista: al pasar el mouse por un botón muestra un globo con su ayuda
public class Pista : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [TextArea] public string texto;
    public RectTransform globo;             // ~ globo compartido del Canvas (con un TMP_Text hijo)
    static Pista activa;                    // ~ el botón que muestra el globo ahora

    public void OnPointerEnter(PointerEventData e)
    {
        if (globo == null || texto == "") return;
        globo.GetComponentInChildren<TMP_Text>().text = texto;
        globo.gameObject.SetActive(true);
        activa = this;
        globo.SetAsLastSibling(); // ~ encima de todo
        RectTransform boton = (RectTransform)transform;
        Vector3[] esquinas = new Vector3[4];
        boton.GetWorldCorners(esquinas);
        float arriba = esquinas[1].y, centro = (esquinas[0].x + esquinas[2].x) / 2;
        bool cabeArriba = arriba + 90 < Screen.height;
        globo.pivot = new Vector2(Mathf.Clamp01(centro / Screen.width), cabeArriba ? 0 : 1); // ~ no se sale por los lados
        globo.position = new Vector3(centro, cabeArriba ? arriba + 8 : esquinas[0].y - 8, 0);
    }

    public void OnPointerExit(PointerEventData e)
    {
        if (activa != this) return;
        if (globo != null) globo.gameObject.SetActive(false);
        activa = null;
    }

    // ! a veces Unity no avisa la salida (al hacer clic): se revisa a mano
    void Update()
    {
        if (activa == this && !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, Mouse.current.position.ReadValue())) OnPointerExit(null);
    }

    void OnDisable() => OnPointerExit(null); // ~ si el botón se oculta, el globo también
}
