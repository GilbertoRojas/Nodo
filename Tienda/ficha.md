# Nodo en Google Play: textos, imágenes y respuestas

Todo lo que pide Play Console para publicar el juego. Copia y pega.

## 1. Textos de la ficha

**Nombre** (máximo 30 caracteres)

> Nodo: rompecabezas de ondas

**Descripción corta** (máximo 80)

> Prueba tus reflejos, planeación, flexibilidad y memoria con ondas de sonido.

**Descripción larga** (máximo 4,000)

```
¿Qué tan rápidos son tus reflejos? ¿Y tu memoria?

En Nodo el camino no existe: lo haces tú. Sil es una gota que vive del silencio, y debajo de su ciudad hay una máquina que no deja de rugir. Mueve las bocinas, cambia su tono y haz que las ondas choquen al revés. Donde se cancelan nace un canal de silencio, y por ahí puede pasar.

PON A TRABAJAR TU CABEZA
• Reflejos: cruza el ruido antes de que se cierre tu aro y corre de la ola.
• Planeación: decide qué bocina mover primero y con cuántos ajustes.
• Flexibilidad: cuando la regla cambia, cambia tu plan.
• Memoria: aprende el camino en un instante y recórrelo a oscuras.

QUÉ VAS A ENCONTRAR
• 16 niveles en dos capítulos, con dos jefes.
• Ecos que te oyen si pisas el ruido, centinelas, compuertas, espejos y una ola que te persigue.
• Un reto distinto cada día, igual para todos.
• Tres modos más: Copia la onda, Adivina el silencio y Marea, que no tiene fin.
• Un Taller para cambiar a Sil y a los ecos: cuerpos, antenas, miradas, estelas y colores.
• 16 tarjetas con la ciencia real de cada nivel, de los audífonos que cancelan ruido a los murciélagos.
• Una historia ilustrada con principio, sorpresa y final.

JUEGA A TU GUSTO
• Un pulgar mueve a Sil y el otro las bocinas.
• Sin internet, sin anuncios y sin compras.
• Colores para daltonismo, menos efectos, joystick del lado que prefieras y cámara lenta al ajustar.

Un juego de Gilberto Rojas.
```

**Tipo y categoría:** juego, Rompecabezas. **Precio:** gratis.
**Etiquetas:** elige de la lista las de rompecabezas, lógica y un solo jugador.
**Correo de contacto:** es obligatorio y se ve en la tienda. Conviene usar uno solo para el juego.
**Política de privacidad:** `https://github.com/GilbertoRojas/nodo/blob/main/docs/privacidad.md`

## 2. Imágenes (en esta carpeta)

| Archivo | Qué es | Lo que pide la tienda |
|---|---|---|
| `icono_512.png` | ícono | PNG de 512 x 512, hasta 1 MB |
| `portada_1024x500.png` | gráfico de funciones | 1024 x 500, sin transparencia |
| `captura_1.jpg` a `captura_8.jpg` | capturas de teléfono | de 2 a 8, en 16:9 y de 1920 x 1080 |

Las mismas capturas sirven para tabletas.

## 3. Contenido de la app

| Pregunta | Respuesta |
|---|---|
| Política de privacidad | el enlace de arriba |
| ¿Contiene anuncios? | No |
| Acceso a la app | todo está disponible sin iniciar sesión |
| Público objetivo | 13 a 15, 16 a 17 y 18 o más. Si marcas edades menores, aplican reglas extra para niños |
| Seguridad de los datos: ¿recopila o comparte datos? | No |
| ¿Es app de noticias, salud, finanzas o gobierno? | No |

La respuesta de seguridad de los datos es "No" porque el juego no manda nada y porque el menú Nodo apaga el diagnóstico de Unity, que viene prendido en los proyectos nuevos y sí manda datos. Si lo prendes en **Project Settings > Diagnostics**, esa respuesta cambia a "Sí" y hay que corregir la política de privacidad.

### Clasificación de contenido

Elige la categoría **Juego** y contesta con la verdad:

- Violencia: muy leve y de fantasía. Hay monstruos de caricatura y el personaje se deshace en partículas. Sin sangre ni armas.
- Miedo, sexo, groserías, drogas y apuestas: no.
- Los jugadores no hablan entre ellos ni comparten su ubicación.
- No hay compras digitales.

## 4. Pasos para publicar

1. Crea tu cuenta en <https://play.google.com/console>. Cuesta 25 dólares una sola vez, se paga con tarjeta y piden identificación.
2. En Unity crea tu firma: **Edit > Project Settings > Player > Android > Publishing Settings > Keystore Manager**. Guarda el archivo y la contraseña en dos lugares. Sin ellos no podrás actualizar el juego.
3. Compila con **Nodo > 3. Compilar AAB para Play Store**. Sale en `Compilados/Nodo.aab`.
4. En Play Console: **Create app**, paquete `com.gilberto.nodo`, español, juego, gratis.
5. Llena la ficha y el contenido de la app con este archivo.
6. Sube el `.aab` a una **prueba cerrada**. Si tu cuenta es personal y nueva, necesitas 12 personas que acepten la invitación y sigan inscritas 14 días seguidos.
7. Pide acceso a producción. Google suele tardar unos 7 días en contestar.
8. Publica en producción.

Para cada versión nueva sube `VersionCode` en `Assets/_Project/Scripts/Editor/NodoSetup.cs`.
