#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Nodo.Core;

// Piloto automático para probar el juego de verdad: juega los 16 niveles con la solución guardada, usando los mismos
// controles que el jugador, y escribe qué pasó en Logs/piloto.txt. Solo existe en el editor, no va en el juego.
[InitializeOnLoad]
public static class Autopilot
{
    const string Key = "Nodo.Piloto", KeyFrom = "Nodo.PilotoDesde", KeyTo = "Nodo.PilotoHasta";
    static readonly StringBuilder log = new StringBuilder();
    static int level, last, step, tries;
    static GameController game;
    static SolveResult path;
    static double pathStart, wait;
    static float adjust;
    static bool moving, asked;
    static Vector2 hold;
    static readonly Dictionary<string, int> deaths = new Dictionary<string, int>();
    static double levelStart;
    static int lastDeaths;
    static float[] fromT;

    static Autopilot() { EditorApplication.update += Tick; }

    [MenuItem("Nodo/Probar los 16 niveles con el piloto automático", false, 21)]
    static void Run() { Launch(0, Levels.Count - 1); }

    public static void Launch(int from, int to)
    {
        SessionState.SetBool(Key, true);
        SessionState.SetInt(KeyFrom, from);
        SessionState.SetInt(KeyTo, to);
        if (!EditorApplication.isPlaying) EditorApplication.EnterPlaymode(); else Begin();
    }

    static bool begun;
    static void Begin()
    {
        begun = true;
        Application.runInBackground = true;
        level = SessionState.GetInt(KeyFrom, 0) - 1;
        last = SessionState.GetInt(KeyTo, Levels.Count - 1);
        log.Clear();
        log.AppendLine("Piloto automático de Nodo " + NodoApp.Version);
        MoveInput.Autopilot = Steer;
        NextLevel();
    }

    static void Stop()
    {
        MoveInput.Autopilot = null;
        begun = false;
        SessionState.SetBool(Key, false);
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/piloto.txt", log.ToString());
        Debug.Log(log.ToString());
        if (EditorApplication.isPlaying && NodoApp.I != null) NodoApp.I.ShowMenu();
    }

    static void NextLevel()
    {
        level++;
        game = null;
        asked = false;
        if (level > last) { Stop(); return; }
        deaths.Clear();
        tries = 0;
        wait = EditorApplication.timeSinceStartup + 0.6;
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (!EditorApplication.isPlaying) { begun = false; return; }
        if (NodoApp.I == null) return;
        if (!begun) { Begin(); return; }
        if (EditorApplication.timeSinceStartup < wait) return;
        if (!asked) { asked = true; NodoApp.I.PlayStory(level, false); wait = EditorApplication.timeSinceStartup + 0.5; return; }
        if (game == null)
        {
            game = Object.FindAnyObjectByType<GameController>();
            if (game == null || game.Index != level) { game = null; return; }
            levelStart = EditorApplication.timeSinceStartup;
            ResetAttempt();
            lastDeaths = 0;
        }
        if (game.State == GameController.Phase.Won)
        {
            string d = "";
            foreach (KeyValuePair<string, int> k in deaths) d += " " + k.Key + ":" + k.Value;
            log.AppendLine("nivel " + (level + 1) + " " + game.Level.Title + ": GANADO en " + game.Tracker.AttemptTime.ToString("0.0") + " s, ajustes " + game.Tracker.Adjustments + ", muertes " + game.Restarts + d);
            NextLevel();
            wait = EditorApplication.timeSinceStartup + (SessionState.GetBool("Nodo.PilotoVer", false) ? 4.0 : 1.6);
            return;
        }
        if (EditorApplication.timeSinceStartup - levelStart > 130.0 || tries > 12)
        {
            string d = "";
            foreach (KeyValuePair<string, int> k in deaths) d += " " + k.Key + ":" + k.Value;
            log.AppendLine("nivel " + (level + 1) + " " + game.Level.Title + ": NO LO PASÓ, muertes " + game.Restarts + d + (path != null && !path.Ok ? " (sin ruta)" : ""));
            NextLevel();
            return;
        }
        if (game.State != GameController.Phase.Playing) return;
        if (game.Restarts != lastDeaths)
        {
            lastDeaths = game.Restarts;
            tries++;
            ResetAttempt();
        }
        Think();
    }

