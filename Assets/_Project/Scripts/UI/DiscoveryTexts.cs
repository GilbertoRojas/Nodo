// Las ocho tarjetas de la Bitácora de descubrimientos. Cada una se abre la primera vez que se pasa
// su nivel y cuenta la física real que el jugador acaba de usar.
// Si cambias un texto aquí, cámbialo también en el documento de la capa cognitiva.
public static class DiscoveryTexts
{
    public static readonly string[] Images =
    {
        "Bitacora/bit_01_silencio", "Bitacora/bit_02_longitud", "Bitacora/bit_03_interferencia",
        "Bitacora/bit_04_zonas_muertas", "Bitacora/bit_05_armonicos", "Bitacora/bit_06_fase",
        "Bitacora/bit_07_latido", "Bitacora/bit_08_cancelacion"
    };

    public static readonly string[] Titles =
    {
        "El silencio también es sonido",
        "Graves largos, agudos cortos",
        "Dos fuentes, un patrón",
        "Los asientos sordos",
        "Los armónicos",
        "Cuestión de fase",
        "El latido",
        "Cancelación activa"
    };

    public static readonly string[] Bodies =
    {
        "Cuando dos ondas iguales se encuentran y una sube justo cuando la otra baja, se anulan. Se llama interferencia destructiva. Las franjas verdes del nivel son los lugares donde las ondas llegan al revés una de la otra. Pruébalo: en una tina con agua quieta, toca la superficie con dos dedos al mismo ritmo. Verás líneas donde el agua casi no se mueve.",
        "Cada tono tiene su longitud de onda, la distancia entre dos crestas. El sonido viaja a unos 343 metros por segundo, así que una nota de 110 Hz mide unos 3 metros y una de 440 Hz menos de 80 centímetros. Por eso el tono 1 de Nodo hace franjas anchas y el 4, delgadas. Pruébalo: golpea un tubo largo y uno corto. El largo suena más grave.",
        "En 1801 el científico inglés Thomas Young presentó la idea de que la luz hace interferencia, y en 1807 publicó el experimento de las dos rendijas: franjas de luz y sombra en la pared. Fue una prueba fuerte de que la luz es una onda. El mismo patrón aparece con agua, con sonido y con las dos bocinas de este nivel.",
        "En auditorios y salones hay lugares donde algunos tonos se oyen más bajo, porque el sonido directo y el que rebota en las paredes llegan desfasados y se cancelan. Por eso los ingenieros de acústica cuidan dónde van las paredes, el techo y las bocinas. Pruébalo: pon el mismo tono en dos bocinas y camina despacio frente a ellas. El volumen sube y baja.",
        "Una cuerda de guitarra vibra entera, en mitades, en tercios y en cuartos al mismo tiempo. Cada parte suena al doble, al triple o al cuádruple de la nota base. Los cuatro tonos de Nodo son justo eso, 110, 220, 330 y 440 Hz, y por eso combinan bien. Pruébalo: toca una cuerda al aire y rózala justo a la mitad. Suena una nota más aguda.",
        "La fase dice en qué parte de su vaivén va una onda. Si una bocina se conecta con los cables al revés, empuja el aire cuando la otra lo jala, y los graves casi desaparecen. En este nivel cambias la fase de 45 en 45 grados y las franjas se deslizan sin mover la bocina.",
        "Cuando dos notas casi iguales suenan juntas, el volumen sube y baja con un ritmo lento. Se llama batimiento y late tantas veces por segundo como la diferencia entre las dos frecuencias: 440 y 442 Hz laten dos veces por segundo. Los músicos afinan así, cuando el latido desaparece las notas son iguales. Pruébalo: abre dos generadores de tono, uno en 440 y otro en 442 Hz.",
        "Los audífonos con cancelación de ruido tienen micrófonos que escuchan el ruido de afuera y bocinas que producen la misma onda pero al revés. Funcionan mejor con ruidos graves y constantes, como el zumbido de un avión o de un motor. Es lo que acabas de hacer. Pruébalo: si tienes audífonos con cancelación, préndela y apágala junto a un ventilador."
    };

    public static readonly string[] Sources =
    {
        "Física básica de ondas",
        "Velocidad del sonido, 343 m/s a 20 °C (The Physics Factbook)",
        "APS News, Thomas Young",
        "Física básica de ondas",
        "Física básica de ondas",
        "Física básica de ondas",
        "Universidad de Sídney, diapasones y batimientos",
        "Digital Citizen, cómo funciona la cancelación"
    };
}
