using System.Collections.Generic;
using System.IO;
using UnityEngine;

// * NivelesCreados: niveles guardados en el generador
public static class NivelesCreados
{
    public static string Ruta => Path.Combine(Application.persistentDataPath, "niveles_guardados.txt");

    public static List<NivelGenerado> Leer()
    {
        List<NivelGenerado> lista = new List<NivelGenerado>();
        if (!File.Exists(Ruta)) return lista;
        foreach (string linea in File.ReadAllLines(Ruta))
        {
            string limpia = linea.Split('#')[0].Trim();
            if (limpia.Length > 0) lista.Add(NivelGenerado.Leer(limpia));
        }
        return lista;
    }

    public static int Agregar(NivelGenerado n)
    {
        File.AppendAllText(Ruta, n + "\n");
        return Leer().Count;
    }

    // ^ Borra el nivel i (contando solo las líneas con nivel)
    public static void Borrar(int i)
    {
        if (!File.Exists(Ruta)) return;
        List<string> lineas = new List<string>(File.ReadAllLines(Ruta));
        int k = -1;
        for (int j = 0; j < lineas.Count; j++)
        {
            if (lineas[j].Split('#')[0].Trim().Length == 0) continue;
            if (++k == i) { lineas.RemoveAt(j); break; }
        }
        File.WriteAllLines(Ruta, lineas);
    }
}
