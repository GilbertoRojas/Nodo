using UnityEngine;
using UnityEngine.UI;

// Los botones de tono y desfase. Aparecen al tocar una bocina, abajo o arriba según dónde esté, para no taparla.
public class TuningPanel : MonoBehaviour
{
    SpeakerController target;
    readonly Image[] tones = new Image[4], toneIcons = new Image[4];
    GameObject toneGroup, phaseGroup;
    Text phaseLabel;
    RectTransform dial;
    RectTransform rt;
    float shown;
    CanvasGroup group;

    public bool Visible { get { return target != null; } }
    // Cuándo fue el último toque a un botón. Con eso la cámara lenta sabe que el jugador está ajustando.
    public float LastTouch { get; private set; }

    public static TuningPanel Create(RectTransform parent)
    {
        RectTransform root = UIKit.Place(UIKit.Node(parent, "Ajuste"), UIKit.Bottom, new Vector2(0f, 92f), new Vector2(940f, 150f));
        var tp = root.gameObject.AddComponent<TuningPanel>();
        tp.rt = root;
        tp.LastTouch = -10f;
        tp.group = UIKit.Group(root.gameObject);
        Image bg = UIKit.Box(root, "Fondo", "caja_plana", 40f, UIKit.Alpha(UIKit.Ink, 0.88f), 1.1f);
        UIKit.Stretch(bg.rectTransform);
        bg.raycastTarget = true;

        RectTransform tg = UIKit.Place(UIKit.Node(root, "Tonos"), UIKit.Left, new Vector2(262f, 0f), new Vector2(480f, 140f));
        tp.toneGroup = tg.gameObject;
        for (int i = 0; i < 4; i++)
        {
            int h = i + 1;
            Button b = UIKit.RoundButton(tg, "ic_tono_" + h, UIKit.PanelLight, UIKit.Bone, () => { tp.Touch(); if (tp.target != null) tp.target.SetHarmonic(h); },
                                         UIKit.Left, new Vector2(62f + i * 118f, 0f), 110f);
            tp.tones[i] = (Image)b.targetGraphic;
            tp.toneIcons[i] = b.transform.GetChild(0).GetComponent<Image>();
        }

        RectTransform pg = UIKit.Place(UIKit.Node(root, "Desfase"), UIKit.Right, new Vector2(-212f, 0f), new Vector2(390f, 140f));
        tp.phaseGroup = pg.gameObject;
        UIKit.RoundButton(pg, "ic_fase_menos", UIKit.Violet, UIKit.Ink, () => { tp.Touch(); if (tp.target != null) tp.target.ChangePhase(-1); }, UIKit.Left, new Vector2(62f, 0f), 110f);
        UIKit.RoundButton(pg, "ic_fase_mas", UIKit.Violet, UIKit.Ink, () => { tp.Touch(); if (tp.target != null) tp.target.ChangePhase(1); }, UIKit.Right, new Vector2(-62f, 0f), 110f);
        Image d = UIKit.Image(pg, "Reloj", Res.Sprite("UI/medidor"), UIKit.PanelLight);
        UIKit.Place(d.rectTransform, UIKit.Center, Vector2.zero, new Vector2(118f, 118f));
        tp.dial = UIKit.Place(UIKit.Node(d.transform, "Aguja"), UIKit.Center, Vector2.zero, new Vector2(10f, 10f));
        Image needle = UIKit.Image(tp.dial, "Raya", Res.Sprite("UI/circulo"), UIKit.Amber);
        UIKit.Place(needle.rectTransform, UIKit.Center, new Vector2(0f, 49f), new Vector2(22f, 22f));
        tp.phaseLabel = UIKit.Strong(pg, "0°", 34, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Center, Vector2.zero, new Vector2(110f, 60f));
        tp.Show(null);
        return tp;
    }

    void Touch() { LastTouch = Time.unscaledTime; }

    public void Show(SpeakerController s)
    {
        bool any = s != null && (s.CanTune || s.CanPhase);
        bool was = target != null;
        target = any ? s : null;
        gameObject.SetActive(any);
        if (!any) { shown = 0f; return; }
        bool top = s.transform.position.y < 0f;
        rt.anchorMin = rt.anchorMax = top ? UIKit.Top : UIKit.Bottom;
        rt.anchoredPosition = new Vector2(0f, top ? -205f : 92f);
        bool both = s.CanTune && s.CanPhase;
        toneGroup.SetActive(s.CanTune);
        phaseGroup.SetActive(s.CanPhase);
        rt.sizeDelta = new Vector2(both ? 940f : s.CanTune ? 520f : 420f, 150f);
        if (!was) shown = 0f;
        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < 4; i++)
        {
            bool on = target.Harmonic == i + 1;
            tones[i].color = on ? UIKit.Amber : UIKit.PanelLight;
            toneIcons[i].color = on ? UIKit.Ink : UIKit.Bone;
        }
        phaseLabel.text = (target.PhaseStep * 45) + "°";
        dial.localRotation = Quaternion.Slerp(dial.localRotation, Quaternion.Euler(0f, 0f, -target.PhaseStep * 45f), 1f - Mathf.Exp(-Time.unscaledDeltaTime * 18f));
    }

    void Update()
    {
        if (target == null) { gameObject.SetActive(false); return; }
        shown = Mathf.MoveTowards(shown, 1f, Time.unscaledDeltaTime * 6f);
        group.alpha = shown;
        transform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, shown);
        Refresh();
    }
}
