using System;
using System.IO;
using UnityEngine;
using Nodo.Core;

// Progreso guardado en un JSON dentro de la carpeta de datos de la app. Sirve igual en Windows y Android.
[Serializable]
public class SaveData
{
    public int version = 2;
    public int unlocked = 1;                    // niveles abiertos
    public float[] bestTime = new float[8];     // 0 significa sin tiempo
    public bool[] clean = new bool[8];          // pasado sin reiniciar
    public bool[] cleared = new bool[8];
    public int[] seals = new int[8];            // bits de los tres sellos, lo mejor de cada nivel
    public bool[] blind = new bool[8];          // pasado A ciegas con un vistazo o menos
    public int[] skillPoints = new int[6];      // puntos de práctica por habilidad
    public string dailyLast = "";               // fecha del último reto del día resuelto, yyyyMMdd
    public int dailyStreak;
    public int challengesSolved;
    public int predictBest;
    public int predictGames;
    public int colorMode;
    public float volume = 0.8f;
    public bool introSeen;
}

public static class SaveSystem
{
    public const int LevelCount = 8;
    static SaveData data;

    public static SaveData Data
    {
        get { if (data == null) Load(); return data; }
    }

    static string FilePath
    {
        get { return Path.Combine(Application.persistentDataPath, "nodo_save.json"); }
    }

    public static void Load()
    {
        data = new SaveData();
        try
        {
            if (File.Exists(FilePath))
            {
                SaveData d = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                if (d != null) data = d;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Nodo: no se pudo leer el guardado, empiezo de cero. " + e.Message);
            data = new SaveData();
        }
        Sanitize();
    }

    // Si el archivo es de una versión vieja o está incompleto, se acomodan los arreglos.
    static void Sanitize()
    {
        data.bestTime = Fit(data.bestTime, LevelCount);
        data.clean = Fit(data.clean, LevelCount);
        data.cleared = Fit(data.cleared, LevelCount);
        data.seals = Fit(data.seals, LevelCount);
        data.blind = Fit(data.blind, LevelCount);
        data.skillPoints = Fit(data.skillPoints, Skills.Count);
        if (data.dailyLast == null) data.dailyLast = "";
        data.unlocked = Mathf.Clamp(data.unlocked, 1, LevelCount);
        if (data.volume < 0f || data.volume > 1f) data.volume = 0.8f;
    }

    static T[] Fit<T>(T[] a, int n)
    {
        if (a != null && a.Length == n) return a;
        var b = new T[n];
        if (a != null) Array.Copy(a, b, Math.Min(a.Length, n));
        return b;
    }

    public static void Save()
    {
        try { File.WriteAllText(FilePath, JsonUtility.ToJson(Data)); }
        catch (Exception e) { Debug.LogWarning("Nodo: no se pudo guardar. " + e.Message); }
    }

    public static bool IsCleared(int index) { return Data.cleared[index]; }

    // Regresa verdadero si es la primera vez que se pasa el nivel (abre su tarjeta de la Bitácora).
    public static bool CompleteLevel(int index, float time, bool noRestarts, int seals, Skill skills)
    {
        SaveData d = Data;
        bool first = !d.cleared[index];
        d.cleared[index] = true;
        if (d.bestTime[index] <= 0f || time < d.bestTime[index]) d.bestTime[index] = time;
        if (noRestarts) d.clean[index] = true;
        d.seals[index] |= seals;
        d.unlocked = Mathf.Max(d.unlocked, Mathf.Min(index + 2, LevelCount));
        for (int i = 0; i < Skills.Count; i++) if (Skills.Has(skills, i)) d.skillPoints[i] += 1;
        if ((seals & Seals.Clean) != 0) d.skillPoints[5] += 1;      // Control
        if ((seals & Seals.Master) != 0) d.skillPoints[1] += 1;     // Planeación
        Save();
        return first;
    }

    public static void CompleteBlind(int index, int peeks)
    {
        if (peeks <= 1) Data.blind[index] = true;
        Data.skillPoints[2] += 2; // Memoria
        Save();
    }

    public static void AddPoints(Skill skills, int amount)
    {
        for (int i = 0; i < Skills.Count; i++) if (Skills.Has(skills, i)) Data.skillPoints[i] += amount;
        Save();
    }

    public static int TotalPoints()
    {
        int n = 0;
        foreach (int p in Data.skillPoints) n += p;
        return n;
    }

    // ===== Reto del día =====

    public static string Today() { return DateTime.Now.ToString("yyyyMMdd"); }

    public static int TodaySeed()
    {
        DateTime d = DateTime.Now;
        return d.Year * 10000 + d.Month * 100 + d.Day;
    }

    public static bool DailyDoneToday() { return Data.dailyLast == Today(); }

    public static int CurrentStreak()
    {
        if (string.IsNullOrEmpty(Data.dailyLast)) return 0;
        string yesterday = DateTime.Now.AddDays(-1).ToString("yyyyMMdd");
        if (Data.dailyLast == Today() || Data.dailyLast == yesterday) return Data.dailyStreak;
        return 0;
    }

    public static void RecordDaily()
    {
        if (DailyDoneToday()) return;
        string yesterday = DateTime.Now.AddDays(-1).ToString("yyyyMMdd");
        Data.dailyStreak = Data.dailyLast == yesterday ? Data.dailyStreak + 1 : 1;
        Data.dailyLast = Today();
        Save();
    }

    public static void ResetAll()
    {
        float vol = Data.volume;
        int color = Data.colorMode;
        data = new SaveData();
        data.volume = vol;
        data.colorMode = color;
        Save();
    }
}
