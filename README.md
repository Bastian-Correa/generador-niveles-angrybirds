# Generador de niveles Angry Birds (Tarea 3, IA y PCG)

Herramienta de diseño de niveles con **iniciativa mixta** dentro de un juego tipo Angry Birds hecho en Unity.
La máquina propone niveles completos y la persona elige, fija, edita, juega o los deja probar a un bot.

- **Aprendizaje (PCG-ML):** cadena de Markov entrenada con 580 niveles reales que arma cada pila del nivel.
- **Búsqueda (SB-PCG):** algoritmo genético que lleva el nivel a la dificultad pedida, respetando las reglas de construcción y una prueba de física.
- **Iniciativa mixta:** 3 propuestas, fijar y editar pilas, pedir otra pila o una sugerencia a la IA, y *Me gusta* / *No me gusta* para que el genético aprenda los gustos de la persona.

Jugar en el navegador: [Itch.io](https://bastiancorreautalca.itch.io/generador-niveles-angrybirds)

## Cómo abrirlo

1. Instalar Unity **6000.3.6f1**.
2. Clonar el repositorio y abrirlo en Unity Hub (*Add project from disk*).
3. Abrir la escena `Assets/Scenes/Menu`, dar Play y entrar a **Generador de niveles**.

## Controles del generador

El botón **?** (abajo a la izquierda) o la tecla **H** muestran estos controles y las reglas dentro del juego.

| Acción | Control |
|---|---|
| Generar 3 propuestas | botón Generar o **G** |
| Elegir propuesta | botones Opción 1-3 o **1**, **2**, **3** |
| Dificultad objetivo | deslizador (fácil a difícil) |
| Elegir una pila para editarla | clic izquierdo sobre la pila (otro clic la suelta) |
| Editar la pila elegida | botones Mover, + Cubo, + Casita, Quitar pieza, Material, Forma, Puente, Cerdo; flechas o arrastrar para moverla; **Supr** la borra. Quitar pieza y Material cambian solo la pieza elegida (sin pieza elegida, la de arriba o toda la pila) |
| Cambiar una pieza | rueda del mouse sobre la pieza: material (con **Shift**: forma) |
| Deshacer / copiar la pila | botón Deshacer o **Ctrl+Z** (hasta 20 cambios) / **Ctrl+D** |
| Sugerencia de la IA | botón ¿Qué cambio? o **S**: marca el cambio de una pila que más acerca el nivel a la dificultad buscada; otra vez lo aplica |
| ¿Por qué esta dificultad? ¿Qué regla falta? | pasar el mouse por el recuadro de arriba |
| Fijar / soltar la pila elegida | botón Fijar o **F** (al regenerar se respeta) |
| Pedir otra pila a la IA | botón Otra pila (IA) o clic derecho sobre la pila |
| Agregar una pila | botón + Pila nueva |
| Pájaros | clic en un ícono lo quita; los botones de colores agregan; Pájaros aleatorios los deja al genético |
| Ver métricas del nivel | **I** |
| Me gusta / No me gusta | botones bajo la pregunta "¿Qué te pareció la propuesta?"; **Ver mis gustos** abre la escena para revisarlos, borrarlos, cambiarlos de lista o editarlos |
| Jugar el nivel | botón Jugar o **J** (al salir vuelve al generador) |
| Probar con el bot | ícono del bot: "Probar este nivel" o "Probar 30 niveles" (**F10**); Intentos (1 a 5) y Velocidad (x1, x2, x4) |
| Guardar | botón Guardar: pide un nombre, queda en *Niveles creados* y la cadena aprende de él (se pueden borrar desde *Niveles creados*) |
| Mover la vista | **A** / **D** |
| Volver al menú | **Esc** |
| Experimentos del informe | **F9**, solo en el editor (escribe CSV en `Experimentos/`) |

Dentro de un nivel: **P** o **Esc** pausa, **R** reinicia y **B** prende o apaga el bot.

## Dónde está el código

- `Assets/Generador/`: todo lo de la tarea (`Markov.cs`, `Genetico.cs`, `Dificultad.cs`, `Generador.cs`, `NivelGenerado.cs` y los datos de entrenamiento en `Datos/`).
- `Assets/Scripts/Juego/Tirador.cs`: el bot que juega (prueba de resolución).
- `Assets/Scripts/`: el resto del juego.

## Derechos de autor

Proyecto académico sin fines de lucro. *Angry Birds*, sus personajes, sprites y sonidos son propiedad de Rovio Entertainment; se usan solo como referencia para este trabajo de curso.
