using UnityEngine;

// Vibraciones cortas del celular. Handheld.Vibrate dura medio segundo y cansa; aquí se piden milisegundos.
public static class Haptics
{
    public static bool Enabled = true;

#if UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaObject vibrator;
    static AndroidJavaClass effect;
    static bool ready, failed;

    static void Init()
    {
        ready = true;
        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            effect = new AndroidJavaClass("android.os.VibrationEffect");
        }
        catch (System.Exception) { failed = true; }
    }

    static void Buzz(long ms, int strength)
    {
        if (!Enabled) return;
        if (!ready) Init();
        // mencionar Handheld.Vibrate hace que Unity agregue solo el permiso de vibrar
        if (failed || vibrator == null) { Handheld.Vibrate(); return; }
        try
        {
            using (var e = effect.CallStatic<AndroidJavaObject>("createOneShot", ms, strength))
                vibrator.Call("vibrate", e);
        }
        catch (System.Exception) { failed = true; }
    }
#else
    static void Buzz(long ms, int strength) { }
#endif

    public static void Tick() { Buzz(10, 60); }
    public static void Tap() { Buzz(18, 110); }
    public static void Hit() { Buzz(70, 200); }
    public static void Win() { Buzz(45, 170); }
}
