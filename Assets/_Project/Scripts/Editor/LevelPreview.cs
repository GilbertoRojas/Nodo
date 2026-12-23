#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Nodo.Core;

// Ventana para ver cada nivel sin darle Play: el campo inicial, el de la solución y si el solver
// encuentra camino. Menú Nodo, Vista previa de niveles.
public class LevelPreview : EditorWindow
{
    int level;
    bool solution;
    float time;
    Texture2D tex;
    string report = "";

    [MenuItem("Nodo/Vista previa de niveles")]
    static void Open() { GetWindow<LevelPreview>("Niveles de Nodo"); }

    void OnGUI()
    {
        string[] names = new string[Levels.Count];
        for (int i = 0; i < names.Length; i++) names[i] = (i + 1) + ". " + Levels.All[i].Title;
        EditorGUI.BeginChangeCheck();
        level = EditorGUILayout.Popup("Nivel", level, names);
        solution = EditorGUILayout.Toggle("Mostrar la solución", solution);
        time = EditorGUILayout.Slider("Tiempo", time, 0f, 6f);
        if (EditorGUI.EndChangeCheck() || tex == null) Redraw();
        if (GUILayout.Button("Probar con el solver")) Check();
        EditorGUILayout.HelpBox(report == "" ? "Verde: silencio. Verde oscuro: casi silencio. Naranja: ruido." : report, MessageType.Info);
        if (tex != null)
        {
            Rect r = GUILayoutUtility.GetAspectRect(16f / 9f);
            GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit);
        }
    }

    EmitterState[] States(LevelDef lv)
    {
        if (solution) return lv.SolutionStates();
        var st = new EmitterState[lv.Speakers.Length];
        for (int i = 0; i < st.Length; i++) st[i] = lv.Speakers[i].State(lv.Speakers[i].StartT, lv.Speakers[i].Harmonic, lv.Speakers[i].Phase);
        return st;
    }

    void Redraw()
    {
        LevelDef lv = Levels.All[level];
        var f = new WaveField(160, 90, 16f, 9f, new FieldSettings());
        f.SetEmitter(0, lv.MotorState);
        EmitterState[] st = States(lv);
        for (int i = 0; i < st.Length; i++) f.SetEmitter(i + 1, st[i]);
        f.Evaluate(time);
        if (tex == null) tex = new Texture2D(160, 90) { filterMode = FilterMode.Point };
        var px = new Color32[160 * 90];
        for (int n = 0; n < px.Length; n++)
        {
            float e = f.Envelope[n];
            px[n] = e < 0.25f ? new Color32(93, 202, 165, 255) : e < 0.45f ? new Color32(40, 92, 80, 255) : new Color32(216, 90, 48, 255);
        }
        foreach (WallDef w in lv.Walls)
            for (int j = 0; j < 90; j++)
                for (int i = 0; i < 160; i++)
                    if (w.Contains(i / 10f - 8f + 0.05f, j / 10f - 4.5f + 0.05f, 0f)) px[j * 160 + i] = new Color32(26, 29, 36, 255);
        Mark(px, lv.SpawnX, lv.SpawnY, new Color32(241, 239, 232, 255));
        if (!lv.WinBySilence) Mark(px, lv.ExitX, lv.ExitY, new Color32(250, 199, 117, 255));
        foreach (EmitterState s in st) Mark(px, s.X, s.Y, new Color32(55, 138, 221, 255));
        tex.SetPixels32(px);
        tex.Apply();
        report = "";
    }

    static void Mark(Color32[] px, float x, float y, Color32 c)
    {
        int ci = Mathf.RoundToInt((x + 8f) * 10f), cj = Mathf.RoundToInt((y + 4.5f) * 10f);
        for (int j = cj - 2; j <= cj + 2; j++)
            for (int i = ci - 2; i <= ci + 2; i++)
                if (i >= 0 && j >= 0 && i < 160 && j < 90) px[j * 160 + i] = c;
    }

    void Check()
    {
        LevelDef lv = Levels.All[level];
        float t = LevelSolver.Solve(lv, States(lv), 40f, 1f);
        report = t > 0f ? "El solver llega a la salida en " + t.ToString("0.0") + " s." : "El solver no encuentra camino con esta configuración.";
    }
}
#endif
