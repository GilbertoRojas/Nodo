// Las dieciséis tarjetas de la Bitácora. Cada una se abre la primera vez que se pasa su nivel
// y cuenta la física real que el jugador acaba de usar, con algo para probar en casa.
public static class DiscoveryTexts
{
    public static readonly string[] Images =
    {
        "bit_01_silencio", "bit_02_longitud", "bit_03_interferencia", "bit_04_zonas_muertas", "bit_05_armonicos", "bit_06_fase", "bit_07_latido", "bit_08_cancelacion",
        "bit_09_doppler", "bit_10_chladni", "bit_11_microfono", "bit_12_espejo", "bit_13_ranas", "bit_14_murcielago", "bit_15_supersonico", "bit_16_resonancia"
    };

    public static readonly string[] Titles =
    {
        "El silencio también es sonido", "Graves largos, agudos cortos", "Dos fuentes, un patrón", "Los asientos sordos",
        "Los armónicos", "Cuestión de fase", "El latido", "Cancelación activa",
        "El efecto Doppler", "Dibujos de arena", "Máquinas que oyen", "El eco y su espejo",
        "Las ranas se turnan", "Ver con los oídos", "Más rápido que el sonido", "Resonancia"
    };

    public static readonly string[] Bodies =
    {
        "Cuando dos ondas iguales se encuentran y una sube justo cuando la otra baja, se anulan. Se llama interferencia destructiva. Los canales del nivel son los lugares donde las ondas llegan al revés una de la otra.",
        "Cada tono tiene su longitud de onda, la distancia entre dos crestas. El sonido viaja a unos 343 metros por segundo, así que una nota de 110 Hz mide unos 3 metros y una de 440 Hz menos de 80 centímetros. Por eso el tono 1 de Nodo hace canales anchos y el 4, delgados.",
        "En 1801 el científico inglés Thomas Young presentó la idea de que la luz hace interferencia, y en 1807 publicó el experimento de las dos rendijas: franjas de luz y sombra en la pared. El mismo patrón aparece con agua, con sonido y con las bocinas de este nivel.",
        "En auditorios y salones hay lugares donde algunos tonos se oyen más bajo, porque el sonido directo y el que rebota en las paredes llegan desfasados y se cancelan. Por eso los ingenieros de acústica cuidan dónde van las paredes, el techo y las bocinas.",
        "Una cuerda de guitarra vibra entera, en mitades, en tercios y en cuartos al mismo tiempo. Cada parte suena al doble, al triple o al cuádruple de la nota base. Los cuatro tonos de Nodo son justo eso, 110, 220, 330 y 440 Hz, y por eso combinan bien.",
        "La fase dice en qué parte de su vaivén va una onda. Si una bocina se conecta con los cables al revés, empuja el aire cuando la otra lo jala, y los graves casi desaparecen. En este nivel cambias la fase de 45 en 45 grados y los canales se deslizan sin mover la bocina.",
        "Cuando dos notas casi iguales suenan juntas, el volumen sube y baja con un ritmo lento. Se llama batimiento y late tantas veces por segundo como la diferencia entre las dos frecuencias. Los músicos afinan así: cuando el latido desaparece, las notas son iguales.",
        "Los audífonos con cancelación de ruido tienen micrófonos que escuchan el ruido de afuera y bocinas que producen la misma onda, pero al revés. Funcionan mejor con ruidos graves y constantes, como el zumbido de un avión o de un motor. Es lo que acabas de hacer.",
        "Cuando lo que suena se mueve, sus ondas se amontonan adelante y se estiran atrás. Por eso una ambulancia se oye más aguda cuando viene y más grave cuando ya pasó. Christian Doppler lo explicó en 1842. Hoy los radares de velocidad usan el mismo efecto.",
        "Si pones arena en una placa de metal y la haces vibrar, los granos brincan hasta juntarse donde la placa no se mueve: en los nodos. Ernst Chladni publicó estos dibujos en 1787. Las chispas de este nivel hacen lo mismo: se quedan donde no hay vibración.",
        "Un micrófono convierte la vibración del aire en electricidad, y un circuito compara qué tan fuerte es con un límite. Así funcionan las luces que prenden con un aplauso, o al revés, los aparatos que se activan cuando todo se calla, como esta compuerta.",
        "Cuando el sonido choca con una pared dura, rebota como si viniera de otra fuente igual del otro lado: su reflejo. Los ingenieros usan esa idea para calcular cómo sonará un salón. Para oír un eco separado, la pared debe estar a unos 17 metros o más.",
        "Los machos de la rana arborícola japonesa alternan sus cantos con los de su vecina: cuando una calla, canta la otra, y así ninguna tapa a la otra. Un equipo de investigadores lo comprobó de noche en los arrozales, con aparatos que prendían una luz al oír un canto.",
        "Los murciélagos gritan tan agudo que no los oímos y escuchan el eco para saber qué hay enfrente. Donald Griffin y Robert Galambos lo demostraron en Harvard hacia 1940. Los submarinos y los ecógrafos de los hospitales usan la misma idea.",
        "A 20 °C el sonido avanza a unos 1235 kilómetros por hora. Si un avión lo rebasa, sus ondas ya no pueden adelantársele: se amontonan en un cono que lo sigue y al pasar se oye un estampido. Desde la tierra suena como un trueno.",
        "Todo objeto tiene una frecuencia a la que le gusta vibrar. Si lo empujas justo a ese ritmo, cada empujón suma y el movimiento crece mucho. Así se impulsa un columpio, y así una voz muy fuerte, en la nota exacta, puede romper una copa de cristal."
    };

