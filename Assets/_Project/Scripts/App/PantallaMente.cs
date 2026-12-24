using UnityEngine;
using UnityEngine.UI;
using Nodo.Core;

// Tu mente en Nodo: cuánto se ha puesto a trabajar cada habilidad jugando.
public partial class NodoApp
{
    static readonly string[] skillTips =
    {
        "Imaginar por dónde van a pasar los canales.", "Pensar el orden de tus ajustes antes de moverte.", "Recordar el camino cuando el campo se apaga.",
        "Sentir el latido y cruzar a tiempo.", "Cambiar de idea cuando el patrón cambia.", "Reaccionar rápido sin salirte del canal."
    };

    void BuildMind()
    {
        SaveData d = SaveSystem.Data;
        MenuWorld(3, false, 0.84f);
        Music.I.Play("menu");
        back = ShowMenu;
        RectTransform ui = uiRoot;
        UIKit.BackButton(ui, ShowMenu);
        UIKit.Title(ui, "Tu mente en Nodo", 72, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Top, new Vector2(0f, -72f), new Vector2(1100f, 96f));

        int max = 10, best = 0, total = 0;
        for (int i = 0; i < 6; i++) { max = Mathf.Max(max, d.skillPoints[i]); total += d.skillPoints[i]; if (d.skillPoints[i] > d.skillPoints[best]) best = i; }
        RectTransform box = UIKit.Place(UIKit.Node(ui, "Radar"), UIKit.Center, new Vector2(-470f, -24f), new Vector2(640f, 640f));
        Image bg = UIKit.Image(box, "Fondo", Res.Sprite("UI/radar_fondo"), UIKit.Alpha(UIKit.Muted, 0.7f));
        UIKit.Place(bg.rectTransform, UIKit.Center, Vector2.zero, new Vector2(520f, 520f));
        RectTransform shape = UIKit.Place(UIKit.Node(box, "Forma"), UIKit.Center, Vector2.zero, new Vector2(609f, 609f)); // el radar dibuja al 80 % de su caja
        RadarGraphic radar = shape.gameObject.AddComponent<RadarGraphic>();
        radar.color = UIKit.Alpha(UIKit.Mint, 0.62f);
        radar.raycastTarget = false;
        var values = new float[6];
        for (int i = 0; i < 6; i++) values[i] = d.skillPoints[i] / (float)max;
        radar.SetValues(values);
        for (int i = 0; i < 6; i++)
        {
            Image disc = UIKit.Image(box, "Disco", Res.Sprite("UI/circulo"), UIKit.Panel);
            UIKit.Place(disc.rectTransform, UIKit.Center, RadarGraphic.Corner(i, 312f), new Vector2(98f, 98f));
            UIKit.Icon(disc.transform, Skills.Icons[i], SkillColors.Get(i), UIKit.Center, Vector2.zero, 64f);
        }

        for (int i = 0; i < 6; i++)
        {
            float y = 300f - i * 98f;
            Image row = UIKit.Box(ui, Skills.Names[i], "caja_plana", 40f, UIKit.Alpha(UIKit.Panel, 0.95f), 0.8f);
            UIKit.Place(row.rectTransform, UIKit.Center, new Vector2(440f, y), new Vector2(900f, 88f));
            UIKit.Icon(row.transform, Skills.Icons[i], SkillColors.Get(i), UIKit.Left, new Vector2(54f, 0f), 56f);
            UIKit.Strong(row.transform, Skills.Names[i], 31, UIKit.Bone, TextAnchor.MiddleLeft, UIKit.Left, new Vector2(270f, 16f), new Vector2(330f, 40f));
            UIKit.Fit(UIKit.Label(row.transform, skillTips[i], 21, UIKit.Muted, TextAnchor.MiddleLeft, UIKit.Left, new Vector2(400f, -20f), new Vector2(590f, 32f)), 15);
            UIKit.Strong(row.transform, d.skillPoints[i].ToString(), 42, SkillColors.Get(i), TextAnchor.MiddleRight, UIKit.Right, new Vector2(-86f, 0f), new Vector2(120f, 60f));
            UIKit.Slide(row.rectTransform, new Vector2(140f, 0f), 0.04f * i);
        }
        string sum = total == 0 ? "Todavía no hay práctica registrada. Juega un nivel y vuelve." : "Lo que más has practicado: " + Skills.Names[best].ToLower() + ".   ·   Retos resueltos: " + d.challengesSolved + "   ·   Marea: " + d.tideBest + "   ·   Adivina: " + d.predictBest + " de 15";
        UIKit.Fit(UIKit.Strong(ui, sum, 30, UIKit.Bone, TextAnchor.MiddleCenter, UIKit.Bottom, new Vector2(0f, 112f), new Vector2(1700f, 46f)), 18);
        UIKit.Fit(UIKit.Label(ui, "Los puntos cuentan cuánto has puesto a trabajar cada habilidad jugando. No son una calificación ni miden tu inteligencia.", 24, UIKit.Muted, TextAnchor.MiddleCenter, UIKit.Bottom, new Vector2(0f, 60f), new Vector2(1700f, 44f)), 16);
    }
}