    public static void NoteDeath(string cause) { int n; deaths.TryGetValue(cause, out n); deaths[cause] = n + 1; }

    static void ResetAttempt()
    {
        step = game.Stage;
        path = null;
        moving = false;
        adjust = -1f;
        hold = game.Player.Position;
        game.Player.Died -= NoteDeath;
        game.Player.Died += NoteDeath;
    }

    static bool SameConfig(PlanStep p)
    {
        for (int i = 0; i < p.T.Length; i++)
        {
            SpeakerController s = game.Speakers[i];
            if (!s.IsInteractive) continue;
            if (Mathf.Abs(s.T - p.T[i]) > 0.004f || s.Harmonic != p.H[i] || s.PhaseStep != p.Ph[i]) return false;
        }
        return true;
    }

    static void Think()
    {
        PlanStep[] plan = game.Level.FullPlan();
        if (game.Level.Stages != null && game.Stage != step) { step = game.Stage; adjust = -1f; }
        PlanStep p = plan[Mathf.Min(step, plan.Length - 1)];
        if (!SameConfig(p) || adjust >= 0f) { if (!Adjust(p)) return; }
        if (game.Level.WinBySilence) return; // en los de motor basta con sobrevivir
        if (path == null)
        {
            int mask = 0;
            for (int i = 0; i < game.Level.Sparks.Length; i++) if (game.SparkTaken(i)) mask |= 1 << i;
            // esquiva a los ecos y prefiere la ruta más segura; si no hay, se arriesga un poco más
            float[] ax = null, ay = null;
            List<EcoController> alive = game.Ecos.FindAll(e => e.Alive);
            if (alive.Count > 0)
            {
                ax = new float[alive.Count]; ay = new float[alive.Count];
                for (int i = 0; i < ax.Length; i++) { ax[i] = alive[i].transform.position.x; ay[i] = alive[i].transform.position.y; }
            }
            foreach (float strict in alive.Count > 0 ? new[] { 3f, 1.8f, 1.25f } : new[] { 2f, 1.25f })
            {
                path = LevelSolver.Run(game.Level, p.T, p.H, p.Ph, new SolveQuery
                {
                    SX = game.Player.Position.x, SY = game.Player.Position.y, GX = p.ToExit ? game.Level.ExitX : p.X, GY = p.ToExit ? game.Level.ExitY : p.Y,
                    Exit = p.ToExit, StartTime = (float)game.Clock, StartEndurance = game.Player.Endurance, StartSparks = mask,
                    NeedSparks = p.ToExit ? -1 : p.Sparks, DamageScale = strict, Horizon = 40f, Slow = 1.08f, AvoidX = ax, AvoidY = ay
                });
                if (path.Ok) break;
            }
            pathStart = game.Clock;
            moving = path.Ok;
            if (!path.Ok) { wait = EditorApplication.timeSinceStartup + 0.4; path = null; tries += 0; }
            return;
        }
        int k = (int)((game.Clock - pathStart) / path.Dt);
        Vector2 here = game.Player.Position;
        int at = Mathf.Clamp(k, 0, path.X.Length - 1);
        if ((new Vector2(path.X[at], path.Y[at]) - here).magnitude > 0.7f) { path = null; return; } // se salió de la ruta: se piensa otra vez
        if (k >= path.X.Length + 3 && !p.ToExit)
        {
            hold = new Vector2(p.X, p.Y);
            step = Mathf.Min(step + 1, plan.Length - 1);
            path = null; moving = false; adjust = -1f;
        }
        else if (k > path.X.Length + 25 || game.Clock - pathStart > (game.Ecos.Exists(e => e.Alive) ? 0.6 : 2.2)) path = null; // cada tanto lo vuelve a pensar
    }

