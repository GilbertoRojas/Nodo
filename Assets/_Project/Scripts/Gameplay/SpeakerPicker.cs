using System.Collections.Generic;
using UnityEngine;

// Elegir, arrastrar y ajustar bocinas en los modos sin Sil (los retos). Teclado, ratón y dedo.
public class SpeakerPicker
{
    readonly List<SpeakerController> speakers;
    readonly Camera cam;
    readonly TuningPanel panel;
    readonly float reach;
    public SpeakerController Selected { get; private set; }
    public bool Dragging { get { return Selected != null && Selected.Dragging; } }

    public SpeakerPicker(List<SpeakerController> list, Camera camera, TuningPanel tuning, bool touch)
    {
        speakers = list;
        cam = camera;
        panel = tuning;
        reach = touch ? 1.4f : 0.95f;
    }

    public void Select(SpeakerController s)
    {
        if (Selected != null && Selected != s) Selected.EndDrag();
        Selected = s;
        foreach (SpeakerController x in speakers) x.SetSelected(x == s);
        panel.Show(s);
    }

    public void Tick()
    {
        PointerService.Pointer p = PointerService.Read();
        Vector2 w = cam.ScreenToWorldPoint(p.Screen);
        if (p.Down && !p.StartedOverUI)
        {
            SpeakerController pick = null;
            float best = reach;
            foreach (SpeakerController s in speakers) { float d = (w - s.Position).magnitude; if (d < best) { best = d; pick = s; } }
            Select(pick);
            if (pick != null) { pick.BeginDrag(); Haptics.Tap(); if (Sfx.I != null) Sfx.I.Play("agarrar", 0.6f); }
        }
        if (Selected != null)
        {
            if (p.Held && Selected.Dragging) Selected.DragTo(w);
            if (p.Up) Selected.EndDrag();
            for (int h = 1; h <= 4; h++) if (Input.GetKeyDown(KeyCode.Alpha0 + h)) Selected.SetHarmonic(h);
            if (Input.GetKeyDown(KeyCode.Q)) Selected.ChangePhase(-1);
            if (Input.GetKeyDown(KeyCode.E)) Selected.ChangePhase(1);
        }
        if (Input.GetKeyDown(KeyCode.Tab) && speakers.Count > 0) Select(speakers[(speakers.IndexOf(Selected) + 1) % speakers.Count]);
    }

    // El sonidito de cada ajuste.
    public static void Feedback(SpeakerController s, string kind)
    {
        if (kind == "mover") return;
        if (Sfx.I != null) { if (kind == "tono") Sfx.I.Play("tono_" + s.Harmonic, 0.6f); else Sfx.I.Play("fase", 0.7f, 0.85f + s.PhaseStep * 0.05f); }
        Fx.I.Ring(s.Position, kind == "tono" ? UIKit.Amber : UIKit.Violet, 0.5f, 1.5f, 0.4f);
        Haptics.Tick();
    }
}
