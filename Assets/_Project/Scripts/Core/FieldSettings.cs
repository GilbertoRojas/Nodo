

namespace Nodo.Core
{
    public enum FieldBand { Node, Edge, Antinode }
    public class FieldSettings
    {
        public float BaseWavelength = 6f;  // longitud de onda del tono 1, en unidades
        public float BeatHz = 0.35f;       // frecuencia visual del tono 1, define el latido
        public float NodeMax = 0.25f;      // debajo de esto es nodo, silencio
        public float EdgeMax = 0.45f;      // debajo de esto es borde, casi silencio
    }
}