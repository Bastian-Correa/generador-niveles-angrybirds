using System.Collections.Generic;

// * Genetico: busca niveles con la dificultad pedida a partir de la cadena de Markov
public class Genetico
{
    public int poblacion = 40;
    public int generaciones = 50;
    public float probCruce = 0.7f;
    public int elite = 2;
    public string pajarosFijos;
    public System.Func<NivelGenerado, bool> estable;       // ~ null = sin física
    public int pruebasFisica;

    public List<float> mejorPorGeneracion = new List<float>();
    public List<float> promedioPorGeneracion = new List<float>();

    const float PESO_ESTILO = 0.15f;
    const float CASTIGO_ERROR = 0.25f;
    const float CASTIGO_COPIA = 0.3f;
    const float CASTIGO_PARECIDO = 0.3f;
    const float CASTIGO_NO_GUSTA = 0.3f;
    const float CASTIGO_INESTABLE = 0.5f;
    const int PROBADOS = 2;
    const float PESO_DUREZA = 0.2f;
    const float PESO_TNT = 0.15f;
    // ! premios de forma: simetría, cerdos protegidos y techos
    public static readonly string[] NOMBRES_FORMA = { "simetría", "cerdos protegidos", "techos y puentes" };
    static readonly float[] PESOS_BASE = { 0.1f, 0.05f, 0.05f };
    public float[] pesosForma = (float[])PESOS_BASE.Clone();

    Markov markov;
    System.Random azar;
    Dictionary<string, bool> fisica = new Dictionary<string, bool>(); // ~ niveles ya simulados
    float objetivo;
    bool[] fijas;
    List<NivelGenerado> anteriores = new List<NivelGenerado>();
    public List<NivelGenerado> noGustan = new List<NivelGenerado>();

    public Genetico(Markov markov, int semilla)
    {
        this.markov = markov;
        azar = new System.Random(semilla);
    }

    // ^ 1 = dificultad exacta, válido y con el estilo de los ejemplos
    public float Fitness(NivelGenerado n)
    {
        float cerca = System.Math.Max(0f, 1f - 2f * System.Math.Abs(Dificultad.Calcular(n) - objetivo));
        float f = (1 - PESO_ESTILO) * cerca + PESO_ESTILO * markov.Estilo(n) - CASTIGO_ERROR * Dificultad.Errores(n);
        f -= PESO_DUREZA * (System.Math.Abs(Dificultad.Dureza(n) - objetivo) + 0.5f * System.Math.Abs(Dificultad.Tamano(n) - objetivo));
        float[] forma = Forma(n);
        for (int k = 0; k < forma.Length; k++) f += pesosForma[k] * forma[k];
        f += PESO_TNT * PremioTnt(n, objetivo);
        if (markov.EsCopia(n)) f -= CASTIGO_COPIA;
        return System.Math.Max(0f, f);
    }

    // ! Fácil: premia TNT expuesta. Difícil: premia poco la TNT cubierta y castiga la expuesta
    public static float PremioTnt(NivelGenerado n, float objetivo)
    {
        int expuestas = 0, cubiertas = 0;
        for (int i = 0; i < n.pilas.Count; i++)
        {
            if (!n.pilas[i].Contains("T")) continue;
            if (Dificultad.TntCubierta(n, i)) cubiertas++; else expuestas++;
        }
        int total = expuestas + cubiertas;
        if (total == 0) return 0;
        return (1 - objetivo) * (expuestas > 0 ? 1 : 0) + 0.2f * objetivo * (cubiertas > 0 ? 1 : 0) - objetivo * expuestas / (float)total;
    }

    public static float[] Forma(NivelGenerado n) => new[] { Dificultad.Orden(n), Dificultad.Protegidos(n), Dificultad.Techos(n) };

    // ^ Los 👍 y 👎 suben o bajan cada premio de forma (x0,25 a x2,5)
    public void AprenderGustos(List<NivelGenerado> gustan, List<NivelGenerado> noGustan, List<NivelGenerado> ejemplos)
    {
        float[] base_ = Promedio(ejemplos);
        float[] si = gustan.Count > 0 ? Promedio(gustan) : base_;
        float[] no = noGustan.Count > 0 ? Promedio(noGustan) : base_;
        for (int k = 0; k < pesosForma.Length; k++)
            pesosForma[k] = PESOS_BASE[k] * System.Math.Clamp(1f + 2f * (si[k] - no[k]), 0.25f, 2.5f);
    }

