using UnityEngine;
using UnityEngine.UI;
using Nodo.Core;

// El menú principal, con Sil parado sobre un canal de silencio.
public partial class NodoApp
{
    FieldView menuField;
    SilView menuSil;
    Transform menuEcho;
    float menuT;

    // El fondo vivo que comparten todas las pantallas del menú: el mismo campo del juego, llenando la pantalla.
    void MenuWorld(int theme, bool showSil, float dim)
    {
        Rig.Fit(16f, null, 0f, 0f);
        menuField = FieldView.Create(worldRoot, Cam, theme);
        menuField.SetFrameless();
        menuField.Field.SetEmitterCount(3);
        TickMenuWorld(0f);
        Image shade = UIKit.Image(uiRoot, "Sombra", null, UIKit.Alpha(UIKit.Ink, dim));
        UIKit.Stretch(shade.rectTransform);
        shade.rectTransform.offsetMin = Vector2.one * -400f; shade.rectTransform.offsetMax = Vector2.one * 400f;
        if (!showSil) return;
        var go = new GameObject("Sil del menú");
        go.transform.SetParent(worldRoot, false);
        menuSil = SilView.Create(go.transform, 5.0f, 32);
        PlaceMenuSil();
    }

    void PlaceMenuSil()
    {
        float half = Cam.orthographicSize * Cam.aspect;
        menuSil.transform.position = new Vector3(Mathf.Min(half * 0.52f, 6.2f), -0.3f, 0f);
    }

    void TickMenuWorld(float dt)
    {
        if (menuField == null) return;
        menuT += dt;
        WaveField f = menuField.Field;
        // tres ondas que se pasean despacio
        f.SetEmitter(0, new EmitterState(Mathf.Sin(menuT * 0.11f) * 5f - 2f, -9.5f + Mathf.Sin(menuT * 0.07f), 1, 0));
        f.SetEmitter(1, new EmitterState(9f + Mathf.Sin(menuT * 0.09f) * 2f, 3f + Mathf.Cos(menuT * 0.13f) * 2.5f, 1, 3));
        f.SetEmitter(2, new EmitterState(-11f, 5f + Mathf.Sin(menuT * 0.10f) * 2f, 1, 5, 0.6f));
        menuField.Redraw(menuT, false);
        if (menuSil != null) menuSil.Tick(new Vector2(Mathf.Sin(menuT * 0.6f) * 0.15f, 0f), 0.05f, 0f, dt, false);
        if (menuEcho != null) menuEcho.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(menuT * 2f) * 6f);
    }

    void BuildMenu()
    {
        SaveData d = SaveSystem.Data;
        int next = SaveSystem.NextLevel();
        MenuWorld(Levels.All[next].Theme, true, 0.26f);
        Music.I.Play("menu");
        RectTransform ui = uiRoot;

        // una sombra del lado de los botones, para que se lean sobre cualquier color
        Image side = UIKit.Image(ui, "Sombra izquierda", Res.Sprite("UI/degradado"), UIKit.Alpha(UIKit.Ink, 0.94f));
        side.preserveAspect = false;
        UIKit.Place(side.rectTransform, UIKit.Left, new Vector2(380f, 0f), new Vector2(1700f, 1600f));
        side.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);

        Image logo = UIKit.Image(ui, "Logo", Res.Sprite("Marca/logo_nodo"), Color.white);
        UIKit.Place(logo.rectTransform, UIKit.TopLeft, new Vector2(520f, -196f), new Vector2(900f, 286f));
        UIKit.Slide(logo.rectTransform, new Vector2(-120f, 0f));
        Text tag = UIKit.Shade(UIKit.Strong(ui, "Prueba tus reflejos, planeación, flexibilidad y memoria.", 32, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.TopLeft, new Vector2(620f, -362f), new Vector2(1000f, 50f)));
        UIKit.Slide(tag.rectTransform, new Vector2(-120f, 0f), 0.06f);

        bool all = SaveSystem.ClearedCount() >= Levels.Count, fresh = SaveSystem.ClearedCount() == 0, ending = all && !d.endingSeen;
        Button play = UIKit.BigButton(ui, ending ? "Ver el final" : all || fresh ? "Jugar" : "Continuar", ending ? 58 : 66, UIKit.Mint,
                                      () => { if (ending) Go(ShowEnding); else if (all) ShowLevels(); else StartLevel(next, false); },
                                      UIKit.TopLeft, new Vector2(470f, -510f), new Vector2(720f, 168f), "ic_jugar");
        UIKit.Slide((RectTransform)play.transform, new Vector2(-160f, 0f), 0.10f);
        string sub = all ? "¡Historia completa! Sellos " + SaveSystem.SealCount() + " de " + Levels.Count * 3 : "Nivel " + (next + 1) + " · " + Levels.All[next].Title;
        Text st = UIKit.Shade(UIKit.Label(ui, sub, 29, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.TopLeft, new Vector2(470f, -618f), new Vector2(720f, 40f)));
        UIKit.Slide(st.rectTransform, new Vector2(-160f, 0f), 0.13f);
        Button lv = UIKit.BigButton(ui, "Niveles", 40, UIKit.Sky, () => ShowLevels(), UIKit.TopLeft, new Vector2(285f, -720f), new Vector2(350f, 124f), "ic_historia");
        UIKit.Slide((RectTransform)lv.transform, new Vector2(-160f, 0f), 0.16f);
        Button md = UIKit.BigButton(ui, "Modos", 40, UIKit.Amber, ShowModes, UIKit.TopLeft, new Vector2(655f, -720f), new Vector2(350f, 124f), "ic_marea");
        UIKit.Slide((RectTransform)md.transform, new Vector2(-160f, 0f), 0.19f);
        if (!SaveSystem.DailyDoneToday() && SaveSystem.ClearedCount() >= 3)
        {
            // un puntito que avisa que hay reto nuevo
            Image dot = UIKit.Image(md.transform, "Aviso", Res.Sprite("UI/circulo"), UIKit.Coral);
            UIKit.Place(dot.rectTransform, UIKit.TopRight, new Vector2(-14f, -10f), new Vector2(38f, 38f));
        }

        // la barra de abajo
        string[] icons = { "ic_taller", "ic_bitacora", "ic_mente", "ic_opciones" };
        string[] names = { "Taller", "Bitácora", "Tu mente", "Opciones" };
        Color[] cols = { UIKit.Violet, UIKit.Sky, UIKit.Mint, UIKit.Muted };
        System.Action[] acts = { ShowWorkshop, () => ShowLogbook(), ShowMind, ShowOptions };
        for (int i = 0; i < 4; i++)
        {
            float x = 172f + i * 199f;
            Button b = UIKit.RoundButton(ui, icons[i], UIKit.Alpha(UIKit.Panel, 0.95f), cols[i], acts[i], UIKit.BottomLeft, new Vector2(x, 148f), 116f);
            UIKit.Shade(UIKit.Strong(b.transform, names[i], 27, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Bottom, new Vector2(0f, -28f), new Vector2(200f, 38f)));
            UIKit.Slide((RectTransform)b.transform, new Vector2(0f, -120f), 0.20f + i * 0.04f);
        }
        UIKit.SparkChip(ui, UIKit.TopRight, new Vector2(-130f, -62f), ShowWorkshop);
        if (!IsTouch) UIKit.RoundButton(ui, "ic_salir", UIKit.Alpha(UIKit.Panel, 0.92f), UIKit.Bone, Quit, UIKit.BottomRight, new Vector2(-72f, 70f), 88f);
        back = () => Confirm("¿Quieres salir de Nodo?", "Salir", Quit);
    }
}
