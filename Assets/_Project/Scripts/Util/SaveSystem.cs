using System;
using System.IO;
using UnityEngine;
using Nodo.Core;

// Progreso guardado en un JSON dentro de la carpeta de datos de la app. Sirve igual en Windows y Android.
// Nada sale del teléfono: no hay cuentas, ni servidores, ni anuncios.
[Serializable]
public class SaveData
{
    public int version = 4;
    public int unlocked = 1;                    // niveles abiertos
    public float[] bestTime = new float[16];    // 0 significa sin tiempo
    public bool[] clean = new bool[16];         // pasado sin reiniciar
    public bool[] cleared = new bool[16];
    public int[] seals = new int[16];           // bits de los tres sellos, lo mejor de cada nivel
    public bool[] blind = new bool[16];         // pasado A ciegas con un vistazo o menos
    public int[] skillPoints = new int[6];      // puntos de práctica por habilidad
    public string dailyLast = "";               // fecha del último reto del día resuelto, yyyyMMdd
    public int dailyStreak;
    public int challengesSolved;
    public int predictBest, predictGames;
    public int tideBest, tideGames;             // Marea

    // Taller
    public int sparks;                          // chispas para gastar
    public int[] owned = new int[5];            // piezas compradas, un bit por pieza y un número por categoría
    public int[] worn = new int[5];             // qué trae puesto de cada categoría
    public int bodyColor, antennaColor, echoColor;

    // Opciones
    public int colorMode;                       // 1 = paleta para daltonismo
    public float musicVolume = 0.7f, soundVolume = 0.8f;
    public bool vibration = true;
    public bool lessEffects;
    public bool slowAssist = true;              // cámara lenta al ajustar una bocina
    public bool leftHanded;                     // joystick a la derecha

    // Historia y tutoriales vistos
    public bool introSeen, middleSeen, endingSeen;
    public bool predictHelpSeen, challengeHelpSeen, tideHelpSeen;
}

public static class SaveSystem
{
    public const int LevelCount = 16;
    static SaveData data;

    public static SaveData Data { get { if (data == null) Load(); return data; } }

    static string FilePath { get { return Path.Combine(Application.persistentDataPath, "nodo_save.json"); } }

    // Si el archivo falta o está dañado se usa la copia, y si tampoco sirve se empieza de cero.
    public static void Load()
    {
        data = Read(FilePath) ?? Read(FilePath + ".bak") ?? new SaveData();
        Sanitize(data);
    }

    static SaveData Read(string path)
    {
        try { return File.Exists(path) ? JsonUtility.FromJson<SaveData>(File.ReadAllText(path)) : null; }
        catch (Exception e) { Debug.LogWarning("Nodo: no se pudo leer " + Path.GetFileName(path) + ". " + e.Message); return null; }
    }

    // Si el archivo es de una versión vieja o está incompleto, se acomoda sin perder el avance.
    public static void Sanitize(SaveData d)
    {
        d.bestTime = Fit(d.bestTime, LevelCount);
        d.clean = Fit(d.clean, LevelCount);
        d.cleared = Fit(d.cleared, LevelCount);
        d.seals = Fit(d.seals, LevelCount);
        d.blind = Fit(d.blind, LevelCount);
        d.skillPoints = Fit(d.skillPoints, Skills.Count);
        d.owned = Fit(d.owned, Catalog.Categories);
        d.worn = Fit(d.worn, Catalog.Categories);
        if (d.dailyLast == null) d.dailyLast = "";
        if (d.version < 4)
        {
            // viene de una versión anterior: conserva sus niveles y sellos, recibe las chispas que ya se había ganado
            // y lo que antes no existía (historia, Taller y opciones) empieza de fábrica
            int seals = 0, clears = 0;
            for (int i = 0; i < LevelCount; i++) { seals += Seals.Count(d.seals[i]); if (d.cleared[i]) clears++; }
            d.sparks = Rewards.FromProgress(seals, clears);
            d.owned = new int[Catalog.Categories];
            d.worn = new int[Catalog.Categories];
            d.bodyColor = d.antennaColor = d.echoColor = 0;
            d.musicVolume = 0.7f; d.soundVolume = 0.8f; d.vibration = true; d.slowAssist = true; d.lessEffects = false;
            d.introSeen = d.middleSeen = d.endingSeen = false;
            d.version = 4;
        }
        for (int i = 0; i < LevelCount; i++) if (d.cleared[i]) d.unlocked = Mathf.Max(d.unlocked, i + 2);
        d.unlocked = Mathf.Clamp(d.unlocked, 1, LevelCount);
        for (int c = 0; c < Catalog.Categories; c++)
        {
            d.owned[c] |= 1; // la primera pieza de cada categoría siempre es tuya
            if (d.worn[c] < 0 || d.worn[c] >= Catalog.Items[c].Length || (d.owned[c] & (1 << d.worn[c])) == 0) d.worn[c] = 0;
        }
        d.bodyColor = Mathf.Clamp(d.bodyColor, 0, Catalog.BodyColors.Length - 1);
        d.antennaColor = Mathf.Clamp(d.antennaColor, 0, Catalog.AntennaColors.Length - 1);
        d.echoColor = Mathf.Clamp(d.echoColor, 0, Catalog.EchoColors.Length - 1);
        d.musicVolume = Mathf.Clamp01(d.musicVolume);
        d.soundVolume = Mathf.Clamp01(d.soundVolume);
        d.sparks = Mathf.Max(0, d.sparks);
    }