    // ^ Cuánto subió o bajó cada premio respecto al inicio (1 = igual)
    public float Factor(int k) => pesosForma[k] / PESOS_BASE[k];

    static float[] Promedio(List<NivelGenerado> niveles)
    {
        float[] suma = new float[PESOS_BASE.Length];
        foreach (NivelGenerado n in niveles)
        {
            float[] f = Forma(n);
            for (int k = 0; k < suma.Length; k++) suma[k] += f[k] / niveles.Count;
        }
        return suma;
    }

    // ^ Una corrida por propuesta, castigando las parecidas a las anteriores
    public List<NivelGenerado> Ejecutar(NivelGenerado base_, bool[] fijas, float objetivo, int cuantos)
    {
        this.objetivo = objetivo;
        this.fijas = fijas != null && System.Array.Exists(fijas, f => f) ? fijas : null;
        mejorPorGeneracion.Clear();
        pruebasFisica = 0;
        fisica.Clear();
        promedioPorGeneracion.Clear();
        anteriores.Clear();
        List<NivelGenerado> elegidos = new List<NivelGenerado>();
        for (int k = 0; k < cuantos; k++)
        {
            NivelGenerado mejor = Correr(base_, k == 0);
            elegidos.Add(mejor);
            anteriores.Add(mejor);
        }
        anteriores.Clear();
        return elegidos;
    }

    NivelGenerado Correr(NivelGenerado base_, bool guardarCurva)
    {
        List<NivelGenerado> pob = new List<NivelGenerado>();
        for (int i = 0; i < poblacion; i++)
        {
            NivelGenerado n = fijas != null ? markov.Rellenar(base_, fijas, azar) : markov.Muestrear(azar);
            if (fijas != null) n.pajaros = markov.Pajaros(azar);
            if (pajarosFijos != null) n.pajaros = pajarosFijos;
            pob.Add(n);
        }

        float[] fit = Evaluar(pob, guardarCurva);
        for (int g = 0; g < generaciones; g++)
        {
            List<NivelGenerado> nueva = new List<NivelGenerado>();
            List<int> orden = Orden(fit);
            for (int e = 0; e < elite; e++) nueva.Add(pob[orden[e]].Clonar());

            while (nueva.Count < poblacion)
            {
                NivelGenerado a = Torneo(pob, fit), b = Torneo(pob, fit);
                NivelGenerado hijo = azar.NextDouble() < probCruce ? Cruzar(a, b) : a.Clonar();
                Mutar(hijo);
                hijo.QuitarPuentesRotos(fijas);
                nueva.Add(hijo);
            }
            pob = nueva;
            fit = Evaluar(pob, guardarCurva);
        }
        return pob[Orden(fit)[0]];
    }

    static float Parecido(NivelGenerado n, List<NivelGenerado> otros)
    {
        float max = 0;
        foreach (NivelGenerado a in otros)
            max = System.Math.Max(max, 1f - (float)Distancia(a, n) / (System.Math.Max(a.pilas.Count, n.pilas.Count) + 1));
        return max;
    }

    float[] Evaluar(List<NivelGenerado> pob, bool guardarCurva)
    {
        float[] fit = new float[pob.Count];
        float suma = 0, mejor = 0;
        for (int i = 0; i < pob.Count; i++)
        {
            float f = Fitness(pob[i]);
            suma += f;
            mejor = System.Math.Max(mejor, f);
            fit[i] = f - CASTIGO_PARECIDO * Parecido(pob[i], anteriores) - CASTIGO_NO_GUSTA * Parecido(pob[i], noGustan);
        }
        ProbarFisica(pob, fit);
        if (guardarCurva)
        {
            mejorPorGeneracion.Add(mejor);
            promedioPorGeneracion.Add(suma / pob.Count);
        }
        return fit;
    }

    // ^ Solo se simulan los mejores de cada generación (es lo caro)
    void ProbarFisica(List<NivelGenerado> pob, float[] fit)
    {
        if (estable == null) return;
        List<int> orden = Orden(fit);
        for (int k = 0; k < System.Math.Min(PROBADOS, orden.Count); k++)
        {
            int i = orden[k];
            string clave = pob[i].ToString();
            if (!fisica.TryGetValue(clave, out bool ok))
            {
                ok = estable(pob[i]);
                fisica[clave] = ok;
                pruebasFisica++;
            }
            if (!ok) fit[i] -= CASTIGO_INESTABLE;
        }
    }

