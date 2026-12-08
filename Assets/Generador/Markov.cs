using System.Collections.Generic;

// * Markov: aprende de los niveles de ejemplo en tres niveles
// *   1) qué pila viene después de cuál
// *   2) qué pieza va encima de cuál
// *   3) cuánto más alta o baja que su vecina
public class Markov
{
    public const string INICIO = "^", FIN = "$";
    const float LAMBDA = 0.7f;      // ~ suavizado
    const int LARGO_MAX = 6;
    const int INTENTOS = 300;
    const int CANDIDATAS = 4;
    const int ESCALON_MAX = 4;

    Dictionary<string, Dictionary<string, int>> pares = new Dictionary<string, Dictionary<string, int>>();
    Dictionary<string, int> salidas = new Dictionary<string, int>();
    Dictionary<string, int> conteo = new Dictionary<string, int>();
    int total = 0;
    Dictionary<char, Dictionary<char, int>> piezas = new Dictionary<char, Dictionary<char, int>>();
    Dictionary<string, List<string>> vistasPorForma = new Dictionary<string, List<string>>();
    HashSet<string> pilasVistas = new HashSet<string>();
    // ~ pilas ya inventadas: se reusan porque inventar es lo caro
    Dictionary<string, List<string>> inventadas = new Dictionary<string, List<string>>();
    const int RESERVA = 16;

    int[] escalones = new int[2 * ESCALON_MAX + 1];
    int totalEscalones = 0;

    List<int> espacios = new List<int>();
    List<string> puentes = new List<string>();
    List<int> espaciosPuente = new List<int>();
    int puentesPosibles = 0;
    List<string> pajaros = new List<string>();
    HashSet<string> vistos = new HashSet<string>();

    public int Ejemplos => vistos.Count;
    public int PilasDistintas => pilasVistas.Count;

    public Markov(IEnumerable<NivelGenerado> niveles)
    {
        foreach (NivelGenerado n in niveles) Agregar(n);
    }

    // ^ Forma de una pila: base + cantidad de piezas + cerdo arriba
    public static string Forma(string pila)
    {
        if (pila == INICIO || pila == FIN) return pila;
        pila = NivelGenerado.SinPuente(pila);
        if (pila.Length == 0) return "n0";
        char b = pila[0];
        string tipo = NivelGenerado.EsCasita(b) ? "C" : NivelGenerado.EsCubo(b) ? "c" : b == 'T' ? "T" : "n";
        int cant = 0;
        foreach (char c in pila) if (!NivelGenerado.EsCerdo(c) && !NivelGenerado.EsSufijo(c)) cant++;
        return tipo + System.Math.Min(cant, 4) + (NivelGenerado.EsCerdo(pila[pila.Length - 1]) ? "+" : "");
    }

    // ^ Reglas de construcción de una pila
    public static bool PilaValida(string pila)
    {
        string puente = NivelGenerado.Puente(pila);
        if (pila.IndexOf(NivelGenerado.PUENTE) >= 0 && (!NivelGenerado.PuenteBienEscrito(puente) || !NivelGenerado.TopePlano(pila))) return false;
        pila = NivelGenerado.SinPuente(pila);
        for (int i = 0; i < pila.Length; i++)
        {
            char c = pila[i];
            if (NivelGenerado.EsCasita(c) && i > 0 && !NivelGenerado.EsCasita(PiezaDebajo(pila, i))) return false;
            if (NivelGenerado.EsCerdo(c) && i != pila.Length - 1) return false;
            if (NivelGenerado.EsModificador(c) && (i == 0 || !NivelGenerado.EsCasita(pila[i - 1]))) return false;
            if (NivelGenerado.EsForma(c) && (i == 0 || !NivelGenerado.EsCubo(pila[i - 1]))) return false;
            if (NivelGenerado.SoloArriba(c) && i != pila.Length - 1) return false;
        }
        return pila.Length > 0 && NivelGenerado.AltoPila(pila) <= NivelGenerado.ALTO_MAX;
    }

    static char PiezaDebajo(string pila, int i)
    {
        for (int k = i - 1; k >= 0; k--) if (!NivelGenerado.EsSufijo(pila[k])) return pila[k];
        return ' ';
    }

