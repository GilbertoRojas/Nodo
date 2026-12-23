

namespace Nodo.Core
{
    public struct EmitterState
    {
        public float X;
        public float Y;
        public int Harmonic;     // 1 a 4, es el tono
        public int PhaseStep;    // 0 a 7, cada paso son PI/4
        public float Amplitude;  // el volumen, normalmente 1
        public EmitterState(float x, float y, int harmonic, int phaseStep, float amplitude = 1f)
        {
            X = x; Y = y; Harmonic = harmonic; PhaseStep = phaseStep; Amplitude = amplitude;
        }
    }
}