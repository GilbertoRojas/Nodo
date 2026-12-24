![Nodo](Tienda/portada_1024x500.png)

# Nodo

Rompecabezas de acción en 2D donde el piso es un patrón de ondas de sonido. Controlas a Sil, una gota que vive del silencio: mueve las bocinas, afínalas y haz que las ondas se cancelen para abrirle camino hasta la máquina que no deja de rugir.

**Prueba tus reflejos, planeación, flexibilidad y memoria.** Para Android y Windows, sin internet, sin anuncios y sin compras.

| | |
|---|---|
| ![El camino lo haces tú](Tienda/captura_1.jpg) | ![Todo tiene su reflejo](Tienda/captura_4.jpg) |
| ![Aguanta la marea](Tienda/captura_6.jpg) | ![Arma tu propio Sil](Tienda/captura_8.jpg) |

## Qué trae

- 16 niveles en dos capítulos, con un jefe en el 8 y otro en el 16.
- Historia ilustrada al inicio, a la mitad y al final.
- Ecos, centinelas, chispas, compuertas, espejo, sonar y una ola que te persigue.
- Reto del día, Copia la onda, Adivina el silencio y Marea (sin fin).
- Taller para cambiar el cuerpo, la antena, la mirada, la estela y los colores de Sil, y la forma de los ecos.
- 16 tarjetas con la ciencia real de cada nivel.
- Colores para daltonismo, menos efectos, cámara lenta al ajustar y joystick del lado que prefieras.

## Controles

| | Celular | Computadora |
|---|---|---|
| Mover a Sil | arrastra el pulgar | WASD o flechas |
| Mover una bocina | tócala y arrástrala por su riel | clic y arrastrar |
| Tono | botones al tocar la bocina | teclas 1 a 4 |
| Desfase | botones al tocar la bocina | Q y E |
| Reiniciar y pausa | botones de arriba | R y Esc |

## Abrir el proyecto

1. Instala **Unity 6.6 (6000.6.0f1)** con Android Build Support.
2. Clona el repositorio y agrégalo en Unity Hub con **Add project from disk**.
3. Abre `Assets/_Project/Scenes/Game.unity` y dale Play.

Para compilar usa el menú **Nodo** de la barra de Unity: **2. Compilar APK** para probar en el celular o **3. Compilar AAB** para la tienda.

## Cómo está hecho

Cada bocina manda una onda. En cada punto se suman todas y se mide qué tan grande quedó la suma: cerca de 0 es silencio y cerca de 1 es ruido. Un shader hace esa cuenta en cada pixel para dibujar el campo, y C# la hace donde están Sil y los ecos.

| Carpeta de `Assets/_Project` | Qué hay |
|---|---|
| `Scripts/Core` | las reglas, sin nada de Unity: ondas, niveles, retos y el solver que comprueba que cada nivel se puede ganar |
| `Scripts/Gameplay` | Sil, ecos, bocinas, piezas, jefes y modos |
| `Scripts/UI` y `Scripts/App` | interfaz y pantallas, armadas por código |
| `Scripts/Audio` y `Scripts/Util` | música, efectos, sonido de las bocinas y guardado |
| `Scripts/Editor` | compilar, ver los niveles y el piloto que los juega solo |
| `Tests/EditMode` | pruebas automáticas (Window > General > Test Runner) |
| `Art` y `Audio` | dibujos, shaders, música y efectos |

Los dibujos y los sonidos se generan con los scripts de `Herramientas/`. El origen y la licencia de cada recurso está en [ASSETS.md](ASSETS.md).

## Más

- [Política de privacidad](docs/privacidad.md): el juego no recopila datos.
- [Ficha para Google Play](Tienda/ficha.md).

Un juego de **Gilberto Rojas Juárez**.
