using UnityEngine;

// * DatosPajaro: daño de cada pájaro contra cada material
[CreateAssetMenu(fileName = "Pajaro", menuName = "Angry Birds/Pájaro")]
public class DatosPajaro : ScriptableObject
{
    public float contraVidrio = 1f;
    public float contraMadera = 1f;
    public float contraPiedra = 1f;
    public Color color = Color.white;

    [Header("Explosión (solo el negro)")]
    public float radioExplosion = 2.2f;
    public float fuerzaExplosion = 12.5f;
    public float mecha = 1.5f;            // ~ segundos desde el primer choque

    public float Multiplicador(TipoMaterial material)
    {
        if (material == TipoMaterial.Vidrio) return contraVidrio;
        return material == TipoMaterial.Madera ? contraMadera : contraPiedra;
    }
}
