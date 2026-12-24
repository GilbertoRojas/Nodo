using UnityEngine;
using UnityEngine.UI;
using Nodo.Core;

// La Bitácora: una tarjeta por nivel con la física real que se acaba de usar.
public partial class NodoApp
{
    int logPage;

    void BuildLogbook(int card)
    {
        if (card >= 0) logPage = card / 8;
        MenuWorld(1, false, 0.80f);
        Music.I.Play("menu");
        back = ShowMenu;
        RectTransform ui = uiRoot;
        UIKit.BackButton(ui, ShowMenu);
        SaveData d = SaveSystem.Data;
        UIKit.Title(ui, "Bitácora", 72, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -66f), new Vector2(900f, 96f));
        UIKit.Label(ui, "Todo esto pasa de verdad. Cada nivel que pasas abre una tarjeta: " + SaveSystem.ClearedCount() + " de " + Levels.Count + ".", 28, UIKit.Muted, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -132f), new Vector2(1300f, 44f));
        if (logPage == 1) UIKit.RoundButton(ui, "ic_izq", UIKit.PanelLight, UIKit.Bone, () => { logPage = 0; Build(() => BuildLogbook(-1)); }, UIKit.Bottom, new Vector2(-110f, 66f), 92f);
        else UIKit.RoundButton(ui, "ic_der", UIKit.PanelLight, UIKit.Bone, () => { logPage = 1; Build(() => BuildLogbook(-1)); }, UIKit.Bottom, new Vector2(110f, 66f), 92f);
        UIKit.Strong(ui, (logPage + 1) + " / 2", 34, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Bottom, new Vector2(0f, 66f), new Vector2(140f, 50f));
        for (int k = 0; k < 8; k++)
        {
            int i = logPage * 8 + k;
            bool open = d.cleared[i];
            Vector2 at = new Vector2((k % 4 - 1.5f) * 440f, 146f - (k / 4) * 378f);
            Button b = UIKit.CardButton(ui, "Tarjeta " + (i + 1), open ? UIKit.PanelLight : UIKit.Panel, () => ShowCard(i), UIKit.Center, at, new Vector2(416f, 356f));
            Image img = UIKit.Image(b.transform, "Imagen", Res.Sprite(open ? "Bitacora/" + DiscoveryTexts.Images[i] : "Bitacora/bit_bloqueada"), Color.white);
            UIKit.Place(img.rectTransform, UIKit.Top, new Vector2(0f, -134f), new Vector2(384f, 240f));
            UIKit.Fit(UIKit.Strong(b.transform, open ? DiscoveryTexts.Titles[i] : "Pasa el nivel " + (i + 1), 29, open ? UIKit.Bone : UIKit.Muted, TextAnchor.MiddleCenter, UIKit.Bottom, new Vector2(0f, 50f), new Vector2(390f, 78f)), 18);
            b.interactable = open;
            UIKit.Enter((RectTransform)b.transform, 0.025f * k, 0.8f);
        }
        if (card >= 0 && d.cleared[card]) ShowCard(card);
    }

    void ShowCard(int i)
    {
        RectTransform root = UIKit.Stretch(UIKit.Node(uiRoot, "Tarjeta"));
        UIKit.Backdrop(root, new Color(0.02f, 0.03f, 0.08f, 0.82f));
        Image p = UIKit.PanelBox(root, "Panel", UIKit.Center, Vector2.zero, new Vector2(1760f, 930f));
        Transform t = p.transform;
        Image img = UIKit.Image(t, "Ilustracion", Res.Sprite("Bitacora/" + DiscoveryTexts.Images[i]), Color.white);
        UIKit.Place(img.rectTransform, UIKit.Left, new Vector2(432f, 78f), new Vector2(760f, 475f));
        System.Action close = () => { Destroy(root.gameObject); back = ShowMenu; };
        UIKit.Strong(t, "Nivel " + (i + 1) + " · " + Levels.All[i].Title, 30, UIKit.Amber, TextAnchor.MiddleLeft, UIKit.TopLeft, new Vector2(1280f, -70f), new Vector2(840f, 44f));
        UIKit.Fit(UIKit.Title(t, DiscoveryTexts.Titles[i], 56, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.TopLeft, new Vector2(1280f, -134f), new Vector2(840f, 76f)), 32);
        UIKit.Fit(UIKit.Label(t, DiscoveryTexts.Bodies[i], 30, UIKit.Bone, TextAnchor.UpperLeft, UIKit.TopLeft, new Vector2(1280f, -396f), new Vector2(840f, 410f)), 20);
        Image tip = UIKit.Box(t, "Pruebalo", "caja_plana", 40f, UIKit.Alpha(UIKit.MintDeep, 0.30f), 0.9f);
        UIKit.Place(tip.rectTransform, UIKit.TopLeft, new Vector2(1280f, -700f), new Vector2(850f, 150f));
        UIKit.Icon(tip.transform, "ic_mano", UIKit.Mint, UIKit.Left, new Vector2(58f, 0f), 70f);
        UIKit.Fit(UIKit.Label(tip.transform, "Pruébalo: " + DiscoveryTexts.Tries[i], 27, UIKit.Mint, TextAnchor.MiddleLeft, UIKit.Left, new Vector2(470f, 0f), new Vector2(720f, 136f)), 18);
        UIKit.Fit(UIKit.Label(t, "Fuente: " + DiscoveryTexts.Sources[i], 21, UIKit.Muted, TextAnchor.MiddleLeft, UIKit.BottomLeft, new Vector2(1280f, 62f), new Vector2(840f, 56f)), 15);
        UIKit.BigButton(t, "Listo", 38, UIKit.Mint, close, UIKit.BottomLeft, new Vector2(432f, 150f), new Vector2(360f, 110f), "ic_ok");
        UIKit.Enter((RectTransform)p.transform.parent);
        if (Sfx.I != null) Sfx.I.Panel();
        back = close;
    }
}
