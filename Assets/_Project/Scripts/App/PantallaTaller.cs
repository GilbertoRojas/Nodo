using System;
using UnityEngine;
using UnityEngine.UI;
using Nodo.Core;

// El Taller: cambiar el cuerpo, la antena, la mirada, la estela y los colores de Sil, y cómo se ven los ecos.
// Las piezas se pagan con chispas que se ganan jugando.
public partial class NodoApp
{
    int shopTab;
    Transform shopGrid;
    SpriteRenderer echoBody, echoFace;
    Text shopName;

    void BuildWorkshop()
    {
        MenuWorld(0, true, 0.10f);
        Music.I.Play("menu");
        back = ShowMenu;
        RectTransform ui = uiRoot;
        // Sil va a la izquierda y las piezas a la derecha
        float half = Cam.orthographicSize * Cam.aspect;
        menuSil.transform.position = new Vector3(-half * 0.54f, -0.45f, 0f);
        menuEcho = new GameObject("Eco de muestra").transform;
        menuEcho.SetParent(worldRoot, false);
        menuEcho.position = menuSil.transform.position + new Vector3(0f, 0.2f, 0f);
        SpriteFactory.Add(menuEcho, "Brillo", Res.World("Piezas/particula", 7.5f), 30, UIKit.Alpha(UIKit.Coral, 0.35f));
        echoBody = SpriteFactory.Add(menuEcho, "Cuerpo", null, 33, Color.white);
        echoFace = SpriteFactory.Add(menuEcho, "Cara", null, 34, Color.white);

        UIKit.BackButton(ui, ShowMenu);
        UIKit.Shade(UIKit.Title(ui, "Taller", 72, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.TopLeft, new Vector2(390f, -72f), new Vector2(480f, 90f)));
        shopName = UIKit.Shade(UIKit.Strong(ui, "", 40, UIKit.Bone, TextAnchor.MiddleCenter, new Vector2(0.23f, 0f), new Vector2(0f, 92f), new Vector2(700f, 56f)));

        Image p = UIKit.PanelBox(ui, "Piezas", UIKit.Right, new Vector2(-560f, 0f), new Vector2(1060f, 1010f));
        Transform t = p.transform;
        UIKit.SparkChip(t, UIKit.TopRight, new Vector2(-124f, -62f));
        for (int c = 0; c < Catalog.Categories; c++)
        {
            int cat = c;
            bool on = c == shopTab;
            Button b = UIKit.CardButton(t, "Pestana", on ? UIKit.Mint : UIKit.PanelLight, () => { shopTab = cat; Build(BuildWorkshop); }, UIKit.TopLeft, new Vector2(102f + c * 160f, -62f), new Vector2(152f, 76f));
            UIKit.Fit(UIKit.Strong(b.transform, Catalog.CategoryNames[c], 29, on ? UIKit.Ink : UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Center, Vector2.zero, new Vector2(138f, 60f)), 16);
        }
        shopGrid = UIKit.Stretch(UIKit.Node(t, "Piezas"));
        FillShop();
    }

    void FillShop()
    {
        foreach (Transform c in shopGrid) Destroy(c.gameObject);
        SaveData d = SaveSystem.Data;
        Item[] items = Catalog.Items[shopTab];
        for (int i = 0; i < items.Length; i++)
        {
            int k = i;
            bool own = SaveSystem.Owns(shopTab, i), worn = d.worn[shopTab] == i, can = own || d.sparks >= items[i].Price;
            Vector2 at = new Vector2(138f + (i % 4) * 261f, -262f - (i / 4) * 262f);
            Button b = UIKit.CardButton(shopGrid, items[i].Name, worn ? UIKit.Hex("2C5A66") : UIKit.PanelLight, () => TryItem(k), UIKit.TopLeft, at, new Vector2(248f, 248f));
            if (worn) { Image ln = UIKit.Box(b.transform, "Puesto", "caja_linea", 48f, UIKit.Mint); UIKit.Stretch(ln.rectTransform); }
            Thumb(b.transform, shopTab, i, own);
            UIKit.Fit(UIKit.Strong(b.transform, items[i].Name, 27, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Bottom, new Vector2(0f, own ? 32f : 66f), new Vector2(230f, 36f)), 16);
            if (own) continue;
            Image pr = UIKit.Image(b.transform, "Chispa", Res.Sprite("Piezas/chispa"), can ? UIKit.Hex("FFE08A") : UIKit.Muted);
            UIKit.Place(pr.rectTransform, UIKit.Bottom, new Vector2(-32f, 28f), new Vector2(46f, 46f));
            UIKit.Strong(b.transform, items[i].Price.ToString(), 32, can ? UIKit.Hex("FFE08A") : UIKit.Muted, TextAnchor.MiddleLeft, UIKit.Bottom, new Vector2(44f, 28f), new Vector2(100f, 44f));
        }

        // los colores son libres
        if (shopTab == Catalog.Body) Swatches("Color del cuerpo", Catalog.BodyColors, d.bodyColor, i => d.bodyColor = i);
        else if (shopTab == Catalog.Antenna || shopTab == Catalog.Trail) Swatches(shopTab == Catalog.Trail ? "Color de la antena y la estela" : "Color de la antena", Catalog.AntennaColors, d.antennaColor, i => d.antennaColor = i);
        else if (shopTab == Catalog.Echo) Swatches("Color de los ecos", Catalog.EchoColors, d.echoColor, i => d.echoColor = i);
        else UIKit.Label(shopGrid, "Ganas chispas con cada sello nuevo, en los retos y en Marea.", 27, UIKit.Muted, TextAnchor.MiddleCenter, UIKit.Bottom, new Vector2(0f, 96f), new Vector2(960f, 60f));
        RefreshPreview();
    }