    static T[] Fit<T>(T[] a, int n)
    {
        if (a != null && a.Length == n) return a;
        var b = new T[n];
        if (a != null) Array.Copy(a, b, Math.Min(a.Length, n));
        return b;
    }

    // Se escribe aparte y al final se cambia por el bueno: si el celular se apaga a la mitad, queda la copia anterior.
    public static void Save()
    {
        pending = -1f;
        try
        {
            File.WriteAllText(FilePath + ".tmp", JsonUtility.ToJson(Data));
            if (File.Exists(FilePath)) { File.Copy(FilePath, FilePath + ".bak", true); File.Delete(FilePath); }
            File.Move(FilePath + ".tmp", FilePath);
        }
        catch (Exception e) { Debug.LogWarning("Nodo: no se pudo guardar. " + e.Message); }
    }

    // Para lo que cambia muchas veces seguidas, como un volumen: se guarda medio segundo después del último cambio.
    static float pending = -1f;
    public static void SaveSoon() { pending = 0.5f; }
    public static void Flush() { if (pending >= 0f) Save(); }
    public static void Tick(float dt) { if (pending >= 0f && (pending -= dt) < 0f) Save(); }

    public static void DeleteFiles() { foreach (string end in new[] { "", ".bak", ".tmp" }) File.Delete(FilePath + end); }

    // ===== Historia =====

    public static bool IsCleared(int index) { return Data.cleared[index]; }

    public static int ClearedCount() { int n = 0; foreach (bool b in Data.cleared) if (b) n++; return n; }

    public static int SealCount() { int n = 0; foreach (int s in Data.seals) n += Seals.Count(s); return n; }

    // El nivel que toca: el primero abierto que no se ha pasado.
    public static int NextLevel()
    {
        for (int i = 0; i < Data.unlocked; i++) if (!Data.cleared[i]) return i;
        return LevelCount - 1;
    }

    // Guarda el resultado de un nivel. Regresa las chispas ganadas; first dice si es la primera vez que se pasa.
    public static int CompleteLevel(int index, float time, bool noRestarts, int seals, Skill skills, out bool first)
    {
        SaveData d = Data;
        first = !d.cleared[index];
        int earned = first ? Rewards.FirstClear : 0;
        earned += (Seals.Count(d.seals[index] | seals) - Seals.Count(d.seals[index])) * Rewards.NewSeal;
        d.cleared[index] = true;
        if (d.bestTime[index] <= 0f || time < d.bestTime[index]) d.bestTime[index] = time;
        if (noRestarts) d.clean[index] = true;
        d.seals[index] |= seals;
        d.unlocked = Mathf.Max(d.unlocked, Mathf.Min(index + 2, LevelCount));
        for (int i = 0; i < Skills.Count; i++) if (Skills.Has(skills, i)) d.skillPoints[i] += 1;
        if ((seals & Seals.Clean) != 0) d.skillPoints[5] += 1;      // Reflejos
        if ((seals & Seals.Master) != 0) d.skillPoints[1] += 1;     // Planeación
        d.sparks += earned;
        Save();
        return earned;
    }

    public static int CompleteBlind(int index, int peeks)
    {
        int earned = 0;
        if (peeks <= 1) { if (!Data.blind[index]) earned = Rewards.BlindClear; Data.blind[index] = true; }
        Data.sparks += earned;
        Data.skillPoints[2] += 2; // Memoria
        Save();
        return earned;
    }

    public static void AddPoints(Skill skills, int amount)
    {
        for (int i = 0; i < Skills.Count; i++) if (Skills.Has(skills, i)) Data.skillPoints[i] += amount;
        Save();
    }

    public static void AddSparks(int n) { Data.sparks += n; Save(); }

    // ===== Taller =====

    public static bool Owns(int category, int item) { return (Data.owned[category] & (1 << item)) != 0; }

    // Compra y se pone la pieza. Falso si no alcanzan las chispas.
    public static bool Buy(int category, int item)
    {
        if (Owns(category, item)) { Data.worn[category] = item; Save(); return true; }
        int price = Catalog.Items[category][item].Price;
        if (Data.sparks < price) return false;
        Data.sparks -= price;
        Data.owned[category] |= 1 << item;
        Data.worn[category] = item;
        Save();
        return true;
    }

    // ===== Reto del día =====

    public static string TodayKey() { return DateTime.Now.ToString("yyyyMMdd"); }
    public static int TodaySeed() { return int.Parse(TodayKey()); }
    public static bool DailyDoneToday() { return Data.dailyLast == TodayKey(); }

    // La racha se conserva si el último reto fue hoy o ayer.
    public static int CurrentStreak()
    {
        string last = Data.dailyLast;
        if (last == TodayKey() || last == DateTime.Now.AddDays(-1).ToString("yyyyMMdd")) return Data.dailyStreak;
        return 0;
    }

    public static void RecordDaily()
    {
        if (DailyDoneToday()) return;
        Data.dailyStreak = CurrentStreak() + 1;
        Data.dailyLast = TodayKey();
        Save();
    }

    // Borra el avance pero conserva las opciones (volumen, colores, controles).
    public static void ResetAll()
    {
        SaveData o = Data;
        data = new SaveData
        {
            colorMode = o.colorMode, musicVolume = o.musicVolume, soundVolume = o.soundVolume, vibration = o.vibration,
            lessEffects = o.lessEffects, slowAssist = o.slowAssist, leftHanded = o.leftHanded
        };
        Sanitize(data);
        DeleteFiles();
        Save();
    }
}
