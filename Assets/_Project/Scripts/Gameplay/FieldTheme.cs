using UnityEngine;

// Los colores de cada zona del juego. El silencio siempre es liso y claro, y el ruido siempre son puntos sobre oscuro,
// así que se distinguen aunque alguien no vea bien los colores.
public class FieldTheme
{
    public string Name;
    public Color Core, Node, Deep, Edge;       // silencio, del centro a la orilla
    public Color Dark, Mid, Hot, Crest;        // ruido, de calmado a fuerte
    public Color Line;                         // la línea de la orilla
    public Color Wall;                         // muros
    public Color Exit;                         // la salida, siempre de un color que resalte del canal

    static Color H(string h) { Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c; }

    static FieldTheme Make(string name, string core, string node, string deep, string edge, string dark, string mid, string hot, string crest, string line, string wall)
    {
        return new FieldTheme { Name = name, Core = H(core), Node = H(node), Deep = H(deep), Edge = H(edge), Dark = H(dark), Mid = H(mid), Hot = H(hot), Crest = H(crest), Line = H(line), Wall = H(wall), Exit = name == "Ámbar" ? H("8FE3FF") : H("FFC857") };
    }

    static readonly FieldTheme[] all =
    {
        Make("Brasa",   "BEFFE4", "46D0A6", "0E5C54", "103438", "260C12", "962E1C", "FF843C", "FFD88C", "B0FFE4", "66718A"),
        Make("Coral",   "C8F6FF", "42BAEC", "104E82", "102A4E", "28081C", "9C1A3E", "FF5460", "FFC4AA", "AAECFF", "6E6A92"),
        Make("Violeta", "ECFFBE", "96E254", "2C6834", "18362C", "1C0A30", "622496", "D65CFF", "FFC4FF", "E0FFAA", "7A6A96"),
        Make("Ámbar",   "FFFAE1", "FFD682", "785428", "3A2C2C", "0A0C22", "222C78", "4A78FF", "B4DCFF", "FFF0BE", "5E6C96")
    };

    public static int Count { get { return all.Length; } }

    // Con la paleta para daltonismo todas las zonas usan ámbar y azul, el par más fácil de distinguir.
    public static bool ColorSafe;

    public static FieldTheme Get(int i) { return all[ColorSafe ? 3 : Mathf.Clamp(i, 0, all.Length - 1)]; }
}
