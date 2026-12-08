using UnityEngine;

// * DatosMaterial: vida, puntos y astillas de cada material
[CreateAssetMenu(fileName = "Material", menuName = "Angry Birds/Material")]
public class DatosMaterial : ScriptableObject
{
    public TipoMaterial tipo;
    public float vida = 100f;
    public int puntos = 500;
    public Color colorPuntos = Color.white;
    public GameObject astillas;
}
