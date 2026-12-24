using UnityEngine;
using UnityEngine.UI;

// Opciones y créditos.
public partial class NodoApp
{
    int resetPresses;

    void BuildOptions()
    {
        SaveData d = SaveSystem.Data;
        MenuWorld(0, false, 0.76f);
        Music.I.Play("menu");
        back = ShowMenu;
        resetPresses = 0;
        RectTransform ui = uiRoot;
        UIKit.BackButton(ui, ShowMenu);
        UIKit.Title(ui, "Opciones", 72, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -72f), new Vector2(900f, 96f));

        // columna izquierda: sonido y juego
        Volume("ic_musica", "Música", d.musicVolume, v => d.musicVolume = v, new Vector2(-470f, 318f));
        Volume("ic_sonido", "Efectos", d.soundVolume, v => { d.soundVolume = v; Synth.SetVolume(v); }, new Vector2(-470f, 214f));
        System.Action save = () => { SaveSystem.Save(); ApplyOptions(); };
        UIKit.Toggle(ui, "ic_vibrar", "Vibración", d.vibration, v => { d.vibration = v; save(); Haptics.Tap(); }, UIKit.Center, new Vector2(-470f, 110f), 860f);
        UIKit.Toggle(ui, "ic_reiniciar", "Cámara lenta al ajustar una bocina", d.slowAssist, v => { d.slowAssist = v; save(); }, UIKit.Center, new Vector2(-470f, 12f), 860f);
        UIKit.Toggle(ui, "ic_ojo", "Colores para daltonismo", d.colorMode == 1, v => { d.colorMode = v ? 1 : 0; save(); if (menuField != null) menuField.SetTheme(0); }, UIKit.Center, new Vector2(-470f, -86f), 860f);
        UIKit.Toggle(ui, "ic_pista", "Menos efectos (sin temblor ni brillos)", d.lessEffects, v => { d.lessEffects = v; save(); }, UIKit.Center, new Vector2(-470f, -184f), 860f);
        if (IsTouch) UIKit.Toggle(ui, "ic_mano", "Joystick del lado derecho", d.leftHanded, v => { d.leftHanded = v; save(); }, UIKit.Center, new Vector2(-470f, -282f), 860f);
        else UIKit.Toggle(ui, "ic_salir", "Pantalla completa", Screen.fullScreen, v => Screen.fullScreen = v, UIKit.Center, new Vector2(-470f, -282f), 860f);

        // columna derecha: los controles de las dos plataformas, primero los del aparato en el que se juega
        Controls(IsTouch, new Vector2(470f, 196f));
        Controls(!IsTouch, new Vector2(470f, -166f));

