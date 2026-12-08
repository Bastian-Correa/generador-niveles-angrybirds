using UnityEngine;

// * PiezasNivel: los prefabs para armar los niveles generados
[CreateAssetMenu(menuName = "Generador/Piezas del nivel")]
public class PiezasNivel : ScriptableObject
{
    public GameObject casitaVidrio, casitaMadera, casitaPiedra;
    public GameObject cuboVidrio, cuboMadera, cuboPiedra;
    public GameObject tablaVidrio, tablaMadera, tablaPiedra;
    public GameObject anchoVidrio, anchoMadera, anchoPiedra;
    public GameObject bolaVidrio, bolaMadera, bolaPiedra;
    public GameObject triVidrio, triMadera, triPiedra;
    public GameObject marcoVidrio, marcoMadera, marcoPiedra;
    public GameObject triHuecoVidrio, triHuecoMadera, triHuecoPiedra;
    public GameObject tnt;
    public GameObject cerdo, cerdoCasco, cerdoRey;

    public GameObject Prefab(char c) => c switch
    {
        'V' => casitaVidrio, 'M' => casitaMadera, 'P' => casitaPiedra,
        'v' => cuboVidrio, 'm' => cuboMadera, 'p' => cuboPiedra,
        'T' => tnt,
        'n' => cerdo, 'k' => cerdoCasco, 'r' => cerdoRey,
        _ => null
    };

    public GameObject Prefab(char c, char forma) => (forma, c) switch
    {
        ('=', 'v') => tablaVidrio, ('=', 'm') => tablaMadera, ('=', 'p') => tablaPiedra,
        ('w', 'v') => anchoVidrio, ('w', 'm') => anchoMadera, ('w', 'p') => anchoPiedra,
        ('o', 'v') => bolaVidrio, ('o', 'm') => bolaMadera, ('o', 'p') => bolaPiedra,
        ('t', 'v') => triVidrio, ('t', 'm') => triMadera, ('t', 'p') => triPiedra,
        ('q', 'v') => marcoVidrio, ('q', 'm') => marcoMadera, ('q', 'p') => marcoPiedra,
        ('^', 'v') => triHuecoVidrio, ('^', 'm') => triHuecoMadera, ('^', 'p') => triHuecoPiedra,
        _ => Prefab(c)
    };
}
