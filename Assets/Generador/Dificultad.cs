using System.Collections.Generic;

// * Dificultad: qué tan difícil es un nivel (0 a 1) y qué reglas rompe
public static class Dificultad
{
    // ^ Cuánto protege cada pieza y cuánto aguanta cada cerdo
    static float Proteccion(char c) => c switch
    {
        'V' => 0.3f, 'M' => 0.6f, 'P' => 1f,
        'v' => 0.08f, 'm' => 0.15f, 'p' => 0.3f,
        _ => 0f
    };
    static float Armadura(char c) => c == 'k' ? 0.4f : c == 'r' ? 0.8f : 0f;
    public static float Poder(char p) => p == 'N' ? 1.4f : p == 'A' ? 1.1f : 1f;

    const float RADIO_TNT = 1.8f;

    // ^ Disparos que harían falta para limpiar el nivel
    public static float Costo(NivelGenerado n)
    {
        List<float> centros = n.Centros();
        float total = 0;
        for (int i = 0; i < n.pilas.Count; i++)
        {
            string pila = n.pilas[i];
            List<float> cerdos = new List<float>();
            for (int j = 0; j < pila.Length; j++)
            {
                char c = pila[j];
                if (NivelGenerado.EsCasita(c))
                {
                    char adentro = j + 1 < pila.Length ? pila[j + 1] : ' ';
                    if (adentro == '-') continue;
                    float encima = 0;
                    for (int k = j + 1; k < pila.Length; k++) encima += Proteccion(pila[k]);
                    cerdos.Add(0.5f + Proteccion(c) + encima * 0.5f + (adentro == '+' ? Armadura('k') : 0));
                }
                else if (NivelGenerado.EsCerdo(c)) cerdos.Add(0.5f + Armadura(c) + 0.08f * j);
            }
            if (cerdos.Count == 0) continue;

            float ayudaTnt = 0;
            for (int k = 0; k < n.pilas.Count; k++)
                if (k != i && n.pilas[k].Contains("T") && System.Math.Abs(centros[k] - centros[i]) < RADIO_TNT)
                    ayudaTnt += TntCubierta(n, k) ? 0.1f : 0.3f; // ! la TNT expuesta ayuda más

            cerdos.Sort();
            cerdos.Reverse();
            for (int k = 0; k < cerdos.Count; k++)
            {
                float costo = System.Math.Max(0.25f, cerdos[k] - ayudaTnt);
                total += k == 0 ? costo : 0.4f * costo; // ~ un buen tiro daña a toda la pila
            }
        }
        return total;
    }

    public static float Capacidad(NivelGenerado n)
    {
        float total = 0;
        foreach (char p in n.pajaros) total += Poder(p);
        return total;
    }

    // ^ 0,5 = disparos necesarios igual a pájaros
    public static float Calcular(NivelGenerado n)
    {
        float costo = Costo(n), capacidad = Capacidad(n);
        if (costo <= 0) return 0;
        if (capacidad <= 0) return 1;
        float razon = capacidad / costo;
        return 1f / (1f + razon * razon);
    }

    // ^ Explica en simple qué sube y qué baja la dificultad (globo del Generador)
    public static string Explicar(NivelGenerado n)
    {
        int normales = 0, casco = 0, rey = 0, enCasita = 0, piedra = 0, vidrio = 0, expuestas = 0, cubiertas = 0;
        for (int i = 0; i < n.pilas.Count; i++)
        {
            string pila = n.pilas[i];
            for (int j = 0; j < pila.Length; j++)
            {
                char c = pila[j];
                if (NivelGenerado.EsCasita(c) && !(j + 1 < pila.Length && pila[j + 1] == '-')) { enCasita++; if (j + 1 < pila.Length && pila[j + 1] == '+') casco++; }
                else if (c == 'n') normales++;
                else if (c == 'k') casco++;
                else if (c == 'r') rey++;
                if (char.ToLower(c) == 'p') piedra++;
                if (char.ToLower(c) == 'v') vidrio++;
            }
            if (pila.Contains("T")) { if (TntCubierta(n, i)) cubiertas++; else expuestas++; }
        }
        float costo = Costo(n), capacidad = Capacidad(n);
        string sube = "", baja = "";
        if (casco > 0) sube += "\n   - " + casco + (casco == 1 ? " cerdo con casco" : " cerdos con casco");
        if (rey > 0) sube += "\n   - el cerdo rey";
        if (enCasita > 0) sube += "\n   - " + enCasita + (enCasita == 1 ? " cerdo en casita" : " cerdos en casitas");
        if (piedra > 0) sube += "\n   - " + piedra + (piedra == 1 ? " pieza de piedra" : " piezas de piedra");
        if (cubiertas > 0) sube += "\n   - TNT tapada (" + cubiertas + "): ayuda poco";
        if (expuestas > 0) baja += "\n   - TNT a la vista (" + expuestas + ")";
        if (vidrio > 0) baja += "\n   - " + vidrio + (vidrio == 1 ? " pieza de vidrio" : " piezas de vidrio");
        if (normales > 0) baja += "\n   - " + normales + (normales == 1 ? " cerdo sin protección" : " cerdos sin protección");
        if (n.pajaros.Contains("N") || n.pajaros.Contains("A")) baja += "\n   - pájaros con poder (amarillo o negro)";
        return "<b>¿Por qué esta dificultad?</b>\nSe compara cuántos tiros harían falta (" + costo.ToString("0.0") + ") con la fuerza de los pájaros (" + capacidad.ToString("0.0") + ")." +
            (sube != "" ? "\n<color=#f99>La sube:</color>" + sube : "") + (baja != "" ? "\n<color=#9f9>La baja:</color>" + baja : "") +
            "\n<size=85%><color=#bbb>Más pájaros = más fácil</color></size>";
    }