    static int Piezas(string pila)
    {
        int n = 0;
        foreach (char c in pila) if (!NivelGenerado.EsSufijo(c)) n++;
        return n;
    }

    public bool Conocida(string pila) => pilasVistas.Contains(NivelGenerado.SinPuente(pila));

    // ^ Aprende un nivel
    public void Agregar(NivelGenerado n)
    {
        string anterior = INICIO;
        for (int i = 0; i <= n.pilas.Count; i++)
        {
            string pila = i < n.pilas.Count ? NivelGenerado.SinPuente(n.pilas[i]) : FIN;
            string actual = Forma(pila);
            Contar(pares, anterior, actual);
            salidas.TryGetValue(anterior, out int s);
            salidas[anterior] = s + 1;
            conteo.TryGetValue(actual, out int u);
            conteo[actual] = u + 1;
            total++;
            if (i < n.pilas.Count)
            {
                char previa = '^';
                foreach (char c in pila + "$") { Contar(piezas, previa, c); previa = c; }
                if (!vistasPorForma.ContainsKey(actual)) vistasPorForma[actual] = new List<string>();
                vistasPorForma[actual].Add(pila);
                pilasVistas.Add(pila);
                if (i > 0) { espacios.Add(n.espacios[i]); escalones[Escalon(n.pilas[i - 1], pila)]++; totalEscalones++; }
                if (i < n.pilas.Count - 1 && NivelGenerado.TopePlano(pila)) puentesPosibles++;
                string puente = NivelGenerado.Puente(n.pilas[i]);
                if (puente != "") { puentes.Add(puente); espaciosPuente.Add(n.espacios[i + 1]); }
            }
            anterior = actual;
        }
        string soloRAN = new string(System.Array.FindAll(n.pajaros.ToCharArray(), c => "RAN".IndexOf(c) >= 0)); // ~ solo rojo, amarillo y negro
        if (soloRAN != "") pajaros.Add(soloRAN);
        vistos.Add(Clave(n));
    }

    static void Contar<K>(Dictionary<K, Dictionary<K, int>> d, K a, K b)
    {
        if (!d.ContainsKey(a)) d[a] = new Dictionary<K, int>();
        d[a].TryGetValue(b, out int c);
        d[a][b] = c + 1;
    }

    static int Escalon(string izq, string der)
    {
        int d = (int)System.Math.Round((NivelGenerado.AltoPila(der) - NivelGenerado.AltoPila(izq)) / 0.485f);
        return System.Math.Max(-ESCALON_MAX, System.Math.Min(ESCALON_MAX, d)) + ESCALON_MAX;
    }

    // ^ P(escalón | vecina)
    public float PVecina(string izq, string der)
    {
        if (izq == INICIO || izq == FIN || der == INICIO || der == FIN || izq == null || der == null) return 1f;
        return (escalones[Escalon(izq, der)] + 1f) / (totalEscalones + escalones.Length);
    }

    // ^ Entre varias pilas inventadas, sortea según cómo calza con sus vecinas
    string ElegirPorVecinas(string forma, string izq, string der, System.Random azar)
    {
        Dictionary<string, float> pesos = new Dictionary<string, float>();
        for (int k = 0; k < CANDIDATAS; k++)
        {
            string pila = InventarPila(forma, azar);
            pesos[pila] = PVecina(izq, pila) * PVecina(pila, der);
        }
        return Sortear(pesos, azar);
    }

    // ^ P(forma siguiente | forma anterior)
    public float P(string anterior, string siguiente)
    {
        conteo.TryGetValue(siguiente, out int u);
        float simple = (float)u / total;
        if (!salidas.ContainsKey(anterior)) return simple;
        pares[anterior].TryGetValue(siguiente, out int c);
        return LAMBDA * c / salidas[anterior] + (1 - LAMBDA) * simple;
    }