    void Thumb(Transform card, int category, int i, bool own)
    {
        SaveData d = SaveSystem.Data;
        float a = own ? 1f : 0.55f;
        if (category == Catalog.Echo)
        {
            string f = Catalog.Items[category][i].File;
            Image e = UIKit.Image(card, "Eco", Res.Sprite("Ecos/eco_" + f), UIKit.Alpha(UIKit.Hex(Catalog.EchoColors[d.echoColor]), a));
            UIKit.Place(e.rectTransform, UIKit.Top, new Vector2(0f, -92f), new Vector2(156f, 156f));
            Image c = UIKit.Image(card, "Cara", Res.Sprite("Ecos/cara_" + f), new Color(1f, 1f, 1f, a));
            UIKit.Place(c.rectTransform, UIKit.Top, new Vector2(0f, -92f), new Vector2(156f, 156f));
            return;
        }
        if (category == Catalog.Trail)
        {
            string[] sprite = { "Piezas/particula", "Piezas/onda", "Piezas/onda", "Piezas/nota", "Piezas/chispa" };
            float[] size = { 62f, 40f, 92f, 72f, 72f };
            Color col = UIKit.Hex(Catalog.AntennaColors[d.antennaColor]);
            for (int n = 0; n < 3; n++)
            {
                float s = size[i] * (i == 2 ? 0.5f + 0.4f * n : 0.7f + 0.2f * n);
                Image m = UIKit.Image(card, "Muestra", Res.Sprite(sprite[i]), UIKit.Alpha(Color.Lerp(col, Color.white, 0.25f), a * (0.4f + 0.3f * n)));
                UIKit.Place(m.rectTransform, UIKit.Top, new Vector2((n - 1) * 62f, -92f + (n % 2 == 0 ? -12f : 14f)), new Vector2(s, s));
            }
            return;
        }
        int bo = category == Catalog.Body ? i : d.worn[0], an = category == Catalog.Antenna ? i : d.worn[1], ey = category == Catalog.Eyes ? i : d.worn[2];
        RectTransform r = SilBadge.Create(card, 176f, bo, an, ey, d.bodyColor, d.antennaColor);
        UIKit.Place(r, UIKit.Top, new Vector2(0f, -92f), new Vector2(176f, 176f));
        UIKit.Group(r.gameObject).alpha = a;
    }

    void Swatches(string title, string[] colors, int current, Action<int> set)
    {
        UIKit.Label(shopGrid, title, 26, UIKit.Muted, TextAnchor.MiddleCenter, UIKit.Bottom, new Vector2(0f, 176f), new Vector2(900f, 40f));
        for (int i = 0; i < colors.Length; i++)
        {
            int k = i;
            float x = (i - (colors.Length - 1) * 0.5f) * 98f;
            if (i == current) { Image r = UIKit.Image(shopGrid, "Elegido", Res.Sprite("UI/medidor"), UIKit.Bone); UIKit.Place(r.rectTransform, UIKit.Bottom, new Vector2(x, 92f), new Vector2(102f, 102f)); }
            Button b = UIKit.RoundButton(shopGrid, "circulo", UIKit.Hex(colors[i]), Color.clear, () => { set(k); SaveSystem.Save(); FillShop(); if (menuSil != null) menuSil.Pop(0.2f); }, UIKit.Bottom, new Vector2(x, 92f), 74f);
            b.name = "Color " + i;
        }
    }

    void TryItem(int i)
    {
        Item it = Catalog.Items[shopTab][i];
        if (SaveSystem.Owns(shopTab, i))
        {
            SaveSystem.Data.worn[shopTab] = i;
            SaveSystem.Save();
            FillShop();
            menuSil.Pop(0.25f);
            return;
        }
        if (SaveSystem.Data.sparks < it.Price)
        {
            if (Sfx.I != null) Sfx.I.Play("error", 0.6f);
            Toast("Te faltan " + (it.Price - SaveSystem.Data.sparks) + " chispas. Gana sellos o juega Marea.");
            return;
        }
        Confirm("¿Cambiar " + it.Price + " chispas por «" + it.Name + "»?", "Sí", () =>
        {
            SaveSystem.Buy(shopTab, i);
            if (Sfx.I != null) Sfx.I.Play("desbloqueo", 0.8f);
            Haptics.Win();
            Build(BuildWorkshop);
            menuSil.Pop(0.45f);
            Fx.I.Burst(menuSil.transform.position, UIKit.Hex("FFE08A"), 26, 7f, 0.6f, true);
        });
    }

    void RefreshPreview()
    {
        SaveData d = SaveSystem.Data;
        bool echo = shopTab == Catalog.Echo;
        menuSil.SetVisible(!echo);
        menuEcho.gameObject.SetActive(echo);
        menuSil.Dress(d);
        string f = Catalog.Items[Catalog.Echo][d.worn[Catalog.Echo]].File;
        echoBody.sprite = Res.World("Ecos/eco_" + f, 4.2f);
        echoBody.color = UIKit.Hex(Catalog.EchoColors[d.echoColor]);
        echoFace.sprite = Res.World("Ecos/cara_" + f, 4.2f);
        shopName.text = echo ? "Así se ven los ecos" : "Así se ve Sil";
    }
}
