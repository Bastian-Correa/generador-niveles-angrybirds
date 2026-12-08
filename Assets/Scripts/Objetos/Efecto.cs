using UnityEngine;

// * Efecto: humo, explosión y puntos
public class Efecto : MonoBehaviour
{
    // ! Lo llama el Animation Event al final del clip
    public void Borrar()
    {
        Destroy(gameObject);
    }
}