    // ^ Dureza: materiales y cascos (0 a 1)
    public static float Dureza(NivelGenerado n)
    {
        float materiales = 0, cerdos = 0;
        int piezas = 0, total = 0;
        foreach (string pila in n.pilas)
            for (int j = 0; j < pila.Length; j++)
            {
                char c = char.ToLower(pila[j]);
                if (c == 'v' || c == 'm' || c == 'p') { materiales += c == 'v' ? 0f : c == 'm' ? 0.5f : 1f; piezas++; }
                if (NivelGenerado.EsCasita(pila[j]) && !(j + 1 < pila.Length && pila[j + 1] == '-')) { total++; if (j + 1 < pila.Length && pila[j + 1] == '+') cerdos++; }
                if (NivelGenerado.EsCerdo(c)) { total++; if (c != 'n') cerdos++; }
            }
        return 0.7f * (piezas > 0 ? materiales / piezas : 0) + 0.3f * (total > 0 ? cerdos / total : 0);
    }

    // ^ Tamaño: de 2 a 7 estructuras (0 a 1)
    public static float Tamano(NivelGenerado n)
    {
        int estructuras = 0;
        foreach (string pila in n.pilas)
            if (NivelGenerado.SinPuente(pila).Length > 0 && !NivelGenerado.EsCerdo(pila[0])) estructuras++;
        return System.Math.Clamp((estructuras - 2) / 5f, 0f, 1f);
    }

    // ^ Orden: qué tan simétrico es (0 a 1)
    public static float Orden(NivelGenerado n)
    {
        int pares = n.pilas.Count / 2;
        if (pares == 0) return 0;
        float suma = 0;
        for (int i = 0; i < pares; i++)
        {
            string a = n.pilas[i], b = n.pilas[n.pilas.Count - 1 - i];
            if (Markov.Forma(a) == Markov.Forma(b)) suma += 0.5f;
            if (Material(a) == Material(b)) suma += 0.5f;
        }
        return suma / pares;
    }

    // ^ Cerdos protegidos: en casita o en un hoyo (0 a 1)
    public static float Protegidos(NivelGenerado n)
    {
        float protegidos = 0;
        int cerdos = 0;
        for (int i = 0; i < n.pilas.Count; i++)
        {
            string pila = NivelGenerado.SinPuente(n.pilas[i]);
            for (int j = 0; j < pila.Length; j++)
                if (NivelGenerado.EsCasita(pila[j]) && !(j + 1 < pila.Length && pila[j + 1] == '-')) { cerdos++; protegidos++; }
            if (pila.Length == 0 || !NivelGenerado.EsCerdo(pila[pila.Length - 1])) continue;
            cerdos++;
            float alto = NivelGenerado.AltoPila(pila.Substring(0, pila.Length - 1));
            bool izq = i > 0 && NivelGenerado.AltoPila(n.pilas[i - 1]) > alto + 0.4f;
            bool der = i < n.pilas.Count - 1 && NivelGenerado.AltoPila(n.pilas[i + 1]) > alto + 0.4f;
            if (izq && der) protegidos += 0.7f;
        }
        return cerdos > 0 ? protegidos / cerdos : 0;
    }

