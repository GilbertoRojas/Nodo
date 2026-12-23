using UnityEngine;
using UnityEngine.UI;

// El panel de ajuste para el celular (y para quien prefiera el ratón): aparece abajo al tocar una bocina.
// Cuatro botones de tono, sin texto, y las flechas de desfase con los grados en medio.
public class TuningPanel : MonoBehaviour
{
    SpeakerController target;
    readonly Image[] tones = new Image[4];
    GameObject phaseGroup;
    Text phaseLabel;

    public static TuningPanel Create(RectTransform parent)
    {
        Image panel = UIKit.PanelBox(parent, "Ajuste", new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(820f, 140f));
        panel.color = new Color(UIKit.Panel.r, UIKit.Panel.g, UIKit.Panel.b, 0.92f);
        var tp = panel.gameObject.AddComponent<TuningPanel>();
        for (int i = 0; i < 4; i++)
        {
            int h = i + 1;
            Button b = UIKit.IconButton(panel.transform, Res.Sprite("UI/ui_tono_" + h), null, 0,
                                        () => { if (tp.target != null) tp.target.SetHarmonic(h); },
                                        new Vector2(0f, 0.5f), new Vector2(80f + i * 105f, 0f), 96f);
            tp.tones[i] = (Image)b.targetGraphic;
        }
        RectTransform pg = UIKit.Node(panel.transform, "Fase");
        UIKit.Place(pg, new Vector2(1f, 0.5f), new Vector2(-180f, 0f), new Vector2(340f, 120f));
        tp.phaseGroup = pg.gameObject;
        UIKit.IconButton(pg, Res.Sprite("UI/ui_fase_menos"), null, 0, () => { if (tp.target != null) tp.target.ChangePhase(-1); },
                         new Vector2(0f, 0.5f), new Vector2(55f, 0f), 96f);
        UIKit.IconButton(pg, Res.Sprite("UI/ui_fase_mas"), null, 0, () => { if (tp.target != null) tp.target.ChangePhase(1); },
                         new Vector2(1f, 0.5f), new Vector2(-55f, 0f), 96f);
        tp.phaseLabel = UIKit.Label(pg, "0°", 36, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130f, 60f));
        tp.Show(null);
        return tp;
    }

    public void Show(SpeakerController s)
    {
        target = s;
        bool any = s != null && (s.CanTune || s.CanPhase);
        gameObject.SetActive(any);
        if (!any) return;
        // si la bocina está en la mitad de abajo, el panel se va arriba para no taparla
        var rt = (RectTransform)transform;
        bool top = s.transform.position.y < 0f;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, top ? 1f : 0f);
        rt.anchoredPosition = new Vector2(0f, top ? -225f : 90f);
        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < 4; i++)
        {
            tones[i].transform.parent.gameObject.SetActive(target.CanTune);
            bool on = target.Harmonic == i + 1;
            tones[i].transform.localScale = Vector3.one * (on ? 1.12f : 0.9f);
            tones[i].color = on ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        }
        phaseGroup.SetActive(target.CanPhase);
        phaseLabel.text = (target.PhaseStep * 45) + "°";
    }

    void Update()
    {
        if (target == null) { gameObject.SetActive(false); return; }
        Refresh();
    }
}
