using UnityEngine;
using UnityEngine.UI;
using Nodo.Core;

// Los niveles de un capítulo, puestos sobre una onda. Los que faltan tienen candado.
public partial class NodoApp
{
    bool blindToggle;
    static readonly string[] chapterNames = { "El ruido", "El núcleo" };

    void BuildLevels(int chapter)
    {
        chapter = Mathf.Clamp(chapter, 0, 1);
        SaveData d = SaveSystem.Data;
        MenuWorld(chapter == 0 ? 0 : 2, false, 0.76f);
        Music.I.Play("menu");
        back = ShowMenu;
        RectTransform ui = uiRoot;
        UIKit.BackButton(ui, ShowMenu);
        UIKit.SparkChip(ui, UIKit.TopRight, new Vector2(-130f, -62f), ShowWorkshop);
        UIKit.Strong(ui, "Capítulo " + (chapter + 1), 34, UIKit.Amber, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -54f), new Vector2(700f, 44f));
        UIKit.Title(ui, chapterNames[chapter], 74, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -118f), new Vector2(900f, 96f));
        int got = 0;
        for (int i = chapter * 8; i < chapter * 8 + 8; i++) got += Seals.Count(d.seals[i]);
        UIKit.Label(ui, "Sellos " + got + " de 24", 28, UIKit.Muted, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -182f), new Vector2(600f, 40f));
        if (chapter == 1) UIKit.RoundButton(ui, "ic_izq", UIKit.PanelLight, UIKit.Bone, () => ShowLevels(0), UIKit.Top, new Vector2(-420f, -112f), 92f);
        else UIKit.RoundButton(ui, "ic_der", UIKit.PanelLight, UIKit.Bone, () => ShowLevels(1), UIKit.Top, new Vector2(420f, -112f), 92f);

        // la onda que une los niveles
        int next = SaveSystem.NextLevel();
        System.Func<float, Vector2> wave = u => new Vector2(-790f + 1580f * u, 6f + 118f * Mathf.Sin(u * Mathf.PI * 3.5f));
        for (int i = 0; i <= 96; i++)
        {
            float u = i / 96f;
            bool lit = u * 7f <= d.unlocked - 1 - chapter * 8 + 0.02f;
            Image p = UIKit.Image(ui, "Onda", Res.Sprite("UI/circulo"), lit ? UIKit.Alpha(UIKit.Mint, 0.9f) : UIKit.Alpha(UIKit.Line, 0.8f));
            UIKit.Place(p.rectTransform, UIKit.Center, wave(u), new Vector2(lit ? 13f : 9f, lit ? 13f : 9f));
        }
        for (int k = 0; k < 8; k++)
        {
            int i = chapter * 8 + k;
            bool open = i < d.unlocked, cleared = d.cleared[i], boss = Levels.All[i].WinBySilence;
            Vector2 at = wave(k / 7f);
            float size = boss ? 168f : 142f;
            Color c = !open ? UIKit.PanelLight : cleared ? (boss ? UIKit.Amber : UIKit.Mint) : UIKit.Bone;
            Image halo = UIKit.Image(ui, "Halo", Res.Sprite("UI/circulo"), UIKit.Alpha(UIKit.Ink, 0.85f));
            UIKit.Place(halo.rectTransform, UIKit.Center, at, Vector2.one * (size + 26f));
            Button b = UIKit.RoundButton(ui, open ? "ic_jugar" : "ic_candado", c, UIKit.Ink, () => StartLevel(i, blindToggle && SaveSystem.IsCleared(i)), UIKit.Center, at, size);
            Image icon = b.transform.GetChild(0).GetComponent<Image>();
            if (open) { Destroy(icon.gameObject); UIKit.Title(b.transform, (i + 1).ToString(), 68, UIKit.Ink, TextAnchor.MiddleCenter, UIKit.Center, Vector2.zero, new Vector2(140f, 90f)); }
            else icon.color = UIKit.Muted;
            b.interactable = open;
            // el nombre va abajo o arriba según la onda, para que nunca se encime
            bool below = at.y <= 10f;
            float y = at.y + (below ? -1f : 1f) * (size * 0.5f + 44f);
            UIKit.Fit(UIKit.Strong(ui, open ? Levels.All[i].Title : "?", 30, open ? UIKit.Bone : UIKit.Muted, TextAnchor.MiddleCenter, UIKit.Center, new Vector2(at.x, y), new Vector2(216f, 40f)), 18);
            if (open) for (int s = 0; s < 3; s++)
            {
                Image si = UIKit.Image(ui, "Sello", Res.Sprite(Seals.Has(d.seals[i], s) ? "UI/sello_on" : "UI/sello_off"), Color.white);
                UIKit.Place(si.rectTransform, UIKit.Center, new Vector2(at.x + (s - 1) * 52f, y + (below ? -46f : 46f)), new Vector2(50f, 50f));
            }
            if (d.blind[i]) UIKit.Icon(b.transform, "ic_ojo", UIKit.Violet, UIKit.TopRight, new Vector2(-14f, -14f), 48f);
            if (i == next && open)
            {
                // Sil espera en el nivel que toca
                RectTransform sil = SilBadge.Create(ui, 210f);
                UIKit.Place(sil, UIKit.Center, at + new Vector2(0f, below ? size * 0.5f + 70f : -size * 0.5f - 104f), new Vector2(210f, 210f));
                Vector2 basePos = sil.anchoredPosition;
                UiTween.Run(sil.gameObject, 3600f, u => sil.anchoredPosition = basePos + new Vector2(0f, Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3.2f)) * 16f));
            }
            UIKit.Enter((RectTransform)b.transform, 0.03f * k, 0.5f);
        }

        // A ciegas
        bool any = SaveSystem.ClearedCount() > 0;
        Button bt = UIKit.CardButton(ui, "A ciegas", UIKit.Panel, null, UIKit.Bottom, new Vector2(0f, 84f), new Vector2(980f, 104f));
        UIKit.Icon(bt.transform, "ic_ojo", UIKit.Violet, UIKit.Left, new Vector2(66f, 0f), 66f);
        UIKit.Strong(bt.transform, "A ciegas", 34, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.Left, new Vector2(250f, 20f), new Vector2(280f, 44f));
        UIKit.Fit(UIKit.Label(bt.transform, any ? "El campo se apaga a los 3 segundos. En niveles ya pasados." : "Se abre al pasar tu primer nivel.", 23, UIKit.Muted, TextAnchor.MiddleLeft, UIKit.Left, new Vector2(450f, -20f), new Vector2(680f, 36f)), 16);
        Image pill = UIKit.Box(bt.transform, "Pastilla", "caja_plana", 40f, UIKit.Ink, 0.7f);
        UIKit.Place(pill.rectTransform, UIKit.Right, new Vector2(-92f, 0f), new Vector2(120f, 58f));
        Image knob = UIKit.Image(pill.transform, "Perilla", Res.Sprite("UI/circulo"), UIKit.Bone);
        System.Action draw = () => { UIKit.Place(knob.rectTransform, UIKit.Center, new Vector2(blindToggle ? 31f : -31f, 0f), new Vector2(46f, 46f)); pill.color = blindToggle ? UIKit.Violet : UIKit.Ink; };
        draw();
        bt.onClick.AddListener(() => { blindToggle = !blindToggle; draw(); });
        UIKit.Enable(bt, any);
    }
}

