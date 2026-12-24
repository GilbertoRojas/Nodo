using System;
using UnityEngine;
using UnityEngine.UI;

// La historia contada en láminas: al abrir el juego por primera vez, a la mitad y al final.
public partial class NodoApp
{
    void ShowIntro()
    {
        Music.I.Play("menu");
        StoryPlayer.Create(uiRoot, new[]
        {
            new StoryPlayer.Page("inicio_1", "Hay una ciudad que nunca se calla."),
            new StoryPlayer.Page("inicio_2", "Debajo de ella quedó atrapada una máquina.\nLleva años enterrada y no ha dejado de rugir."),
            new StoryPlayer.Page("inicio_3", "En el único rincón sin ruido nació Sil.\nVive del silencio: sin él, se apaga."),
            new StoryPlayer.Page("inicio_4", "Cada día el rugido llega más hondo\ny su rincón se hace más chico."),
            new StoryPlayer.Page("inicio_5", "Pero Sil descubrió algo: cuando dos ondas chocan al revés, se borran.\nEse lugar callado se llama nodo."),
            new StoryPlayer.Page("inicio_6", "De nodo en nodo, Sil va a bajar hasta la máquina.\nY la va a apagar.")
        }, "Empezar", () =>
        {
            bool firstTime = !SaveSystem.Data.introSeen;
            SaveSystem.Data.introSeen = true;
            SaveSystem.Save();
            // la primera vez se entra directo al nivel 1; si solo se estaba repasando, se vuelve al menú
            if (firstTime && !SaveSystem.IsCleared(0)) PlayStory(0, false); else ShowMenu();
        });
    }

    void ShowMiddle()
    {
        Music.I.Play("final");
        StoryPlayer.Create(uiRoot, new[]
        {
            new StoryPlayer.Page("medio_1", "El motor se calló.\nPor primera vez en años, el fondo se quedó quieto."),
            new StoryPlayer.Page("medio_2", "Pero el motor era solo la voz.\nMás abajo, el corazón sigue latiendo.")
        }, "Bajar al núcleo", () =>
        {
            SaveSystem.Data.middleSeen = true;
            SaveSystem.Save();
            PlayStory(8, false);
        });
    }

    void ShowEnding()
    {
        Music.I.Play("final");
        StoryPlayer.Create(uiRoot, new[]
        {
            new StoryPlayer.Page("final_1", "El núcleo dejó de latir."),
            new StoryPlayer.Page("final_2", "Arriba, la gente salió a la calle.\nEstaban oyendo la lluvia."),
            new StoryPlayer.Page("final_3", "Y Sil escuchó algo nuevo: nada.\nTodo era nodo.")
        }, "Fin", () =>
        {
            SaveSystem.Data.endingSeen = true;
            SaveSystem.Save();
            ShowCredits();
        });
    }
}

// Pasa láminas con texto. Se toca para avanzar; el primer toque completa el texto, el segundo cambia de lámina.
public class StoryPlayer : MonoBehaviour
{
    public struct Page { public string Image, Text; public Page(string i, string t) { Image = i; Text = t; } }

    Page[] pages;
    Action done;
    string lastLabel;
    RawImage a, b;
    bool useA;
    Text text;
    CanvasGroup textGroup;
    Text nextLabel;
    readonly System.Collections.Generic.List<Image> dots = new System.Collections.Generic.List<Image>();
    int page = -1;
    float t, cross = 1f, chars;
    bool leaving;

    public static StoryPlayer Create(RectTransform ui, Page[] pages, string lastLabel, Action done)
    {
        RectTransform root = UIKit.Stretch(UIKit.Node(ui, "Historia"));
        var s = root.gameObject.AddComponent<StoryPlayer>();
        s.pages = pages; s.done = done; s.lastLabel = lastLabel;
        s.Build(root);
        s.Next();
        return s;
    }

