using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// * Experimento (F9): Markov sola contra Markov + genético, deja CSV para el informe
public static class Experimento
{
    public static string Correr(Markov markov, List<NivelGenerado> ejemplos, System.Func<NivelGenerado, bool, bool> estable)
    {
        string carpeta = Application.isEditor ? Path.Combine(Application.dataPath, "../Experimentos") : Application.persistentDataPath; // ~ en el editor queda junto al proyecto
        Directory.CreateDirectory(carpeta);
        System.Random azar = new System.Random(1234);
        StringBuilder resumen = new StringBuilder();

        // ^ 1) Ejemplos
        StringBuilder csvEjemplos = new StringBuilder("nivel,dificultad,costo,capacidad,cerdos,ancho,estable,estable_despierto,dureza,orden\n");
        for (int i = 0; i < ejemplos.Count; i++)
        {
            NivelGenerado n = ejemplos[i];
            csvEjemplos.AppendLine((i + 1) + "," + F(Dificultad.Calcular(n)) + "," + F(Dificultad.Costo(n)) + "," + F(Dificultad.Capacidad(n)) + "," + n.Cerdos() + "," + F(n.Ancho()) + "," + (estable(n, false) ? 1 : 0) + "," + (estable(n, true) ? 1 : 0) + "," + F(Dificultad.Dureza(n)) + "," + F(Dificultad.Orden(n)));
        }
        File.WriteAllText(Path.Combine(carpeta, "ejemplos.csv"), csvEjemplos.ToString());

        // ^ 2) Markov sola: 500 niveles
        StringBuilder csvMuestras = new StringBuilder("metodo,dificultad,errores,estilo,copia,estable,estable_despierto,ms,dureza,orden\n");
        int validos = 0, copias = 0, establesM = 0, probados = 0, pilas = 0, nuevas = 0, puentes = 0;
        HashSet<string> distintas = new HashSet<string>();
        float sumaError = 0;
        var reloj = new System.Diagnostics.Stopwatch();
        for (int i = 0; i < 500; i++)
        {
            reloj.Restart();
            NivelGenerado n = markov.Muestrear(azar);
            float ms = (float)reloj.Elapsed.TotalMilliseconds;
            int e = Dificultad.Errores(n);
            bool est = i < 100 && estable(n, false); // ~ la física solo en 100
            bool desp = i < 100 && estable(n, true);
            if (i < 100) { probados++; if (est) establesM++; }
            if (e == 0) validos++;
            if (markov.EsCopia(n)) copias++;
            Contar(markov, n, distintas, ref pilas, ref nuevas);
            puentes += n.Puentes();
            sumaError += Mathf.Abs(Dificultad.Calcular(n) - 0.5f);
            csvMuestras.AppendLine("markov," + F(Dificultad.Calcular(n)) + "," + e + "," + F(markov.Estilo(n)) + "," + (markov.EsCopia(n) ? 1 : 0) + "," + (i < 100 ? (est ? "1" : "0") : "") + "," + (i < 100 ? (desp ? "1" : "0") : "") + "," + F(ms) + "," + F(Dificultad.Dureza(n)) + "," + F(Dificultad.Orden(n)));
        }
        resumen.AppendLine("MARKOV SOLA (500): válidos " + P(validos, 500) + ", copias " + P(copias, 500) + ", estables " + P(establesM, probados) + ", |D-0,5| medio " + F(sumaError / 500) +
            ", pilas nuevas " + P(nuevas, pilas) + ", pilas distintas " + distintas.Count + " (ejemplos: " + markov.PilasDistintas + "), puentes por nivel " + F(puentes / 500f));

        // ^ 3) Markov + genético: 30 corridas
        Genetico genetico = new Genetico(markov, 99);
        List<float[]> mejores = new List<float[]>(), promedios = new List<float[]>();
        validos = 0; copias = 0; int establesG = 0; sumaError = 0; pilas = 0; nuevas = 0; puentes = 0;
        distintas.Clear();
        float sumaMs = 0, sumaDiversidad = 0;
        for (int i = 0; i < 30; i++)
        {
            reloj.Restart();
            List<NivelGenerado> c = genetico.Ejecutar(null, null, 0.5f, 3);
            float ms = (float)reloj.Elapsed.TotalMilliseconds;
            sumaMs += ms;
            mejores.Add(genetico.mejorPorGeneracion.ToArray());
            promedios.Add(genetico.promedioPorGeneracion.ToArray());
            NivelGenerado n = c[0];
            bool est = estable(n, false);
            bool desp = estable(n, true);
            int e = Dificultad.Errores(n);
            if (e == 0) validos++;
            if (est) establesG++;
            if (markov.EsCopia(n)) copias++;
            Contar(markov, n, distintas, ref pilas, ref nuevas);
            puentes += n.Puentes();
            sumaError += Mathf.Abs(Dificultad.Calcular(n) - 0.5f);
            if (c.Count == 3) sumaDiversidad += (Genetico.Distancia(c[0], c[1]) + Genetico.Distancia(c[0], c[2]) + Genetico.Distancia(c[1], c[2])) / 3f;
            csvMuestras.AppendLine("genetico," + F(Dificultad.Calcular(n)) + "," + e + "," + F(markov.Estilo(n)) + "," + (markov.EsCopia(n) ? 1 : 0) + "," + (est ? 1 : 0) + "," + (desp ? 1 : 0) + "," + F(ms) + "," + F(Dificultad.Dureza(n)) + "," + F(Dificultad.Orden(n)));
        }
        resumen.AppendLine("MARKOV + GENÉTICO (30): válidos " + P(validos, 30) + ", copias " + P(copias, 30) + ", estables " + P(establesG, 30) + ", |D-0,5| medio " + F(sumaError / 30) +
            ", " + F(sumaMs / 30) + " ms por corrida, diversidad entre los 3 candidatos " + F(sumaDiversidad / 30) +
            ", pilas nuevas " + P(nuevas, pilas) + ", pilas distintas " + distintas.Count + ", puentes por nivel " + F(puentes / 30f));
        File.WriteAllText(Path.Combine(carpeta, "muestras.csv"), csvMuestras.ToString());

        StringBuilder csvCurva = new StringBuilder("generacion,mejor,promedio\n");
        for (int g = 0; g < mejores[0].Length; g++)
        {
            float m = 0, p = 0;
            for (int i = 0; i < mejores.Count; i++) { m += mejores[i][g]; p += promedios[i][g]; }
            csvCurva.AppendLine(g + "," + F(m / mejores.Count) + "," + F(p / mejores.Count));
        }
        File.WriteAllText(Path.Combine(carpeta, "convergencia.csv"), csvCurva.ToString());

        // ^ 4) Otros objetivos de dificultad
        StringBuilder csvObjetivos = new StringBuilder("objetivo,logrado,dureza,pilas,orden\n");
        StringBuilder csvCurvas = new StringBuilder("objetivo,generacion,mejor,promedio\n");
        foreach (float objetivo in new[] { 0.2f, 0.35f, 0.5f, 0.65f, 0.8f })
        {
            float suma = 0, sumaDureza = 0, sumaPilas = 0;
            float[] mejor = new float[genetico.generaciones + 1], promedio = new float[genetico.generaciones + 1];
            for (int i = 0; i < 10; i++)
            {
                NivelGenerado nivel = genetico.Ejecutar(null, null, objetivo, 1)[0];
                float d = Dificultad.Calcular(nivel);
                for (int g = 0; g < mejor.Length; g++) { mejor[g] += genetico.mejorPorGeneracion[g] / 10; promedio[g] += genetico.promedioPorGeneracion[g] / 10; }
                suma += d;
                csvObjetivos.AppendLine(F(objetivo) + "," + F(d) + "," + F(Dificultad.Dureza(nivel)) + "," + nivel.pilas.Count + "," + F(Dificultad.Orden(nivel)));
                sumaDureza += Dificultad.Dureza(nivel); sumaPilas += nivel.pilas.Count;
            }
            resumen.AppendLine("Objetivo " + F(objetivo) + " -> logrado " + F(suma / 10) + ", dureza " + F(sumaDureza / 10) + ", pilas " + F(sumaPilas / 10));
            for (int g = 0; g < mejor.Length; g++) csvCurvas.AppendLine(F(objetivo) + "," + g + "," + F(mejor[g]) + "," + F(promedio[g]));
        }
        File.WriteAllText(Path.Combine(carpeta, "objetivos.csv"), csvObjetivos.ToString());
        File.WriteAllText(Path.Combine(carpeta, "curvas_objetivos.csv"), csvCurvas.ToString());

        File.WriteAllText(Path.Combine(carpeta, "resumen.txt"), resumen.ToString());
        return resumen.ToString();
    }

    // ^ Pilas que no estaban en los ejemplos
    static void Contar(Markov markov, NivelGenerado n, HashSet<string> distintas, ref int pilas, ref int nuevas)
    {
        foreach (string p in n.pilas)
        {
            pilas++;
            if (!markov.Conocida(p)) nuevas++;
            distintas.Add(p);
        }
    }

    static string F(float x) => x.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
    static string P(int a, int b) => (b == 0 ? 0 : 100f * a / b).ToString("0") + "%";
}
