namespace Nodo.Core
{
    // Datos de un nivel, sin nada de Unity. Así se pueden probar con el solver en EditMode.
    // El mundo va de -8 a 8 en X y de -4.5 a 4.5 en Y.

    public struct WallDef
    {
        public float X, Y, W, H; // centro y tamaño
        public WallDef(float x, float y, float w, float h) { X = x; Y = y; W = w; H = h; }
        public bool Contains(float px, float py, float pad)
        {
            return px > X - W * 0.5f - pad && px < X + W * 0.5f + pad &&
                   py > Y - H * 0.5f - pad && py < Y + H * 0.5f + pad;
        }
        // Distancia del punto al rectángulo (0 si está adentro).
        public float Distance(float px, float py)
        {
            float cx = Clamp(px, X - W * 0.5f, X + W * 0.5f);
            float cy = Clamp(py, Y - H * 0.5f, Y + H * 0.5f);
            float dx = px - cx, dy = py - cy;
            return (float)System.Math.Sqrt(dx * dx + dy * dy);
        }
        static float Clamp(float v, float a, float b) { return v < a ? a : (v > b ? b : v); }
    }

    public struct SpeakerDef
    {
        public float AX, AY, BX, BY;   // riel; si A y B son iguales la bocina es fija
        public float StartT;           // 0 a 1 sobre el riel
        public float Snap;             // imán en los extremos, en unidades
        public int Harmonic;           // tono inicial 1 a 4
        public int Phase;              // desfase inicial 0 a 7
        public float Amplitude;
        public int Notches;            // 0 es riel continuo, 12 en Copia la onda

        public static SpeakerDef Fixed(float x, float y, int h, int ph = 0, float amp = 1f)
        {
            return new SpeakerDef { AX = x, AY = y, BX = x, BY = y, Harmonic = h, Phase = ph, Amplitude = amp };
        }

        public static SpeakerDef Rail(float ax, float ay, float bx, float by, float t, int h, int ph = 0,
                                      float amp = 1f, float snap = 0f)
        {
            return new SpeakerDef { AX = ax, AY = ay, BX = bx, BY = by, StartT = t, Harmonic = h, Phase = ph,
                                    Amplitude = amp, Snap = snap };
        }

        public bool HasRail { get { return (AX - BX) * (AX - BX) + (AY - BY) * (AY - BY) > 0.0001f; } }

        public float PosX(float t) { return AX + (BX - AX) * t; }
        public float PosY(float t) { return AY + (BY - AY) * t; }

        public EmitterState State(float t, int h, int ph)
        {
            return new EmitterState(PosX(t), PosY(t), h, ph, Amplitude);
        }
    }

    public struct EcoDef
    {
        public float X, Y;
        public EcoDef(float x, float y) { X = x; Y = y; }
    }

    public class LevelDef
    {
        public string Title;
        public float SpawnX, SpawnY;
        public float ExitX, ExitY;
        public bool AllowMove, AllowTune, AllowPhase;

        // El motor, la onda de fondo. Lejos en los niveles 1 a 7, visible en el 8.
        public float MotorX = 0f, MotorY = -30f;
        public int MotorHarmonic = 2;
        public int MotorPhase = 0;
        public float MotorAmplitude = 1f;
        public bool MotorVisible;
        public bool WinBySilence;
        public float DamageScale = 1f;   // el nivel 8 perdona un poco más, para dar tiempo de desfasar

        public WallDef[] Walls = new WallDef[0];
        public SpeakerDef[] Speakers = new SpeakerDef[0];
        public EcoDef[] Ecos = new EcoDef[0];

        // Capa cognitiva
        public Skill Skills;
        public int ParAdjustments = -1;   // -1 si el nivel se mide por tiempo
        public float ParTime = 30f;

        // Una solución conocida, para las pruebas: posición en el riel, tono y desfase por bocina.
        // Si es null se usa el valor inicial.
        public float[] SolT;
        public int[] SolH;
        public int[] SolPh;

        public EmitterState[] SolutionStates()
        {
            var st = new EmitterState[Speakers.Length];
            for (int i = 0; i < st.Length; i++)
            {
                SpeakerDef s = Speakers[i];
                float t = SolT != null ? SolT[i] : s.StartT;
                int h = SolH != null ? SolH[i] : s.Harmonic;
                int p = SolPh != null ? SolPh[i] : s.Phase;
                st[i] = s.State(t, h, p);
            }
            return st;
        }

        public EmitterState MotorState
        {
            get { return new EmitterState(MotorX, MotorY, MotorHarmonic, MotorPhase, MotorAmplitude); }
        }

        // Llena el campo con el motor en el lugar 0 y las bocinas con sus valores iniciales.
        public void ApplyStart(WaveField f)
        {
            f.SetEmitter(0, MotorState);
            for (int i = 0; i < Speakers.Length; i++)
            {
                SpeakerDef s = Speakers[i];
                f.SetEmitter(i + 1, s.State(s.StartT, s.Harmonic, s.Phase));
            }
            f.SetEmitterCount(Speakers.Length + 1);
        }
    }
}
