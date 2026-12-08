using System.Collections.Generic;
using UnityEngine;

// * Constructor: arma en la escena un NivelGenerado
public static class Constructor
{
    static readonly Vector3 POSICION = new Vector3(6.5f, -3.78f, 0);
    const float ESCALA = 1.2f;
    const float IZQUIERDA_MIN = 2.5f; // ~ borde izquierdo mínimo

    // ^ Dónde queda el centro de cada pieza sobre lo que tiene abajo
    static float Centro(char c) => c switch
    {
        'n' => 0.289f, 'k' => 0.317f, 'r' => 0.575f, // ~ radio del collider x escala del cerdo
        'T' => 0.236f,
        _ => NivelGenerado.EsCasita(c) ? 0f : 0.2425f
    };

    // ^ fisica = false: solo para mirar (el generador)
    public static Nivel Construir(NivelGenerado n, PiezasNivel piezas, bool fisica, out List<List<GameObject>> pilas)
    {
        GameObject raiz = new GameObject("NivelGenerado");
        raiz.transform.position = POSICION + Vector3.right * Mathf.Max(0, IZQUIERDA_MIN - (POSICION.x - n.Ancho() * ESCALA / 2));
        raiz.transform.localScale = new Vector3(ESCALA, ESCALA, 1);

        Nivel nivel = raiz.AddComponent<Nivel>();
        nivel.pajaros = new TipoPajaro[n.pajaros.Length];
        for (int i = 0; i < n.pajaros.Length; i++)
            nivel.pajaros[i] = n.pajaros[i] == 'N' ? TipoPajaro.Negro : n.pajaros[i] == 'A' ? TipoPajaro.Amarillo : TipoPajaro.Rojo;
        nivel.dosEstrellas = n.Cerdos() * 5000 + 8000;
        nivel.tresEstrellas = n.Cerdos() * 5000 + 18000;

        pilas = new List<List<GameObject>>();
        List<float> centros = n.Centros();
        List<float> topes = new List<float>();
        for (int i = 0; i < n.pilas.Count; i++)
        {
            List<GameObject> pila = new List<GameObject>();
            float y = 0;
            float baseCasita = 0;
            string texto = NivelGenerado.SinPuente(n.pilas[i]);
            for (int j = 0; j < texto.Length; j++)
            {
                char c = texto[j];
                if (NivelGenerado.EsForma(c)) continue;
                if (NivelGenerado.EsModificador(c) && pila.Count > 0)
                {
                    Transform adentro = pila[pila.Count - 1].transform.Find("Cerdo");
                    if (adentro != null) Object.DestroyImmediate(adentro.gameObject);
                    if (c == '+')
                    {
                        Vector3 lugar = raiz.transform.TransformPoint(new Vector3(centros[i], baseCasita + Centro('k'), 0));
                        pila.Add(Object.Instantiate(piezas.cerdoCasco, lugar, piezas.cerdoCasco.transform.rotation, raiz.transform));
                    }
                    continue;
                }
                char forma = j + 1 < texto.Length && NivelGenerado.EsForma(texto[j + 1]) ? texto[j + 1] : ' ';
                GameObject prefab = piezas.Prefab(c, forma);
                if (prefab == null) continue;
                baseCasita = y;
                float alto = NivelGenerado.AltoEn(texto, j);
                Vector3 donde = raiz.transform.TransformPoint(new Vector3(centros[i], y + (forma == ' ' ? Centro(c) : alto / 2), 0));
                GameObject pieza = Object.Instantiate(prefab, donde, prefab.transform.rotation, raiz.transform); // ! nace en su lugar: mover el Transform después despierta la física
                y += alto + 0.0025f; // ~ apenas separadas: así parten dormidas
                pila.Add(pieza);
            }
            pilas.Add(pila);
            topes.Add(y);
        }

        // ^ Puentes: tabla estirada entre dos pilas
        for (int i = 0; i + 1 < n.pilas.Count; i++)
        {
            string puente = NivelGenerado.Puente(n.pilas[i]);
            if (puente == "" || !n.PuenteValido(i)) continue;
            float izq = centros[i] - NivelGenerado.AnchoTope(n.pilas[i]) / 2, der = centros[i + 1] + NivelGenerado.AnchoTope(n.pilas[i + 1]) / 2;
            float y = Mathf.Max(topes[i], topes[i + 1]);
            GameObject prefab = piezas.Prefab(puente[0], '=');
            Vector3 donde = raiz.transform.TransformPoint(new Vector3((izq + der) / 2, y + NivelGenerado.ALTO_TABLA / 2, 0));
            // ! se estira dentro de un padre apagado para que nazca dormida
            GameObject apagado = new GameObject("Estirar");
            apagado.SetActive(false);
            GameObject tabla = Object.Instantiate(prefab, donde, prefab.transform.rotation, apagado.transform);
            Vector3 escala = Vector3.Scale(prefab.transform.localScale, raiz.transform.localScale);
            tabla.transform.localScale = new Vector3(escala.x * (der - izq) / NivelGenerado.AnchoPieza('='), escala.y, escala.z);
            tabla.transform.SetParent(raiz.transform, true);
            Object.DestroyImmediate(apagado);
            pilas[i].Add(tabla);
            if (puente.Length > 1)
            {
                GameObject cerdo = piezas.Prefab(puente[1], ' ');
                Vector3 arriba = raiz.transform.TransformPoint(new Vector3((izq + der) / 2, y + NivelGenerado.ALTO_TABLA + 0.0025f + Centro(puente[1]), 0));
                pilas[i].Add(Object.Instantiate(cerdo, arriba, cerdo.transform.rotation, raiz.transform));
            }
        }

        if (!fisica)
            foreach (Rigidbody2D rb in raiz.GetComponentsInChildren<Rigidbody2D>()) rb.simulated = false;
        return nivel;
    }
}