// Sil para la interfaz: las mismas piezas del Taller, armadas con imágenes de Canvas.
public static class SilBadge
{
    public static RectTransform Create(Transform parent, float size) { SaveData d = SaveSystem.Data; return Create(parent, size, d.worn[0], d.worn[1], d.worn[2], d.bodyColor, d.antennaColor); }

    public static RectTransform Create(Transform parent, float size, int b, int a, int e, int cb, int ca)
    {
        RectTransform root = UIKit.Node(parent, "Sil");
        root.sizeDelta = new Vector2(size, size);
        string bf = Catalog.Items[Catalog.Body][b].File, af = Catalog.Items[Catalog.Antenna][a].File, ef = Catalog.Items[Catalog.Eyes][e].File;
        bool front = af == "audifonos";
        Image ant = Layer(root, "Sil/antena_" + af, UIKit.Hex(Catalog.AntennaColors[ca]));
        Layer(root, "Sil/cuerpo_" + bf, UIKit.Hex(Catalog.BodyColors[cb]));
        Layer(root, "Sil/cuerpo_" + bf + "_luz", new Color(1f, 1f, 1f, 0.9f));
        if (front) ant.transform.SetAsLastSibling();
        Layer(root, "Sil/mirada_" + ef, Color.white);
        return root;
    }

    static Image Layer(RectTransform root, string path, Color c)
    {
        Image i = UIKit.Image(root, path, Res.Sprite(path), c);
        UIKit.Stretch(i.rectTransform);
        return i;
    }
}