    static List<int> Orden(float[] fit)
    {
        List<int> orden = new List<int>();
        for (int i = 0; i < fit.Length; i++) orden.Add(i);
        orden.Sort((a, b) => fit[b].CompareTo(fit[a]));
        return orden;
    }

    // ^ Torneo de 3
    NivelGenerado Torneo(List<NivelGenerado> pob, float[] fit)
    {
        int mejor = azar.Next(pob.Count);
        for (int k = 0; k < 2; k++)
        {
            int otro = azar.Next(pob.Count);
            if (fit[otro] > fit[mejor]) mejor = otro;
        }
        return pob[mejor];
    }

    // ^ Cruce de un punto
    NivelGenerado Cruzar(NivelGenerado a, NivelGenerado b)
    {
        NivelGenerado hijo = new NivelGenerado { pajaros = azar.Next(2) == 0 ? a.pajaros : b.pajaros };
        if (fijas != null)
        {
            // ! con pilas fijas se cruza pila por pila
            for (int i = 0; i < a.pilas.Count; i++)
            {
                NivelGenerado de = azar.Next(2) == 0 ? a : b;
                hijo.pilas.Add(de.pilas[i]);
                hijo.espacios.Add(de.espacios[i]);
            }
            return hijo;
        }
        int corteA = azar.Next(a.pilas.Count + 1), corteB = azar.Next(b.pilas.Count + 1);
        for (int i = 0; i < corteA; i++) { hijo.pilas.Add(a.pilas[i]); hijo.espacios.Add(a.espacios[i]); }
        for (int i = corteB; i < b.pilas.Count; i++) { hijo.pilas.Add(b.pilas[i]); hijo.espacios.Add(b.espacios[i]); }
        if (hijo.pilas.Count == 0) return a.Clonar();
        hijo.espacios[0] = 0;
        return hijo;
    }

    // ^ Mutación: un cambio chico, nunca en pilas fijas
    void Mutar(NivelGenerado n)
    {
        List<int> libres = new List<int>();
        for (int i = 0; i < n.pilas.Count; i++) if (fijas == null || !fijas[i]) libres.Add(i);
        int tipo = azar.Next(fijas == null ? 9 : 7);
        if (libres.Count == 0 && (tipo < 4 || tipo == 6)) tipo = 4 + azar.Next(2);
        int p = libres.Count > 0 ? libres[azar.Next(libres.Count)] : 0;

        switch (tipo)
        {
            case 0:
                string izq = p > 0 ? n.pilas[p - 1] : Markov.INICIO;
                string der = p < n.pilas.Count - 1 ? n.pilas[p + 1] : Markov.FIN;
                n.pilas[p] = markov.Reemplazo(izq, der, n.pilas[p], azar);
                break;
            case 1: n.pilas[p] = EnCuerpo(n.pilas[p], azar.Next(2) == 0 ? CambiarMaterial : CambiarForma); break;
            case 2: n.pilas[p] = EnCuerpo(n.pilas[p], CambiarAltura); break;
            case 3: n.pilas[p] = EnCuerpo(n.pilas[p], CambiarCerdo); break;
            case 4:
                if (n.pilas.Count > 1)
                {
                    int e = 1 + azar.Next(n.pilas.Count - 1);
                    n.espacios[e] = System.Math.Clamp(n.espacios[e] + (azar.Next(2) == 0 ? -1 : 1), 0, 4);
                }
                break;
            case 5: if (pajarosFijos == null) n.pajaros = CambiarPajaros(n.pajaros); break;
            case 6:
                if (NivelGenerado.Puente(n.pilas[p]) != "") { n.pilas[p] = NivelGenerado.SinPuente(n.pilas[p]); break; }
                if (p + 1 >= n.pilas.Count || !NivelGenerado.TopePlano(n.pilas[p])) break;
                n.pilas[p] = NivelGenerado.ConPuente(n.pilas[p], markov.UnPuente(azar));
                if (!n.PuenteValido(p) && (fijas == null || !fijas[p + 1]))
                {
                    string par = markov.ParaPuente(NivelGenerado.SinPuente(n.pilas[p]), azar);
                    if (par != null) n.pilas[p + 1] = NivelGenerado.ConPuente(par, NivelGenerado.Puente(n.pilas[p + 1]));
                }
                break;
            case 7:
                int donde = azar.Next(n.pilas.Count + 1);
                n.pilas.Insert(donde, markov.Siguiente(donde > 0 ? n.pilas[donde - 1] : Markov.INICIO, azar));
                n.espacios.Insert(donde, markov.Espacio(azar));
                if (n.pilas[donde] == Markov.FIN) { n.pilas.RemoveAt(donde); n.espacios.RemoveAt(donde); }
                n.espacios[0] = 0;
                break;
            case 8:
                if (n.pilas.Count > 2) { n.pilas.RemoveAt(p); n.espacios.RemoveAt(p); n.espacios[0] = 0; }
                break;
        }
    }

