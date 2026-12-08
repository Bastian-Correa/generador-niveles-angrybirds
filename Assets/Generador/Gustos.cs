using System.Collections.Generic;
using System.IO;
using UnityEngine;

// * Gustos: niveles marcados con Me gusta / No me gusta
public static class Gustos
{
    static string Ruta(bool gusta) => Path.Combine(Application.persistentDataPath, gusta ? "me_gusta.txt" : "no_me_gusta.txt");

    public static List<NivelGenerado> Leer(bool gusta)
    {
        List<NivelGenerado> lista = new List<NivelGenerado>();
        if (!File.Exists(Ruta(gusta))) return lista;
        foreach (string linea in File.ReadAllLines(Ruta(gusta)))
            if (linea.Trim().Length > 0) lista.Add(NivelGenerado.Leer(linea.Trim()));
        return lista;
    }

    public static void Agregar(bool gusta, NivelGenerado n) => File.AppendAllText(Ruta(gusta), n + "\n");

    // ^ Borra el nivel i de la lista (contando solo las líneas con nivel)
    public static void Borrar(bool gusta, int i)
    {
        if (!File.Exists(Ruta(gusta))) return;
        List<string> lineas = new List<string>(File.ReadAllLines(Ruta(gusta)));
        int k = -1;
        for (int j = 0; j < lineas.Count; j++)
        {
            if (lineas[j].Trim().Length == 0) continue;
            if (++k == i) { lineas.RemoveAt(j); break; }
        }
        File.WriteAllLines(Ruta(gusta), lineas);
    }
}