    static string Sortear(Dictionary<string, float> pesos, System.Random azar)
    {
        float suma = 0;
        foreach (float p in pesos.Values) suma += p;
        float r = (float)azar.NextDouble() * suma;
        string ultimo = null;
        foreach (var par in pesos)
        {
            ultimo = par.Key;
            r -= par.Value;
            if (r <= 0) return par.Key;
        }
        return ultimo;
    }

    char SiguientePieza(char previa, System.Random azar)
    {
        Dictionary<char, int> d = piezas[previa];
        int suma = 0;
        foreach (int c in d.Values) suma += c;
        int r = azar.Next(suma);
        foreach (var par in d)
        {
            r -= par.Value;
            if (r < 0) return par.Key;
        }
        return '$';
    }

    // ^ Arma una pila nueva pieza por pieza
    public string InventarPila(string forma, System.Random azar)
    {
        if (!inventadas.TryGetValue(forma, out List<string> reserva)) inventadas[forma] = reserva = new List<string>();
        if (reserva.Count >= RESERVA && azar.NextDouble() < 0.9) return reserva[azar.Next(reserva.Count)];
        string nueva = Inventar(forma, azar);
        if (reserva.Count < RESERVA * 4) reserva.Add(nueva);
        return nueva;
    }

    string Inventar(string forma, System.Random azar)
    {
        for (int intento = 0; intento < INTENTOS; intento++)
        {
            string pila = "";
            char previa = '^';
            while (Piezas(pila) < LARGO_MAX && piezas.ContainsKey(previa))
            {
                char c = SiguientePieza(previa, azar);
                if (c == '$') break;
                pila += c;
                previa = c;
            }
            if (pila.Length > 0 && Forma(pila) == forma && PilaValida(pila)) return pila;
        }
        List<string> vistas = vistasPorForma[forma];
        return vistas[azar.Next(vistas.Count)];
    }

    public string Siguiente(string anterior, System.Random azar)
    {
        Dictionary<string, float> pesos = new Dictionary<string, float>();
        foreach (string x in conteo.Keys) pesos[x] = P(Forma(anterior), x);
        string forma = Sortear(pesos, azar);
        return forma == FIN ? FIN : ElegirPorVecinas(forma, anterior, null, azar);
    }

    public string Reemplazo(string izq, string der, string actual, System.Random azar)
    {
        Dictionary<string, float> pesos = new Dictionary<string, float>();
        foreach (string x in conteo.Keys)
            if (x != FIN) pesos[x] = P(Forma(izq), x) * P(x, Forma(der));
        for (int i = 0; i < 10; i++)
        {
            string pila = ElegirPorVecinas(Sortear(pesos, azar), izq, der, azar);
            if (pila != actual) return pila;
        }
        return actual;
    }

    public float ProbPuente => puentesPosibles > 0 ? (float)puentes.Count / puentesPosibles : 0f;
    public string UnPuente(System.Random azar) => puentes.Count > 0 ? puentes[azar.Next(puentes.Count)] : "m";
    public int EspacioPuente(System.Random azar) => espaciosPuente.Count > 0 ? espaciosPuente[azar.Next(espaciosPuente.Count)] : 2;

    public string ParaPuente(string izq, System.Random azar)
    {
        float alto = NivelGenerado.AltoPila(izq);
        for (int k = 0; k < 6; k++)
        {
            string s = Siguiente(izq, azar);
            if (s != FIN && NivelGenerado.TopePlano(s) && System.Math.Abs(NivelGenerado.AltoPila(s) - alto) <= NivelGenerado.PUENTE_DESNIVEL) return s;
        }
        List<string> parejas = new List<string>();
        foreach (string p in pilasVistas)
            if (NivelGenerado.TopePlano(p) && System.Math.Abs(NivelGenerado.AltoPila(p) - alto) <= NivelGenerado.PUENTE_DESNIVEL) parejas.Add(p);
        return parejas.Count > 0 ? parejas[azar.Next(parejas.Count)] : null;
    }

    public int Espacio(System.Random azar) => espacios.Count > 0 ? espacios[azar.Next(espacios.Count)] : 2;
    public string Pajaros(System.Random azar) => pajaros.Count > 0 ? pajaros[azar.Next(pajaros.Count)] : "RRA";

