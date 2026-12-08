using System.Collections.Generic;
using System.Text;

// * NivelGenerado: un nivel como pilas de izquierda a derecha, con espacios y pájaros
[System.Serializable]
public class NivelGenerado
{
    public List<string> pilas = new List<string>();  // ~ de abajo hacia arriba: "PMk" = casita piedra, casita madera, cerdo con casco
    public List<int> espacios = new List<int>();
    public string pajaros = "RRA";                   // ~ R rojo, A amarillo, N negro
    public string nombre = "";                       // ~ el que le pone la persona al guardarlo

    public const float PASO = 0.3f;
    public const float ANCHO_MAX = 10f;
    public const float ALTO_MAX = 4.9f;
    public const int MAX_PAJAROS = 10;
    public const char PUENTE = '/';                  // ~ "mmm/mn": puente de madera con cerdo a la siguiente pila
    public const float PUENTE_DESNIVEL = 0.1f;
    public const float PUENTE_LARGO_MAX = 3.5f;
    public const float ALTO_TABLA = 0.237f;
    public const float LADO_TRIANGULO = 0.97f;

    // ^ Medidas de cada pieza
    public static bool EsCasita(char c) => c == 'V' || c == 'M' || c == 'P';
    public static bool EsCubo(char c) => c == 'v' || c == 'm' || c == 'p';
    public static bool EsCerdo(char c) => c == 'n' || c == 'k' || c == 'r';
    public static bool EsModificador(char c) => c == '+' || c == '-';
    public static bool EsForma(char c) => c == '=' || c == 'w' || c == 'o' || c == 't' || c == 'q' || c == '^';
    public static bool SoloArriba(char c) => c == 'o' || c == 't' || c == '^';
    public static bool EsSufijo(char c) => EsModificador(c) || EsForma(c);
    public static float Alto(char c) => EsCasita(c) ? 1.215f : EsCubo(c) ? 0.485f : c == 'T' ? 0.472f : c == '=' ? 0.237f - 0.485f : c == 'o' ? 0.887f - 0.485f : c == 't' || c == 'q' || c == '^' ? LADO_TRIANGULO - 0.485f : 0f;
    public static float AnchoPieza(char c) => EsCasita(c) ? 1.68f : EsCubo(c) ? 0.485f : c == 'T' ? 0.47f : c == '=' || c == 'w' ? 0.98f : c == 'o' ? 0.887f : c == 't' || c == 'q' || c == '^' ? LADO_TRIANGULO : c == 'r' ? 0.9f : EsCerdo(c) ? 0.6f : 0f;
    public static float AltoEn(string pila, int k) => EsSufijo(pila[k]) ? 0f : Alto(pila[k]) + (k + 1 < pila.Length && EsForma(pila[k + 1]) ? Alto(pila[k + 1]) : 0f);

    // ^ Puentes: lo que va tras / al final de la pila
    public static string SinPuente(string pila) { int k = pila.IndexOf(PUENTE); return k < 0 ? pila : pila.Substring(0, k); }
    public static string Puente(string pila) { int k = pila.IndexOf(PUENTE); return k < 0 ? "" : pila.Substring(k + 1); }
    public static string ConPuente(string cuerpo, string puente) => puente == "" ? cuerpo : cuerpo + PUENTE + puente;
    public static bool PuenteBienEscrito(string p) => p.Length >= 1 && p.Length <= 2 && EsCubo(p[0]) && (p.Length == 1 || EsCerdo(p[1]));
    public static bool TopePlano(string pila)
    {
        string c = SinPuente(pila);
        if (c.Length == 0) return false;
        char u = c[c.Length - 1];
        return !EsCerdo(u) && !SoloArriba(u) && u != 'T';
    }
    public static float AnchoTope(string pila)
    {
        string c = SinPuente(pila);
        char u = c[c.Length - 1];
        if (EsModificador(u)) u = c[c.Length - 2];
        return AnchoPieza(u);
    }

