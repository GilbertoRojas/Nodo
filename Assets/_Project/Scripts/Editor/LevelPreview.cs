#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Nodo.Core;

// Ventana para ver cada nivel sin darle Play: el campo en cada paso de la solución y si el solver encuentra camino.
// Menú Nodo, Vista previa de niveles.
public class LevelPreview : EditorWindow
{
    const int H = 90;
    int level, step;
    float time;
    Texture2D tex;
    string report = "";

    [MenuItem("Nodo/Vista previa de niveles", false, 20)]
    static void Open() { GetWindow<LevelPreview>("Niveles de Nodo"); }

    void OnGUI()
    {
        var names = new string[Levels.Count];
        for (int i = 0; i < names.Length; i++) names[i] = (i + 1) + ". " + Levels.All[i].Title;
        EditorGUI.BeginChangeCheck();
        level = EditorGUILayout.Popup("Nivel", level, names);
        PlanStep[] plan = Levels.All[level].FullPlan();
        step = EditorGUILayout.IntSlider("Paso (0 = como empieza)", Mathf.Clamp(step, 0, plan.Length), 0, plan.Length);
        time = EditorGUILayout.Slider("Segundo", time, 0f, 20f);
        if (EditorGUI.EndChangeCheck() || tex == null) Redraw();
        if (GUILayout.Button("Probar con el solver")) Check();
        EditorGUILayout.HelpBox(report == "" ? "Claro: silencio. Medio: casi silencio. Naranja: ruido." : report, MessageType.Info);
        if (tex != null) GUI.DrawTexture(GUILayoutUtility.GetAspectRect(tex.width / (float)tex.height), tex, ScaleMode.ScaleToFit);
    }

    void Redraw()
    {
        LevelDef lv = Levels.All[level];
        PlanStep[] plan = lv.FullPlan();
        int w = Mathf.RoundToInt(lv.Width * 10f);
        var f = new WaveField(w, H, lv.Width, LevelDef.Height, new FieldSettings());
        var e = new EmitterState[WaveField.MaxEmitters];
        int st = lv.Stages != null ? Mathf.Max(0, step - 1) : 0;
        int n = step == 0 ? lv.Emitters(e, lv.StartTs(), lv.StartHs(), lv.StartPhs(), 0, time) : lv.Emitters(e, plan[step - 1].T, plan[step - 1].H, plan[step - 1].Ph, st, time);
        for (int i = 0; i < n; i++) f.SetEmitter(i, e[i]);
        f.SetEmitterCount(n);
        f.Evaluate(time);
        tex = new Texture2D(w, H) { filterMode = FilterMode.Bilinear };
        var px = new Color32[w * H];
        for (int k = 0; k < px.Length; k++)
        {
            float v = f.Envelope[k];
            px[k] = v < 0.25f ? new Color32(124, 240, 200, 255) : v < 0.45f ? new Color32(28, 110, 96, 255) : Color32.Lerp(new Color32(110, 34, 22, 255), new Color32(255, 132, 60, 255), (v - 0.45f) / 0.55f);
        }
        for (int j = 0; j < H; j++)
            for (int i = 0; i < w; i++)
            {
                float x = i / 10f - lv.Width * 0.5f + 0.05f, y = j / 10f - 4.5f + 0.05f;
                foreach (WallDef a in lv.Walls) if (a.Contains(x, y, 0f)) px[j * w + i] = new Color32(26, 29, 36, 255);
                foreach (GateDef g in lv.Gates) if (g.Door.Contains(x, y, 0f)) px[j * w + i] = new Color32(255, 200, 87, 255);
                if (x < lv.FrontX(time)) px[j * w + i] = new Color32(90, 10, 30, 255);
            }
        Mark(px, w, lv.SpawnX, lv.SpawnY, new Color32(255, 255, 255, 255));
        if (!lv.WinBySilence) Mark(px, w, lv.ExitX, lv.ExitY, new Color32(255, 200, 87, 255));
        foreach (SparkDef s in lv.Sparks) Mark(px, w, s.X, s.Y, new Color32(255, 240, 140, 255));
        for (int i = 0; i < n; i++) if (e[i].Amplitude > 0.01f) Mark(px, w, e[i].X, e[i].Y, new Color32(80, 160, 255, 255));
        tex.SetPixels32(px);
        tex.Apply();
        report = "";
    }

    static void Mark(Color32[] px, int w, float x, float y, Color32 c)
    {
        int ci = Mathf.RoundToInt((x + w * 0.05f) * 10f), cj = Mathf.RoundToInt((y + 4.5f) * 10f);
        for (int j = cj - 2; j <= cj + 2; j++) for (int i = ci - 2; i <= ci + 2; i++) if (i >= 0 && j >= 0 && i < w && j < H) px[j * w + i] = c;
    }

    void Check()
    {
        LevelDef lv = Levels.All[level];
        if (lv.WinBySilence) { report = "Este nivel se gana callando la sala, no caminando. Mira sus pasos: al final todo queda claro."; return; }
        var parts = new List<SolveResult>();
        float t = LevelSolver.SolvePlan(lv, 1.3f, parts), s = LevelSolver.SolveStart(lv, 40f, 1f);
        report = (t > 0f ? "Con la solución se llega en " + t.ToString("0.0") + " s, en " + parts.Count + " paso(s)." : "El solver no encuentra camino con la solución guardada.") +
                 (s > 0f ? " Sin tocar nada también se puede pasar." : " Sin tocar nada no se puede pasar.");
    }
}
#endif
