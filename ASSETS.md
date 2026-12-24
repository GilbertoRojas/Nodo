# Registro de recursos de Nodo

De dónde sale cada imagen, cada sonido y cada letra del juego. Si agregas algo, anótalo aquí el mismo día.

## Imágenes

Todas son originales del proyecto y se dibujan por código: cada script de `Herramientas/` genera una carpeta. Para cambiar una imagen se cambia el script y se vuelve a correr; así el juego entero conserva el mismo contorno, la misma luz y los mismos colores.

| Carpeta (en `Assets/_Project/Art/Resources`) | Qué contiene | Script |
|---|---|---|
| `Sil` | 8 cuerpos, 6 antenas y 6 miradas de Sil, en capas | `arte_sil.py` |
| `Ecos` | 6 ecos con su cara y el centinela | `arte_piezas.py` |
| `Piezas` | bocinas, motor, núcleo, salida, chispa, compuerta, muros, espejo y partículas | `arte_piezas.py` |
| `UI` | íconos, botones, cajas, sellos y joystick | `arte_interfaz.py` |
| `Marca` | logotipo | `arte_interfaz.py` |
| `Historia` | 11 láminas del inicio, el intermedio y el final | `arte_historia.py` |
| `Bitacora` | 16 tarjetas y la tarjeta cerrada | `arte_bitacora.py` |
| `Art/Iconos` y `Tienda` | ícono de la app, portada y capturas de la tienda | `arte_tienda.py` |

El campo de ondas no es una imagen: lo dibuja la tarjeta gráfica con `NodoCampo.shader` y la cuenta de `NodoOnda.hlsl`.

## Música y efectos

También son originales del proyecto y se sintetizan con `Herramientas/audio.py`: 5 piezas que se repiten sin corte (menú, capítulo 1, capítulo 2, jefe y final) y 31 efectos. El tono de las bocinas y la alarma del aro no son archivos: los genera `NodoSynth.cs` mientras juegas.

| Carpeta (en `Assets/_Project/Audio/Resources`) | Formato |
|---|---|
| `Musica` | OGG, estéreo, 44 100 Hz |
| `Sfx` | WAV, mono, 44 100 Hz |

## Letras

| Letra | Dónde se usa | Licencia |
|---|---|---|
| Fredoka (Bold y SemiBold) | títulos y botones | SIL Open Font License 1.1 (`Fredoka-OFL.txt`) |
| Poppins (Medium) | textos | SIL Open Font License 1.1 (`Poppins-OFL.txt`) |

Los archivos de licencia van junto a las letras, en `Art/Resources/Fuentes`.

## Cómo agregar un recurso

1. Dibújalo o genéralo y guárdalo en su carpeta. `NodoImporter.cs` le pone solo los ajustes de importación.
2. Cárgalo por nombre: `Res.Sprite("Piezas/chispa")`, `Res.World("Piezas/chispa", 1f)` o `Res.Clip("Sfx/sfx_chispa")`.
3. Anótalo en este archivo.
