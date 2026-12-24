// Los textos de cada nivel: una línea de la historia y cómo se juega, para celular y para computadora.
public static class LevelTexts
{
    public static readonly string[] Story =
    {
        "El silencio abre una grieta. Sil se asoma.",
        "El rugido baja por el pasillo.",
        "Dos bocinas viejas se pelean en lo oscuro.",
        "Alguien dejó rieles aquí abajo. Todavía corren.",
        "Dos bocinas graves. Los canales quedan lejísimos.",
        "Algo más vive en el ruido. Son los ecos.",
        "El piso late, como si respirara.",
        "Ahí está. El motor.",
        "Debajo del motor, todo se mueve solo.",
        "Quedan chispas de silencio. Sil puede llevárselas.",
        "Una puerta que escucha.",
        "Este muro devuelve todo lo que oye.",
        "Se turnan. Nunca se callan las dos.",
        "Aquí no llega la luz. Solo el pulso.",
        "El núcleo ya sabe que Sil viene.",
        "El corazón del ruido."
    };

    static readonly string[] touch =
    {
        "Arrastra el pulgar para moverte. Camina por el canal de luz: ahí hay silencio.",
        "En los puntos hay ruido y tu aro se llena. Cruza rápido y descansa en el canal.",
        "La orilla oscura del canal también te cuida, pero ahí caminas más lento.",
        "Toca la bocina ámbar y arrástrala por su riel. El otro pulgar mueve a Sil.",
        "Toca una bocina y súbele el tono: mientras más agudo, más juntos quedan los canales.",
        "Las flechas moradas cambian el desfase: el canal se corre sin mover la bocina.",
        "Con tonos distintos el piso late. Espera tu momento y cruza.",
        "Pon una bocina encima del motor, con su mismo tono y desfase contrario: 180°.",
        "La bocina violeta se mueve sola. Súbete al canal y deja que te lleve.",
        "Junta las tres chispas y se abre la salida. Cuidado con el centinela.",
        "La compuerta se abre mientras su oído esté en silencio. Llévale un canal.",
        "Al mover la bocina, su reflejo se mueve al revés.",
        "Las bocinas coral se turnan. Pásate al otro canal justo en el cambio.",
        "El sonar te enseña el camino un instante. Memorízalo y camina.",
        "¡Corre! No dejes que te alcance la ola.",
        "Bocina encima del núcleo, mismo tono y desfase contrario. ¡Ojo, cambia de voz!"
    };

    static readonly string[] desktop =
    {
        "Muévete con WASD o las flechas. Camina por el canal de luz: ahí hay silencio.",
        null, null,
        "Arrastra la bocina ámbar por su riel con el ratón.",
        "Haz clic en una bocina y sube su tono con las teclas 1 a 4: más agudo, canales más juntos.",
        "Q y E cambian el desfase: el canal se corre sin mover la bocina.",
        null, null, null, null, null, null, null, null, null, null
    };

    public static string Hint(int level, bool isTouch) { return !isTouch && desktop[level] != null ? desktop[level] : touch[level]; }

    // Qué te sacó del nivel y cómo evitarlo.
    public static string Cause(string cause)
    {
        switch (cause)
        {
            case "eco": return "Te alcanzó un eco. Mientras más ruido pisas, de más lejos te oye: quédate al centro del canal.";
            case "centinela": return "El centinela siempre hace la misma ronda. Espera a que pase.";
            case "ola": return "Te alcanzó la ola. No te detengas.";
            default: return "Se llenó tu aro. Descansa en el canal antes de volver a cruzar.";
        }
    }
}
