using UnityEngine;
using UnityEngine.UI;
using Nodo.Core;

// Los modos además de la historia: reto del día, copia la onda, adivina el silencio y marea.
public partial class NodoApp
{
    void BuildModes()
    {
        SaveData d = SaveSystem.Data;
        MenuWorld(1, false, 0.70f);
        Music.I.Play("menu");
        back = ShowMenu;
        RectTransform ui = uiRoot;
        UIKit.BackButton(ui, ShowMenu);
        UIKit.SparkChip(ui, UIKit.TopRight, new Vector2(-130f, -62f), ShowWorkshop);
        UIKit.Title(ui, "Modos", 76, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -78f), new Vector2(900f, 100f));

        bool done = SaveSystem.DailyDoneToday();
        int streak = SaveSystem.CurrentStreak();
        Transform a = ModeCard(0, "ic_calendario", UIKit.Amber, "Reto del día", done ? "Resuelto. Mañana hay otro." : "Uno nuevo cada día, igual para todos.",
                               streak > 0 ? "Racha de " + streak + (streak == 1 ? " día" : " días") : "Gana +" + Rewards.Daily + " chispas");
        UIKit.BigButton(a, done ? "Repetir" : "Jugar", 38, UIKit.Amber, () => PlayChallenge(true, ChallengeDifficulty.Medio), UIKit.Bottom, new Vector2(0f, 86f), new Vector2(330f, 112f), "ic_jugar");

        Transform b = ModeCard(1, "ic_copia", UIKit.Mint, "Copia la onda", "Acomoda las bocinas hasta que tu canal quede dentro de la línea.", "Resueltos " + d.challengesSolved);
        string[] n = { "Fácil", "Medio", "Difícil" };
        for (int i = 0; i < 3; i++)
        {
            var dif = (ChallengeDifficulty)i;
            UIKit.BigButton(b, n[i], 30, i == 0 ? UIKit.Mint : i == 1 ? UIKit.Sky : UIKit.Coral, () => PlayChallenge(false, dif), UIKit.Bottom, new Vector2((i - 1) * 126f, 86f), new Vector2(120f, 100f));
        }

        Transform c = ModeCard(2, "ic_adivina", UIKit.Sky, "Adivina el silencio", "Lee las crestas y los valles. ¿Dónde se borran las ondas?", "Tu mejor: " + d.predictBest + " de 15");
        UIKit.BigButton(c, "Jugar", 38, UIKit.Sky, PlayPrediction, UIKit.Bottom, new Vector2(0f, 86f), new Vector2(330f, 112f), "ic_jugar");

        Transform t = ModeCard(3, "ic_marea", UIKit.Coral, "Marea", "Sin fin y cada vez más rápido. Un solo intento.", "Tu récord: " + d.tideBest);
        UIKit.BigButton(t, "Jugar", 38, UIKit.Coral, PlayTide, UIKit.Bottom, new Vector2(0f, 86f), new Vector2(330f, 112f), "ic_jugar");
    }

    Transform ModeCard(int i, string icon, Color color, string title, string text, string foot)
    {
        float x = (i - 1.5f) * 446f;
        Image p = UIKit.PanelBox(uiRoot, title, UIKit.Center, new Vector2(x, -52f), new Vector2(420f, 760f));
        Transform t = p.transform;
        Image disc = UIKit.Image(t, "Disco", Res.Sprite("UI/circulo"), color);
        UIKit.Place(disc.rectTransform, UIKit.Top, new Vector2(0f, -134f), new Vector2(184f, 184f));
        UIKit.Icon(disc.transform, icon, UIKit.Ink, UIKit.Center, Vector2.zero, 118f);
        UIKit.Fit(UIKit.Title(t, title, 42, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -280f), new Vector2(380f, 60f)), 24);
        UIKit.Label(t, text, 28, UIKit.Muted, TextAnchor.UpperCenter, UIKit.Top, new Vector2(0f, -414f), new Vector2(350f, 190f));
        UIKit.Fit(UIKit.Strong(t, foot, 28, color, TextAnchor.MiddleCenter, UIKit.Bottom, new Vector2(0f, 182f), new Vector2(370f, 44f)), 18);
        UIKit.Slide((RectTransform)p.transform.parent, new Vector2(0f, -90f), i * 0.05f);
        return t;
    }
}