    void Build(RectTransform root)
    {
        Image bd = UIKit.Backdrop(root, Color.black);
        var tap = bd.gameObject.AddComponent<Button>();
        tap.transition = Selectable.Transition.None;
        tap.onClick.AddListener(Advance);
        a = Plate(root); b = Plate(root);
        // abajo se oscurece en dos pasos para que el texto se lea sobre cualquier lámina
        Shadow(root, 640f, 0.96f);
        Shadow(root, 400f, 0.9f);
        text = UIKit.Shade(UIKit.Strong(root, "", 50, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Bottom, new Vector2(0f, 200f), new Vector2(1640f, 200f)), 0.9f);
        text.lineSpacing = 1.12f;
        textGroup = UIKit.Group(text.gameObject);
        for (int i = 0; i < pages.Length; i++)
        {
            Image d = UIKit.Image(root, "Punto", Res.Sprite("UI/circulo"), UIKit.Alpha(UIKit.Bone, 0.3f));
            UIKit.Place(d.rectTransform, UIKit.Bottom, new Vector2((i - (pages.Length - 1) * 0.5f) * 34f, 52f), new Vector2(16f, 16f));
            dots.Add(d);
        }
        Button nb = UIKit.BigButton(root, "Seguir", 36, UIKit.Mint, Advance, UIKit.BottomRight, new Vector2(-190f, 74f), new Vector2(330f, 100f));
        nextLabel = nb.GetComponentInChildren<Text>();
        Image pill = UIKit.Box(root, "Fondo de saltar", "caja_plana", 40f, UIKit.Alpha(UIKit.Ink, 0.62f), 0.75f);
        UIKit.Place(pill.rectTransform, UIKit.TopRight, new Vector2(-124f, -60f), new Vector2(184f, 70f));
        UIKit.TextButton(root, "Saltar", 32, UIKit.Bone, Finish, UIKit.TopRight, new Vector2(-124f, -60f), new Vector2(200f, 84f));
    }

    static void Shadow(RectTransform root, float height, float alpha)
    {
        Image g = UIKit.Image(root, "Sombra", Res.Sprite("UI/degradado"), new Color(0.02f, 0.03f, 0.07f, alpha));
        g.preserveAspect = false;
        g.rectTransform.anchorMin = new Vector2(0f, 0f); g.rectTransform.anchorMax = new Vector2(1f, 0f);
        g.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        g.rectTransform.sizeDelta = new Vector2(800f, height + 120f);
        g.rectTransform.anchoredPosition = new Vector2(0f, height * 0.5f - 60f);
        g.rectTransform.localScale = new Vector3(1f, -1f, 1f);
    }

    static RawImage Plate(RectTransform root)
    {
        RectTransform rt = UIKit.Node(root, "Lamina");
        rt.anchorMin = rt.anchorMax = UIKit.Center;
        var r = rt.gameObject.AddComponent<RawImage>();
        r.raycastTarget = false;
        r.color = new Color(1f, 1f, 1f, 0f);
        return r;
    }

    void Advance()
    {
        if (leaving || page < 0) return;
        int total = pages[page].Text.Length;
        if (chars < total - 1) { chars = total; return; }
        Next();
    }

    void Next()
    {
        if (page + 1 >= pages.Length) { Finish(); return; }
        page++;
        useA = !useA;
        (useA ? a : b).texture = Res.Texture("Historia/" + pages[page].Image);
        t = 0f; cross = 0f; chars = 0f;
        for (int i = 0; i < dots.Count; i++) dots[i].color = i == page ? UIKit.Mint : UIKit.Alpha(UIKit.Bone, 0.3f);
        nextLabel.text = page == pages.Length - 1 ? lastLabel : "Seguir";
        if (page > 0 && Sfx.I != null) Sfx.I.Panel();
    }

    void Finish()
    {
        if (leaving) return;
        leaving = true;
        done();
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) Advance();
        if (Input.GetKeyDown(KeyCode.Escape)) Finish();
        t += dt;
        cross = Mathf.MoveTowards(cross, 1f, dt / 0.7f);
        RawImage now = useA ? a : b, old = useA ? b : a;
        now.transform.SetSiblingIndex(old.transform.GetSiblingIndex() > now.transform.GetSiblingIndex() ? old.transform.GetSiblingIndex() : now.transform.GetSiblingIndex());
        now.color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, cross));
        if (cross >= 1f) old.color = new Color(1f, 1f, 1f, 0f);
        // la lámina (20:9) llena la pantalla completa, hasta debajo del notch, y se acerca muy despacio
        RectTransform full = (RectTransform)text.canvas.rootCanvas.transform, rt = now.rectTransform;
        float w = Mathf.Max(full.rect.width, full.rect.height * 20f / 9f), h = w * 0.45f;
        rt.sizeDelta = new Vector2(w, h);
        rt.position = full.position;
        rt.anchoredPosition += new Vector2(0f, (full.rect.height - h) * 0.5f); // si sobra de alto, se recorta abajo
        float k = Mathf.Clamp01(t / 14f);
        rt.localScale = Vector3.one * (page % 2 == 0 ? Mathf.Lerp(1.005f, 1.08f, k) : Mathf.Lerp(1.08f, 1.005f, k));
        chars += dt * 34f;
        string s = pages[page].Text;
        int n = Mathf.Clamp(Mathf.FloorToInt(chars), 0, s.Length);
        // se escribe letra por letra, con lo que falta en transparente para que los renglones no brinquen
        text.text = n >= s.Length ? s : s.Substring(0, n) + "<color=#00000000>" + s.Substring(n) + "</color>";
        textGroup.alpha = Mathf.Clamp01(t / 0.4f);
    }
}