    public float LargoPuente(int i, List<float> centros) => centros[i + 1] + AnchoTope(pilas[i + 1]) / 2 - (centros[i] - AnchoTope(pilas[i]) / 2);

    public bool PuenteValido(int i)
    {
        string p = Puente(pilas[i]);
        if (p == "") return true;
        if (i + 1 >= pilas.Count || !PuenteBienEscrito(p) || !TopePlano(pilas[i]) || !TopePlano(pilas[i + 1])) return false;
        if (i > 0 && Puente(pilas[i - 1]) != "") return false; // ! dos puentes seguidos se montan sobre la pila del medio
        float a = AltoPila(pilas[i]), b = AltoPila(pilas[i + 1]);
        return System.Math.Abs(a - b) <= PUENTE_DESNIVEL && System.Math.Max(a, b) + ALTO_TABLA <= ALTO_MAX && LargoPuente(i, Centros()) <= PUENTE_LARGO_MAX;
    }

    // ^ Quita los puentes que ya no se sostienen
    public int QuitarPuentesRotos(IList<bool> fijas = null)
    {
        int quitados = 0;
        for (int i = 0; i < pilas.Count; i++)
            if (!PuenteValido(i) && (fijas == null || i >= fijas.Count || !fijas[i])) { pilas[i] = SinPuente(pilas[i]); quitados++; }
        return quitados;
    }

    public int Puentes()
    {
        int total = 0;
        foreach (string p in pilas) if (Puente(p) != "") total++;
        return total;
    }

    public NivelGenerado Clonar() => new NivelGenerado { pilas = new List<string>(pilas), espacios = new List<int>(espacios), pajaros = pajaros, nombre = nombre };

    // ^ Lee una línea: "Mn _4 vvn | RRA"
    public static NivelGenerado Leer(string linea)
    {
        NivelGenerado n = new NivelGenerado();
        string[] partes = linea.Split('#')[0].Split('|');
        int espacio = 0;
        foreach (string t in partes[0].Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries))
        {
            if (t[0] == '_') { espacio = int.Parse(t.Substring(1)); continue; }
            n.pilas.Add(t);
            n.espacios.Add(n.pilas.Count == 1 ? 0 : espacio);
            espacio = 0;
        }
        if (partes.Length > 1) n.pajaros = partes[1].Trim();
        if (partes.Length > 2) n.nombre = partes[2].Trim();
        return n;
    }

    public override string ToString()
    {
        StringBuilder s = new StringBuilder();
        for (int i = 0; i < pilas.Count; i++)
        {
            if (i > 0) s.Append(" _" + espacios[i] + " ");
            s.Append(pilas[i]);
        }
        return s + " | " + pajaros + (nombre.Length > 0 ? " | " + nombre : "");
    }

    public static float AnchoPila(string pila)
    {
        float ancho = 0;
        foreach (char c in SinPuente(pila)) ancho = System.Math.Max(ancho, AnchoPieza(c));
        return ancho;
    }

    public static float AltoPila(string pila)
    {
        float alto = 0;
        foreach (char c in SinPuente(pila)) alto += Alto(c);
        return alto;
    }

    public float Ancho()
    {
        float ancho = 0;
        for (int i = 0; i < pilas.Count; i++) ancho += AnchoPila(pilas[i]) + (i > 0 ? espacios[i] * PASO : 0);
        return ancho;
    }

    // ^ Centro de cada pila
    public List<float> Centros()
    {
        List<float> centros = new List<float>();
        float x = -Ancho() / 2;
        for (int i = 0; i < pilas.Count; i++)
        {
            if (i > 0) x += espacios[i] * PASO;
            float ancho = AnchoPila(pilas[i]);
            centros.Add(x + ancho / 2);
            x += ancho;
        }
        return centros;
    }

    public int Cerdos()
    {
        int total = 0;
        foreach (string p in pilas)
            for (int i = 0; i < p.Length; i++)
                if (EsCerdo(p[i]) || (EsCasita(p[i]) && !(i + 1 < p.Length && p[i + 1] == '-'))) total++;
        return total;
    }
}
