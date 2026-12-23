namespace Nodo.Core
{
    // Cuenta los ajustes de un intento y cuánto tardó el jugador en hacer el primero
    // (el tiempo que se tomó para pensar).
    public class PlayTracker
    {
        public int Adjustments { get; private set; }
        public float TimeToFirst { get; private set; }
        public float AttemptTime { get; private set; }

        public void StartAttempt()
        {
            Adjustments = 0;
            TimeToFirst = -1f;
            AttemptTime = 0f;
        }

        public void Tick(float dt) { AttemptTime += dt; }

        public void Count()
        {
            if (Adjustments == 0) TimeToFirst = AttemptTime;
            Adjustments++;
        }
    }
}