    // Mueve las bocinas como lo haría una persona: arrastra, cambia el tono y el desfase. Regresa true al terminar.
    static bool Adjust(PlanStep p)
    {
        moving = false;
        if (adjust < 0f)
        {
            adjust = 0f;
            hold = game.Player.Position;
            fromT = new float[p.T.Length];
            for (int i = 0; i < p.T.Length; i++) fromT[i] = game.Speakers[i].T;
        }
        adjust += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float k = Mathf.Clamp01(adjust / 1.0f);
        for (int i = 0; i < p.T.Length; i++)
        {
            SpeakerController s = game.Speakers[i];
            if (!s.IsInteractive || Mathf.Abs(fromT[i] - p.T[i]) < 0.004f) continue;
            if (!s.Dragging && k < 1f) s.BeginDrag();
            float t = Mathf.Lerp(fromT[i], p.T[i], k);
            s.DragTo(new Vector2(s.Def.PosX(t), s.Def.PosY(t)));
            if (k >= 1f) s.EndDrag();
        }
        if (k < 1f) return false;
        int taps = Mathf.FloorToInt((adjust - 1.0f) / 0.16f);
        if (taps > 0)
        {
            adjust = 1.0f;
            for (int i = 0; i < p.T.Length; i++)
            {
                SpeakerController s = game.Speakers[i];
                if (!s.IsInteractive) continue;
                if (s.Harmonic != p.H[i]) { s.SetHarmonic(p.H[i]); return false; }
                int d = ((p.Ph[i] - s.PhaseStep) % 8 + 8) % 8;
                if (d != 0) { s.ChangePhase(d <= 4 ? 1 : -1); return false; }
            }
            adjust = -1f;
            path = null;
            return true;
        }
        return false;
    }

    // Hacia dónde empujar el joystick en este cuadro.
    static Vector2 Steer()
    {
        if (game == null || game.Player == null) return Vector2.zero;
        Vector2 here = game.Player.Position, to = hold;
        if (moving && path != null)
        {
            int k = Mathf.Clamp((int)((game.Clock - pathStart) / path.Dt) + 2, 0, path.X.Length - 1);
            to = new Vector2(path.X[k], path.Y[k]);
        }
        else if (game.Level.WinBySilence || game.Player.LocalEnvelope > 0.40f) to = Calm(here);
        Vector2 d = to - here;
        return d.magnitude < 0.05f ? Vector2.zero : Vector2.ClampMagnitude(d * 5f, 1f);
    }

    // El lugar más callado cerca de Sil, lejos de ecos y centinelas.
    static Vector2 Calm(Vector2 here)
    {
        WaveField f = game.Field.Field;
        Vector2 best = here;
        float bv = 99f;
        for (int i = 0; i < 49; i++)
        {
            Vector2 p = i == 48 ? here : here + (Vector2)(Quaternion.Euler(0f, 0f, i % 16 * 22.5f) * Vector3.right) * (0.35f + 0.55f * (i / 16));
            if (Mathf.Abs(p.x) > game.Level.Width * 0.5f - 0.4f || Mathf.Abs(p.y) > 4.1f) continue;
            float v = Mathf.Max(f.SampleAt(p.x, p.y, game.Clock + 0.1), f.SampleAt(p.x, p.y, game.Clock + 0.4)) + (p - here).magnitude * 0.05f;
            foreach (SentinelDef s in game.Level.Sentinels) { float x, y; s.At(game.Clock + 0.5, out x, out y); float q = (new Vector2(x, y) - p).magnitude; if (q < 1.5f) v += (1.5f - q) * 2f; }
            foreach (EcoController e in game.Ecos) if (e.Alive) { float q = ((Vector2)e.transform.position - p).magnitude; if (q < 1.4f) v += (1.4f - q) * 1.5f; }
            if (v < bv) { bv = v; best = p; }
        }
        return best;
    }
}
#endif
