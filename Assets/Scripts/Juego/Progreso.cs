using System.Collections.Generic;
using System.IO;
using UnityEngine;

// * DatosProgreso: lo que se guarda en progreso.json
[System.Serializable]
public class DatosProgreso
{
    public int desbloqueados = 1;
    public int[] estrellas = new int[Progreso.TOTAL_NIVELES];
    public int[] records = new int[Progreso.TOTAL_NIVELES];
    public int[] estrellasCreados = new int[0];
    public int[] recordsCreados = new int[0];
}

// * Progreso: niveles desbloqueados, estrellas y récords
public static class Progreso
{
    public const int TOTAL_NIVELES = 10;
    public static int nivel = 1;
    public static NivelGenerado generado;
    public static string nombreGenerado = "Nivel generado";
    public static string volverA = "Generador";   // ~ escena a la que vuelve un nivel generado o creado
    public static int creado = -1;                // ~ -1 = no es un nivel creado

    static DatosProgreso datos;
    static string Ruta => Path.Combine(Application.persistentDataPath, "progreso.json");

    // ^ Lee el archivo la primera vez
    static DatosProgreso Datos
    {
        get
        {
            if (datos != null) return datos;
            try { datos = File.Exists(Ruta) ? JsonUtility.FromJson<DatosProgreso>(File.ReadAllText(Ruta)) : null; }
            catch (System.Exception) { datos = null; } // ! archivo dañado: se parte de cero
            if (datos != null && (datos.recordsCreados == null || datos.estrellasCreados == null || datos.recordsCreados.Length != datos.estrellasCreados.Length))
            {
                datos.recordsCreados = new int[0];
                datos.estrellasCreados = new int[0];
            }
            if (datos == null || datos.estrellas == null || datos.records == null || datos.estrellas.Length != TOTAL_NIVELES || datos.records.Length != TOTAL_NIVELES)
                datos = new DatosProgreso();
            return datos;
        }
    }

    public static int Desbloqueados => Datos.desbloqueados;
    public static int Estrellas(int n) => Datos.estrellas[n - 1];
    public static int Record(int n) => Datos.records[n - 1];
    public static int EstrellasCreado(int i) => i < Datos.estrellasCreados.Length ? Datos.estrellasCreados[i] : 0;
    public static int RecordCreado(int i) => i < Datos.recordsCreados.Length ? Datos.recordsCreados[i] : 0;

    public static bool RegistrarCreado(int i, int puntaje, int estrellas)
    {
        if (i >= Datos.recordsCreados.Length)
        {
            System.Array.Resize(ref Datos.recordsCreados, i + 1);
            System.Array.Resize(ref Datos.estrellasCreados, i + 1);
        }
        bool record = puntaje > Datos.recordsCreados[i];
        if (record) Datos.recordsCreados[i] = puntaje;
        if (estrellas > Datos.estrellasCreados[i]) Datos.estrellasCreados[i] = estrellas;
        Guardar();
        return record;
    }

    // ^ Al borrar un nivel creado, sus estrellas y récord se van con él
    public static void BorrarCreado(int i)
    {
        if (i >= Datos.recordsCreados.Length) return;
        List<int> records = new List<int>(Datos.recordsCreados), estrellas = new List<int>(Datos.estrellasCreados);
        records.RemoveAt(i);
        estrellas.RemoveAt(i);
        Datos.recordsCreados = records.ToArray();
        Datos.estrellasCreados = estrellas.ToArray();
        Guardar();
    }

    // ^ Guarda un nivel ganado. Devuelve true si es récord
    public static bool RegistrarVictoria(int n, int puntaje, int estrellas)
    {
        bool record = puntaje > Record(n);
        if (record) Datos.records[n - 1] = puntaje;
        if (estrellas > Estrellas(n)) Datos.estrellas[n - 1] = estrellas;
        if (n == Desbloqueados && n < TOTAL_NIVELES) Datos.desbloqueados = n + 1;
        Guardar();
        return record;
    }

    // ! Solo para probar: tecla U
    public static void DesbloquearTodo()
    {
        Datos.desbloqueados = TOTAL_NIVELES;
        Guardar();
    }

    static void Guardar() => File.WriteAllText(Ruta, JsonUtility.ToJson(Datos, true));
}
