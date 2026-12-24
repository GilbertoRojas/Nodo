using System;
using UnityEngine;
using UnityEngine.UI;

// Ventanas que comparten varias pantallas: ayuda, resultado, confirmación y aviso corto.
public partial class NodoApp
{
    // Explica un modo en tres pasos, con números.
    public void ShowHelp(string title, string icon, Color color, string[] steps, Action onClose)
    {
        RectTransform root = UIKit.Stretch(UIKit.Node(uiRoot, "Ayuda"));
        UIKit.Backdrop(root, new Color(0.02f, 0.03f, 0.08f, 0.78f));
        Image p = UIKit.PanelBox(root, "Panel", UIKit.Center, Vector2.zero, new Vector2(1240f, 820f));
        Transform t = p.transform;
        Image disc = UIKit.Image(t, "Disco", Res.Sprite("UI/circulo"), color);
        UIKit.Place(disc.rectTransform, UIKit.TopLeft, new Vector2(130f, -118f), new Vector2(150f, 150f));
        UIKit.Icon(disc.transform, icon, UIKit.Ink, UIKit.Center, Vector2.zero, 98f);
        UIKit.Title(t, title, 58, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.TopLeft, new Vector2(700f, -118f), new Vector2(920f, 80f));
        for (int i = 0; i < steps.Length; i++)
        {
            float y = -268f - i * 134f;
            Image n = UIKit.Image(t, "Paso", Res.Sprite("UI/circulo"), UIKit.PanelLight);
            UIKit.Place(n.rectTransform, UIKit.TopLeft, new Vector2(130f, y), new Vector2(82f, 82f));
            UIKit.Title(n.transform, (i + 1).ToString(), 42, color, TextAnchor.MiddleCenter, UIKit.Center, Vector2.zero, new Vector2(80f, 60f));
            UIKit.Fit(UIKit.Label(t, steps[i], 32, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.TopLeft, new Vector2(690f, y), new Vector2(960f, 124f)), 20);
        }
        Action old = back;
        Action close = () => { Destroy(root.gameObject); back = old; if (onClose != null) onClose(); };
        UIKit.BigButton(t, "Entendido", 42, UIKit.Mint, close, UIKit.Bottom, new Vector2(0f, 92f), new Vector2(460f, 120f), "ic_ok");
        UIKit.Enter((RectTransform)p.transform.parent);
        if (Sfx.I != null) Sfx.I.Panel();
        back = close;
    }

    // La tarjeta de resultado de los modos: tres sellos, una línea, el premio y qué sigue.
    public void ShowResult(RectTransform ui, string title, string[] names, bool[] got, string line, int earned, string again, Action onAgain, Action onExit)
    {
        RectTransform root = UIKit.Stretch(UIKit.Node(ui, "Resultado"));
        Image bd = UIKit.Backdrop(root, Color.clear);
        UiTween.Run(bd.gameObject, 0.3f, k => bd.color = new Color(0.02f, 0.03f, 0.08f, 0.66f * k));
        Image p = UIKit.PanelBox(root, "Panel", UIKit.Center, Vector2.zero, new Vector2(1060f, 760f));
        Transform t = p.transform;
        UIKit.Fit(UIKit.Title(t, title, 66, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -86f), new Vector2(980f, 90f)), 36);
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * 260f;
            bool on = got[i];
            Image img = UIKit.Image(t, "Sello", Res.Sprite(on ? "UI/sello_on" : "UI/sello_off"), Color.white);
            UIKit.Place(img.rectTransform, UIKit.Top, new Vector2(x, -226f), new Vector2(164f, 164f));
            UIKit.Fit(UIKit.Strong(t, names[i], 28, on ? UIKit.Amber : UIKit.Muted, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(x, -330f), new Vector2(250f, 40f)), 18);
            RectTransform rt = img.rectTransform;
            rt.localScale = Vector3.zero;
            int n = i;
            UiTween.Run(img.gameObject, 0.42f, k => rt.localScale = Vector3.one * Mathf.LerpUnclamped(on ? 2f : 0.6f, 1f, UiTween.Back(k)) * Mathf.Clamp01(k * 8f), null, 0.2f + i * 0.25f);
            if (on) UiTween.Run(root.gameObject, 0.01f, null, () => { if (Sfx.I != null) Sfx.I.Play("sello", 0.7f, 0.9f + n * 0.12f); }, 0.3f + i * 0.25f);
        }
        UIKit.Fit(UIKit.Label(t, line, 30, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -420f), new Vector2(960f, 110f)), 18);
        if (earned > 0)
        {
            Image sp = UIKit.Image(t, "Chispa", Res.Sprite("Piezas/chispa"), UIKit.Hex("FFE08A"));
            UIKit.Place(sp.rectTransform, UIKit.Top, new Vector2(-54f, -520f), new Vector2(76f, 76f));
            Text tx = UIKit.Strong(t, "+0", 48, UIKit.Hex("FFE08A"), TextAnchor.MiddleLeft, UIKit.Top, new Vector2(88f, -520f), new Vector2(180f, 60f));
            UiTween.Run(tx.gameObject, 0.6f, k => tx.text = "+" + Mathf.RoundToInt(earned * k), null, 0.8f);
        }
        UIKit.RoundButton(t, "ic_casa", UIKit.PanelLight, UIKit.Bone, onExit, UIKit.Bottom, new Vector2(-390f, 96f), 112f, true);
        UIKit.BigButton(t, again, 44, UIKit.Mint, onAgain, UIKit.Bottom, new Vector2(80f, 96f), new Vector2(680f, 124f), "ic_jugar");
        UIKit.Enter((RectTransform)p.transform.parent);
    }

    void Confirm(string question, string yes, Action onYes)
    {
        RectTransform root = UIKit.Stretch(UIKit.Node(uiRoot, "Confirmar"));
        UIKit.Backdrop(root, new Color(0.02f, 0.03f, 0.08f, 0.72f));
        Image p = UIKit.PanelBox(root, "Panel", UIKit.Center, Vector2.zero, new Vector2(860f, 420f));
        UIKit.Fit(UIKit.Strong(p.transform, question, 42, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -140f), new Vector2(760f, 160f)), 24);
        Action old = back;
        Action close = () => { Destroy(root.gameObject); back = old; };
        UIKit.BigButton(p.transform, "No", 38, UIKit.PanelLight, close, UIKit.Bottom, new Vector2(-200f, 96f), new Vector2(340f, 112f));
        UIKit.BigButton(p.transform, yes, 38, UIKit.Mint, () => { close(); onYes(); }, UIKit.Bottom, new Vector2(200f, 96f), new Vector2(340f, 112f));
        UIKit.Enter((RectTransform)p.transform.parent);
        back = close;
    }

    void Toast(string text)
    {
        Image b = UIKit.Box(uiRoot, "Aviso", "caja_plana", 40f, UIKit.Alpha(UIKit.Ink, 0.95f), 0.9f);
        UIKit.Place(b.rectTransform, UIKit.Bottom, new Vector2(0f, 120f), new Vector2(1000f, 92f));
        UIKit.Fit(UIKit.Label(b.transform, text, 30, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Center, Vector2.zero, new Vector2(940f, 80f)), 18);
        CanvasGroup g = UIKit.Group(b.gameObject);
        g.blocksRaycasts = false;
        UiTween.Run(b.gameObject, 2.6f, k => g.alpha = Mathf.Clamp01(k * 12f) * Mathf.Clamp01((1f - k) * 5f), () => Destroy(b.gameObject));
    }
}
