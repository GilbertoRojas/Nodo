namespace Nodo.Core
{
    // Una pieza del Taller: su nombre en pantalla, el archivo de su imagen y cuántas chispas cuesta (0 = ya es tuya).
    public struct Item
    {
        public string Name, File;
        public int Price;
        public Item(string name, string file, int price) { Name = name; File = file; Price = price; }
    }

    // Todo lo que se puede cambiar en el Taller. Se paga con chispas que se ganan jugando, nunca con dinero.
    public static class Catalog
    {
        public const int Body = 0, Antenna = 1, Eyes = 2, Trail = 3, Echo = 4;
        public const int Categories = 5;
        public static readonly string[] CategoryNames = { "Cuerpo", "Antena", "Mirada", "Estela", "Ecos" };

        public static readonly Item[][] Items =
        {
            new[]
            {
                new Item("Gota", "gota", 0), new Item("Semilla", "semilla", 30), new Item("Luna", "luna", 30), new Item("Nube", "nube", 40),
                new Item("Hongo", "hongo", 40), new Item("Campana", "campana", 50), new Item("Estrella", "estrella", 60), new Item("Cristal", "cristal", 60)
            },
            new[]
            {
                new Item("Diapasón", "diapason", 0), new Item("Hojas", "hojas", 20), new Item("Resortes", "resortes", 30),
                new Item("Pluma", "pluma", 30), new Item("Audífonos", "audifonos", 40), new Item("Corona", "corona", 50)
            },
            new[]
            {
                new Item("Curiosa", "curiosa", 0), new Item("Serena", "serena", 10), new Item("Feliz", "feliz", 10),
                new Item("Valiente", "valiente", 20), new Item("Cíclope", "ciclope", 30), new Item("Visor", "visor", 40)
            },
            new[]
            {
                new Item("Polvo", "polvo", 0), new Item("Burbujas", "burbujas", 20), new Item("Ondas", "ondas", 30),
                new Item("Notas", "notas", 30), new Item("Destellos", "destellos", 40)
            },
            new[]
            {
                new Item("Estática", "estatica", 0), new Item("Espina", "espina", 20), new Item("Medusa", "medusa", 30),
                new Item("Engrane", "engrane", 30), new Item("Cometa", "cometa", 40), new Item("Máscara", "mascara", 40)
            }
        };

        // Los colores son libres. En hexadecimal para que Core no dependa de Unity.
        public static readonly string[] BodyColors = { "F6F1E6", "7CF0C8", "FFC857", "FF8FB1", "8BD3FF", "B79CFF", "C6F26A", "FF6B5E", "FFB26B", "9AA6BF" };
        public static readonly string[] AntennaColors = { "FF7A59", "FFC857", "5DE0E6", "2F7D4F", "E4572E", "8A5CF0", "F6F1E6", "2B2D42", "FF5FA2", "46D0A6" };
        public static readonly string[] EchoColors = { "FF6B4A", "D65CFF", "FF4F7B", "FFB020", "6B7CFF", "39C98E", "E8E3DA", "4A4F66" };

        public static int TotalPrice()
        {
            int n = 0;
            foreach (Item[] c in Items) foreach (Item i in c) n += i.Price;
            return n;
        }
    }

    // Cuántas chispas da cada cosa.
    public static class Rewards
    {
        public const int NewSeal = 10;         // cada sello que no tenías
        public const int FirstClear = 10;      // pasar un nivel por primera vez
        public const int Challenge = 5;
        public const int Daily = 15;
        public const int BlindClear = 10;
        public const int PredictGood = 10;     // 12 o más de 15 en Adivina el silencio

        // Marea: una chispa de moneda por cada tres recogidas, con un tope por partida.
        public static int Tide(int score) { int n = score / 3; return n > 20 ? 20 : n; }

        // Lo que ya se había ganado en la versión 1, para no empezar de cero.
        public static int FromProgress(int seals, int clears) { return seals * NewSeal + clears * FirstClear; }

        // Todo lo que da la historia completa.
        public static int StoryTotal(int levels) { return levels * (3 * NewSeal + FirstClear); }
    }
}
