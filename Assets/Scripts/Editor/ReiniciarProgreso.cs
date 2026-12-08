using System.IO;
using UnityEngine;
using UnityEditor;

// ! Solo para probar: borra el progreso
public static class ReiniciarProgreso
{
    [MenuItem("Herramientas/Reiniciar progreso")]
    static void Reiniciar()
    {
        string ruta = Path.Combine(Application.persistentDataPath, "progreso.json");
        if (File.Exists(ruta)) File.Delete(ruta);
    }
}