        UIKit.BigButton(ui, "Ver la historia", 30, UIKit.Sky, () => Go(ShowIntro), UIKit.Bottom, new Vector2(-690f, 90f), new Vector2(400f, 100f), "ic_historia");
        UIKit.BigButton(ui, "Créditos", 30, UIKit.PanelLight, ShowCredits, UIKit.Bottom, new Vector2(-250f, 90f), new Vector2(400f, 100f), "ic_info");
        Button r = UIKit.BigButton(ui, "Borrar mi progreso", 28, UIKit.PanelLight, null, UIKit.Bottom, new Vector2(470f, 90f), new Vector2(860f, 100f));
        Text rt = r.GetComponentInChildren<Text>();
        r.onClick.AddListener(() =>
        {
            resetPresses++;
            if (resetPresses == 1) { rt.text = "¿Seguro? Toca otra vez para borrar todo"; r.GetComponent<Image>().color = UIKit.Coral; rt.color = UIKit.Ink; }
            else if (resetPresses == 2) { SaveSystem.ResetAll(); ApplyOptions(); rt.text = "Progreso borrado"; UIKit.Enable(r, false); }
        });
    }

    void Volume(string icon, string text, float value, System.Action<float> set, Vector2 pos)
    {
        Image row = UIKit.Box(uiRoot, text, "caja_panel", 52f, UIKit.PanelLight);
        UIKit.Place(row.rectTransform, UIKit.Center, pos, new Vector2(860f, 92f));
        UIKit.Icon(row.transform, icon, UIKit.Mint, UIKit.Left, new Vector2(52f, 0f), 48f);
        UIKit.Label(row.transform, text, 28, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.Left, new Vector2(194f, 0f), new Vector2(200f, 60f));
        Text n = UIKit.Strong(row.transform, Mathf.RoundToInt(value * 100f).ToString(), 32, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Right, new Vector2(-58f, 0f), new Vector2(90f, 50f));
        UIKit.Slider(row.transform, value, v => { set(v); n.text = Mathf.RoundToInt(v * 100f).ToString(); SaveSystem.SaveSoon(); }, UIKit.Left, new Vector2(520f, 0f), 440f);
    }

    void Controls(bool touch, Vector2 pos)
    {
        Image p = UIKit.PanelBox(uiRoot, "Controles", UIKit.Center, pos, new Vector2(900f, 344f));
        Transform t = p.transform;
        UIKit.Icon(t, touch ? "ic_mano" : "ic_opciones", UIKit.Amber, UIKit.TopLeft, new Vector2(58f, -48f), 54f);
        UIKit.Title(t, touch ? "Controles en celular" : "Controles en computadora", 36, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.TopLeft, new Vector2(440f, -48f), new Vector2(680f, 50f));
        string[,] rows = touch
            ? new[,] { { "Mover a Sil", "arrastra el pulgar en un espacio libre" }, { "Mover una bocina", "tócala y arrástrala por su riel" }, { "Tono y desfase", "toca la bocina y usa los botones" }, { "Reiniciar y pausa", "botones de arriba a la derecha" }, { "Regresar", "botón o gesto de atrás del celular" } }
            : new[,] { { "Mover a Sil", "W A S D o las flechas" }, { "Mover una bocina", "clic y arrastrar por su riel" }, { "Tono", "teclas 1 a 4 (Tab cambia de bocina)" }, { "Desfase", "teclas Q y E" }, { "Reiniciar y pausa", "R y Esc" } };
        for (int i = 0; i < 5; i++)
        {
            float y = -106f - i * 47f;
            UIKit.Strong(t, rows[i, 0], 26, UIKit.Mint, TextAnchor.MiddleLeft, UIKit.TopLeft, new Vector2(176f, y), new Vector2(290f, 40f));
            UIKit.Fit(UIKit.Label(t, rows[i, 1], 25, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.TopLeft, new Vector2(606f, y), new Vector2(550f, 40f)), 16);
        }
    }

    void BuildCredits()
    {
        MenuWorld(3, true, 0.78f);
        menuSil.transform.position = new Vector3(Cam.orthographicSize * Cam.aspect * 0.66f, -0.6f, 0f);
        Music.I.Play("final");
        back = ShowMenu;
        RectTransform ui = uiRoot;
        UIKit.BackButton(ui, ShowMenu);
        RectTransform c = UIKit.Stretch(UIKit.Node(ui, "Contenido"));
        Image logo = UIKit.Image(c, "Logo", Res.Sprite("Marca/logo_nodo"), Color.white);
        UIKit.Place(logo.rectTransform, UIKit.Top, new Vector2(-260f, -170f), new Vector2(760f, 242f));
        UIKit.Title(c, "Un juego de Gilberto Rojas Juárez", 46, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(-260f, -348f), new Vector2(1200f, 60f));
        UIKit.Label(c, "Universidad Tecnológica de Puebla\nOptativa I: Creación de videojuegos", 29, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(-260f, -424f), new Vector2(1200f, 90f));
        string[,] rows =
        {
            { "Imágenes, música y efectos", "dibujados y sintetizados por código para Nodo" },
            { "Letras", "Fredoka y Poppins, licencia SIL Open Font" },
            { "Hecho con", "Unity y C#" },
            { "Privacidad", "Nodo no recopila datos: tu avance se queda en tu aparato" },
            { "Gracias", "a quienes lo probaron, y a ti por jugar" }
        };
        for (int i = 0; i < 5; i++)
        {
            float y = -540f - i * 66f;
            UIKit.Strong(c, rows[i, 0], 28, UIKit.Mint, TextAnchor.MiddleRight, UIKit.Top, new Vector2(-590f, y), new Vector2(480f, 44f));
            UIKit.Fit(UIKit.Label(c, rows[i, 1], 28, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.Top, new Vector2(20f, y), new Vector2(700f, 44f)), 18);
        }
        UIKit.Label(c, "Versión " + Version, 24, UIKit.Muted, TextAnchor.MiddleCenter, UIKit.Bottom, new Vector2(-260f, 74f), new Vector2(500f, 40f));
        CanvasGroup g = UIKit.Group(c.gameObject);
        UiTween.Run(c.gameObject, 0.8f, k => g.alpha = k);
    }
}