    // ^ TNT cubierta: tiene piezas encima o vecinas más altas a ambos lados
    public static bool TntCubierta(NivelGenerado n, int i)
    {
        string pila = NivelGenerado.SinPuente(n.pilas[i]);
        int j = pila.IndexOf('T');
        if (j < 0) return false;
        if (j < pila.Length - 1 || n.pilas[i].Length > pila.Length) return true;
        float alto = NivelGenerado.AltoPila(pila);
        bool izq = i > 0 && NivelGenerado.AltoPila(n.pilas[i - 1]) > alto + 0.4f;
        bool der = i < n.pilas.Count - 1 && NivelGenerado.AltoPila(n.pilas[i + 1]) > alto + 0.4f;
        return izq && der;
    }

    // ^ Techos y puentes (0 a 1)
    public static float Techos(NivelGenerado n)
    {
        int techos = 0, estructuras = 0;
        foreach (string conPuente in n.pilas)
        {
            string pila = NivelGenerado.SinPuente(conPuente);
            if (pila.Length > 0 && NivelGenerado.EsCerdo(pila[pila.Length - 1])) pila = pila.Substring(0, pila.Length - 1);
            if (pila.Length == 0) continue;
            estructuras++;
            char tope = pila[pila.Length - 1];
            if (tope == '=' || tope == 'w' || tope == 't' || tope == '^') techos++;
            if (NivelGenerado.Puente(conPuente) != "") techos += 2; // ! un puente techa dos pilas
        }
        return estructuras > 0 ? System.Math.Min(1f, (float)techos / estructuras) : 0;
    }

    static char Material(string pila)
    {
        int v = 0, m = 0, p = 0;
        foreach (char c in NivelGenerado.SinPuente(pila)) { char x = char.ToLower(c); if (x == 'v') v++; else if (x == 'm') m++; else if (x == 'p') p++; }
        return p >= m && p >= v ? 'p' : m >= v ? 'm' : 'v';
    }

    // ^ Reglas de construcción: válido = 0 errores (rotas = qué regla se rompió)
    public static int Errores(NivelGenerado n, List<string> rotas = null)
    {
        if (n.pilas.Count == 0) { rotas?.Add("Faltan pilas: mínimo 3"); return 10; }
        int errores = 0;
        void Romper(string regla) { errores++; if (rotas != null && !rotas.Contains(regla)) rotas.Add(regla); }
        for (int i = 0; i < n.pilas.Count; i++)
        {
            string nombre = "Pila " + (i + 1) + ": ";
            if (!n.PuenteValido(i)) Romper(nombre + "el puente necesita dos pilas parejas y cercanas");
            string pila = NivelGenerado.SinPuente(n.pilas[i]);
            if (pila.Length == 0) { Romper(nombre + "está vacía"); continue; }
            bool hayCubo = false;
            for (int j = 0; j < pila.Length; j++)
            {
                char c = pila[j];
                if (NivelGenerado.EsCasita(c) && hayCubo) Romper(nombre + "la casita va en el suelo o sobre otra casita");
                if (NivelGenerado.EsCerdo(c) && j != pila.Length - 1) Romper(nombre + "el cerdo va arriba");
                if (NivelGenerado.EsModificador(c) && (j == 0 || !NivelGenerado.EsCasita(pila[j - 1]))) Romper(nombre + "pieza mal armada");
                if (NivelGenerado.EsForma(c) && (j == 0 || !NivelGenerado.EsCubo(pila[j - 1]))) Romper(nombre + "pieza mal armada");
                if (NivelGenerado.SoloArriba(c) && j != pila.Length - 1) Romper(nombre + "bolas y triángulos solo van arriba");
                if (NivelGenerado.EsCubo(c) || c == 'T') hayCubo = true;
            }
            if (NivelGenerado.AltoPila(pila) > NivelGenerado.ALTO_MAX) Romper(nombre + "es muy alta");
        }
        if (n.Ancho() > NivelGenerado.ANCHO_MAX) Romper("El nivel es muy ancho");
        if (n.pilas.Count < 3) Romper("Faltan pilas: mínimo 3");
        if (n.Cerdos() == 0) { Romper("Falta al menos un cerdo"); errores++; }
        if (n.pajaros.Length < 1 || n.pajaros.Length > NivelGenerado.MAX_PAJAROS) Romper("Debe haber de 1 a " + NivelGenerado.MAX_PAJAROS + " pájaros");
        int reyes = 0;
        foreach (string pila in n.pilas) foreach (char c in pila) if (c == 'r') reyes++;
        for (int k = 1; k < reyes; k++) Romper("Solo puede haber un cerdo rey");  // ! un solo rey por nivel
        return errores;
    }
}