    // ^ Un nivel nuevo: camina por la cadena hasta el fin o hasta que no quepa
    public NivelGenerado Muestrear(System.Random azar)
    {
        NivelGenerado n = new NivelGenerado { pajaros = Pajaros(azar) };
        string anterior = INICIO;
        while (true)
        {
            string sig = Siguiente(anterior, azar);
            if (sig == FIN)
            {
                if (n.pilas.Count >= 2) break;
                continue;
            }
            string puente = "";
            if (n.pilas.Count > 0 && NivelGenerado.TopePlano(anterior) && azar.NextDouble() < ProbPuente)
            {
                string par = ParaPuente(anterior, azar);
                if (par != null) { sig = par; puente = UnPuente(azar); }
            }
            n.pilas.Add(sig);
            n.espacios.Add(n.pilas.Count == 1 ? 0 : puente != "" ? EspacioPuente(azar) : Espacio(azar));
            if (puente != "")
            {
                int i = n.pilas.Count - 2;
                n.pilas[i] = NivelGenerado.ConPuente(n.pilas[i], puente);
                if (!n.PuenteValido(i)) n.pilas[i] = NivelGenerado.SinPuente(n.pilas[i]);
            }
            if (n.Ancho() > NivelGenerado.ANCHO_MAX)
            {
                n.pilas.RemoveAt(n.pilas.Count - 1);
                n.espacios.RemoveAt(n.espacios.Count - 1);
                if (n.pilas.Count > 0) { n.pilas[n.pilas.Count - 1] = NivelGenerado.SinPuente(n.pilas[n.pilas.Count - 1]); break; }
            }
            anterior = sig;
        }
        return n;
    }

    // ^ Rehace solo las pilas no fijadas
    public NivelGenerado Rellenar(NivelGenerado base_, bool[] fijas, System.Random azar)
    {
        NivelGenerado n = base_.Clonar();
        for (int i = 0; i < n.pilas.Count; i++)
        {
            if (fijas[i]) continue;
            string izq = i > 0 ? n.pilas[i - 1] : INICIO;
            string der = i < n.pilas.Count - 1 ? n.pilas[i + 1] : FIN;
            n.pilas[i] = Reemplazo(izq, der, null, azar);
            if (i > 0) n.espacios[i] = Espacio(azar);
        }
        n.QuitarPuentesRotos(fijas);
        return n;
    }

    // ^ Estilo (0 a 1): qué tanto se parece a los ejemplos
    public float Estilo(NivelGenerado n)
    {
        if (n.pilas.Count == 0) return 0;
        float dentro = 0;
        int paresVistos = 0;
        float vecinas = 0;
        string anterior = INICIO;
        for (int i = 0; i <= n.pilas.Count; i++)
        {
            string pila = i < n.pilas.Count ? NivelGenerado.SinPuente(n.pilas[i]) : FIN;
            string actual = Forma(pila);
            if (i < n.pilas.Count)
            {
                int ok = 0;
                char previa = '^';
                foreach (char c in pila + "$")
                {
                    if (piezas.ContainsKey(previa) && piezas[previa].ContainsKey(c)) ok++;
                    previa = c;
                }
                dentro += (float)ok / (pila.Length + 1);
            }
            if (pares.ContainsKey(anterior) && pares[anterior].ContainsKey(actual)) paresVistos++;
            if (i > 0 && i < n.pilas.Count) vecinas += PVecina(n.pilas[i - 1], pila) / PVecinaMax;
            anterior = actual;
        }
        float alturas = n.pilas.Count > 1 ? vecinas / (n.pilas.Count - 1) : 1f;
        return 0.4f * dentro / n.pilas.Count + 0.3f * paresVistos / (n.pilas.Count + 1) + 0.3f * alturas;
    }

    float PVecinaMax
    {
        get
        {
            int max = 0;
            foreach (int e in escalones) max = System.Math.Max(max, e);
            return (max + 1f) / (totalEscalones + escalones.Length);
        }
    }

    public bool EsCopia(NivelGenerado n) => vistos.Contains(Clave(n));
    static string Clave(NivelGenerado n) => string.Join(" ", n.pilas);
}
