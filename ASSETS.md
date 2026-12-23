# Registro de recursos de Nodo

Aquí está de dónde salió cada imagen y cada sonido del juego. Si agregas algo nuevo, ponle su fila desde ese momento.

## Imágenes del juego

Todas se dibujan por código para Nodo, con licencia propia.

| Carpeta | Archivos |
|---------|----------|
| Art/Resources | spr_sil, spr_bocina, spr_anillo, spr_eco, spr_salida, spr_motor, spr_particula, spr_marca, icon_app |
| Art/Resources/UI | ui_tono_1, ui_tono_2, ui_tono_3, ui_tono_4, ui_fase_menos, ui_fase_mas, ui_ojo, ui_candado, ui_siguiente, ui_repetir, ui_pista, ui_joystick_base, ui_joystick_perilla, ui_medidor, ui_medidor_fondo, ui_sello_on, ui_sello_off, ui_radar_fondo |
| Art/Resources/Habilidades | hab_espacial, hab_planeacion, hab_memoria, hab_ritmo, hab_flexibilidad, hab_control |
| Art/Resources/Modos | modo_historia, modo_copia, modo_adivina, modo_bitacora, modo_mente |
| Art/Resources/Bitacora | bit_01_silencio, bit_02_longitud, bit_03_interferencia, bit_04_zonas_muertas, bit_05_armonicos, bit_06_fase, bit_07_latido, bit_08_cancelacion, bit_bloqueada |
| Art/Resources/Marca | logo_nodo, key_art_nodo, cartel_nodo |

Se hacen con scripts de Python que usan figuras geométricas y la paleta del juego (5DCAA5, 285C50, D85A30, 378ADD, F1EFE8, FAC775 y fondo 111318). El ícono, el logo y la imagen principal usan el mismo cálculo de interferencia del juego para dibujar las franjas.

El logo, la imagen principal y el cartel usan la fuente Poppins, que tiene licencia SIL Open Font License y se puede usar en imágenes y en juegos.

## Sonidos

| Ref. | Archivo | Cómo se hizo | Licencia |
|------|---------|--------------|----------|
| S1 | sfx_paso | ruido filtrado y fade | propia |
| S2 | sfx_arrastre | ruido filtrado y fade | propia |
| S5 | sfx_bocina_afinada | tono seno | propia |
| S6 | sfx_eco_cerca | ruido y tono en bucle | propia |
| S7 | sfx_eco_reventado | ruido y fade | propia |

Todos son WAV de 44100 Hz, 16 bits, mono. S3 (aguante) y S8 (cancelación) no son archivos, los genera NodoSynth dentro del juego.

## Dónde viven los archivos dentro de Unity

Las imágenes están en Assets/_Project/Art/Resources y los sonidos en Assets/_Project/Audio/Resources/Sfx, para que el juego las cargue por nombre con Resources.Load. Por eso no necesita prefabs ni arrastrar imágenes a mano en el Inspector: al darle Play en la escena Game todo se arma por código.

Si agregas una imagen nueva, ponla en esa carpeta, regístrala aquí y cárgala con Res.Sprite("nombre").