    static string EnCuerpo(string pila, System.Func<string, string> cambio) => NivelGenerado.ConPuente(cambio(NivelGenerado.SinPuente(pila)), NivelGenerado.Puente(pila));

    // ^ Un cubo al azar cambia de forma
    string CambiarForma(string pila)
    {
        List<int> cubos = new List<int>();
        for (int i = 0; i < pila.Length; i++) if (NivelGenerado.EsCubo(pila[i])) cubos.Add(i);
        if (cubos.Count == 0) return pila;
        int j = cubos[azar.Next(cubos.Count)];
        bool tiene = j + 1 < pila.Length && NivelGenerado.EsForma(pila[j + 1]);
        string f = " =wotq^"[azar.Next(7)].ToString().Trim();
        return pila.Substring(0, j + 1) + f + pila.Substring(j + 1 + (tiene ? 1 : 0));
    }

    string CambiarMaterial(string pila)
    {
        List<int> piezas = new List<int>();
        for (int i = 0; i < pila.Length; i++) if (NivelGenerado.EsCasita(pila[i]) || NivelGenerado.EsCubo(pila[i])) piezas.Add(i);
        if (piezas.Count == 0) return pila;
        int j = piezas[azar.Next(piezas.Count)];
        string materiales = NivelGenerado.EsCasita(pila[j]) ? "VMP" : "vmp";
        char nuevo = materiales[(materiales.IndexOf(pila[j]) + 1 + azar.Next(2)) % 3];
        return pila.Substring(0, j) + nuevo + pila.Substring(j + 1);
    }

    // ^ Pone o quita un cubo arriba
    string CambiarAltura(string pila)
    {
        bool cerdo = pila.Length > 0 && NivelGenerado.EsCerdo(pila[pila.Length - 1]);
        string cuerpo = cerdo ? pila.Substring(0, pila.Length - 1) : pila;
        string arriba = cerdo ? pila.Substring(pila.Length - 1) : "";
        if (azar.Next(2) == 0 && cuerpo.Length > 1) cuerpo = cuerpo.Substring(0, cuerpo.Length - 1);
        else cuerpo += "vmp"[azar.Next(3)];
        return cuerpo + arriba;
    }

    string CambiarCerdo(string pila)
    {
        bool cerdo = pila.Length > 0 && NivelGenerado.EsCerdo(pila[pila.Length - 1]);
        string cuerpo = cerdo ? pila.Substring(0, pila.Length - 1) : pila;
        int r = azar.Next(10);
        string nuevo = r < 4 ? "n" : r < 7 ? "k" : r < 8 ? "r" : "";
        if (cuerpo.Length == 0 && nuevo == "") nuevo = "n";
        return cuerpo + nuevo;
    }

    string CambiarPajaros(string pajaros)
    {
        const string TIPOS = "RAN";
        int r = azar.Next(3);
        if (r == 0 && pajaros.Length < 5) return pajaros.Insert(azar.Next(pajaros.Length + 1), TIPOS[azar.Next(TIPOS.Length)].ToString());
        if (r == 1 && pajaros.Length > 1) return pajaros.Remove(azar.Next(pajaros.Length), 1);
        int i = azar.Next(pajaros.Length);
        return pajaros.Substring(0, i) + TIPOS[azar.Next(TIPOS.Length)] + pajaros.Substring(i + 1);
    }

    // ^ Distancia entre niveles (pilas y pájaros)
    public static int Distancia(NivelGenerado a, NivelGenerado b)
    {
        int[,] d = new int[a.pilas.Count + 1, b.pilas.Count + 1];
        for (int i = 0; i <= a.pilas.Count; i++) d[i, 0] = i;
        for (int j = 0; j <= b.pilas.Count; j++) d[0, j] = j;
        for (int i = 1; i <= a.pilas.Count; i++)
            for (int j = 1; j <= b.pilas.Count; j++)
                d[i, j] = System.Math.Min(System.Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + (a.pilas[i - 1] == b.pilas[j - 1] ? 0 : 1));
        return d[a.pilas.Count, b.pilas.Count] + (a.pajaros == b.pajaros ? 0 : 1);
    }
}