    public static readonly string[] Tries =
    {
        "en una tina con agua quieta, toca la superficie con dos dedos al mismo ritmo. Verás líneas donde el agua casi no se mueve.",
        "golpea un tubo largo y uno corto. El largo suena más grave.",
        "mira un foco lejano por la rendija que queda entre dos dedos casi cerrados. Verás líneas finas de luz y sombra.",
        "pon el mismo tono en dos bocinas y camina despacio frente a ellas. El volumen sube y baja.",
        "toca una cuerda de guitarra al aire y rózala justo a la mitad. Suena una nota más aguda.",
        "junta dos bocinas iguales cara a cara y cambia los cables de una. El sonido se adelgaza.",
        "abre dos generadores de tono, uno en 440 y otro en 442 Hz. Se oyen dos latidos por segundo.",
        "si tienes audífonos con cancelación, préndela y apágala junto a un ventilador.",
        "graba un coche que pase tocando el claxon y escucha cómo baja la nota al pasar.",
        "tensa plástico sobre un tazón, echa sal encima y canta fuerte cerca. La sal hace figuras.",
        "habla cerca de una bolsa de papel inflada que tengas en las manos. Sentirás tu voz vibrar.",
        "aplaude frente a un muro grande, lejos, y aléjate hasta que oigas dos aplausos.",
        "en una noche de lluvia, escucha a los grillos o a las ranas y fíjate si se turnan.",
        "cierra los ojos y chasquea la lengua frente a una pared y luego frente a una puerta abierta. Suena distinto.",
        "en una tormenta, cuenta los segundos entre el rayo y el trueno. Cada tres son como un kilómetro.",
        "moja tu dedo y pásalo por la orilla de una copa con agua. Canta en su propia nota."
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
        "Digital Citizen, cómo funciona la cancelación",
        "Física básica de ondas",
        "APS News, This Month in Physics History: Chladni",
        "Física básica de ondas",
        "Física básica de ondas",
        "Aihara y otros, Scientific Reports, 2014 (RIKEN)",
        "Griffin y Galambos, Journal of Experimental Zoology, 1941",
        "Velocidad del sonido, 343 m/s a 20 °C (The Physics Factbook)",
        "Física básica de ondas"
    };
}
