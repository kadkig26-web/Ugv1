using System;
using System.IO;
using UnityEngine;

public static class AntiCheat
{
    public const string ExpectedPackage = "com.unnamedgorillas.fangame";
    public const string ExpectedSignatureSha256 = "";

    public static bool Blocked { get; private set; }
    public static string Code { get; private set; } = "";

    public static readonly string[] BlockedPackages =
    {
        "io.github.sds100.keymapper",
        "com.topjohnwu.magisk",
        "io.github.vvb2060.magisk",
        "io.github.huskydg.magisk",
        "me.weishu.kernelsu",
        "me.bmax.apatch",
        "org.lsposed.manager",
        "de.robv.android.xposed.installer",
        "moe.shizuku.privileged.api",
        "com.saurik.substrate",
        "eu.chainfire.supersu",
        "com.koushikdutta.superuser",
        "com.noshufou.android.su",
        "com.thirdparty.superuser",
        "com.devadvance.rootcloak",
        "com.chelpus.lackypatch",
        "com.dimonvideo.luckypatch"
    };

    static readonly string[] BlockedLibraryTokens =
    {
        "frida", "gum-js", "gadget", "xposed", "lsposed", "edxposed", "substrate", "zygisk", "riru",
        "magisk", "libmod", "modmenu", "singularity", "ocular", "migraine", "libhook", "libinject", "keymapper"
    };

    static readonly string[] RootFiles =
    {
        "/system/bin/su", "/system/xbin/su", "/sbin/su", "/su/bin/su", "/system/sd/xbin/su", "/system/bin/failsafe/su",
        "/data/local/su", "/data/local/xbin/su", "/data/local/bin/su", "/system/app/Superuser.apk",
        "/data/adb/magisk", "/sbin/.magisk", "/data/adb/ksu", "/system/bin/.ext/.su"
    };

    static void Violation(string code)
    {
        if (Blocked) return;
        Blocked = true;
        Code = code;
        Debug.LogWarning("Integrity check failed: " + code);
    }

    public static void Run()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            CheckRoot();
            CheckPackages();
            CheckLoadedLibraries();
            CheckRepack();
        }
        catch (Exception e)
        {
            Debug.LogWarning("Integrity check error: " + e.Message);
        }
#endif
    }

    public static void Recheck()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try { CheckLoadedLibraries(); }
        catch (Exception e) { Debug.LogWarning("Integrity check error: " + e.Message); }
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaObject Activity()
    {
        using (AndroidJavaClass unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            return unity.GetStatic<AndroidJavaObject>("currentActivity");
    }

    static void CheckRoot()
    {
        foreach (string path in RootFiles)
            if (File.Exists(path) || Directory.Exists(path)) { Violation("AC1"); return; }

        using (AndroidJavaClass build = new AndroidJavaClass("android.os.Build"))
        {
            string tags = build.GetStatic<string>("TAGS") ?? "";
            if (tags.Contains("test-keys")) Violation("AC1");
        }
    }

    static void CheckPackages()
    {
        using (AndroidJavaObject activity = Activity())
        using (AndroidJavaObject pm = activity.Call<AndroidJavaObject>("getPackageManager"))
        {
            foreach (string package in BlockedPackages)
            {
                try
                {
                    using (AndroidJavaObject info = pm.Call<AndroidJavaObject>("getPackageInfo", package, 0))
                        if (info != null) { Violation("AC2"); return; }
                }
                catch (AndroidJavaException) { }
            }

            try
            {
                using (AndroidJavaClass secure = new AndroidJavaClass("android.provider.Settings$Secure"))
                using (AndroidJavaObject resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
                {
                    string services = secure.CallStatic<string>("getString", resolver, "enabled_accessibility_services") ?? "";
                    string lowered = services.ToLowerInvariant();
                    if (lowered.Contains("keymapper") || lowered.Contains("sds100")) Violation("AC2");
                }
            }
            catch (AndroidJavaException) { }
        }
    }

    static void CheckLoadedLibraries()
    {
        string package = Application.identifier;
        foreach (string line in File.ReadLines("/proc/self/maps"))
        {
            int slash = line.IndexOf('/');
            if (slash < 0) continue;
            string path = line.Substring(slash).ToLowerInvariant();
            if (!path.Contains(".so") && !path.Contains(".dex") && !path.Contains(".jar")) continue;

            foreach (string token in BlockedLibraryTokens)
                if (path.Contains(token)) { Violation("AC3"); return; }

            if (path.Contains(".so") &&
                (path.StartsWith("/data/local/tmp") || path.StartsWith("/sdcard") || path.StartsWith("/storage/") ||
                 path.StartsWith("/mnt/") || path.StartsWith("/data/data/" + package) || path.StartsWith("/data/user/0/" + package)))
            {
                Violation("AC3");
                return;
            }
        }
    }

    static void CheckRepack()
    {
        if (Application.identifier != ExpectedPackage) { Violation("AC4"); return; }

        using (AndroidJavaObject activity = Activity())
        using (AndroidJavaObject appInfo = activity.Call<AndroidJavaObject>("getApplicationInfo"))
        {
            int flags = appInfo.Get<int>("flags");
            if (!Debug.isDebugBuild && (flags & 2) != 0) { Violation("AC5"); return; }
        }

        if (ExpectedSignatureSha256.Length > 0)
        {
            string signature = ReadSignature();
            if (signature.Length > 0 && !string.Equals(signature, ExpectedSignatureSha256, StringComparison.OrdinalIgnoreCase))
                Violation("AC6");
        }
    }

    static string ReadSignature()
    {
        try
        {
            using (AndroidJavaObject activity = Activity())
            using (AndroidJavaObject pm = activity.Call<AndroidJavaObject>("getPackageManager"))
            using (AndroidJavaObject info = pm.Call<AndroidJavaObject>("getPackageInfo", Application.identifier, 64))
            {
                AndroidJavaObject[] signatures = info.Get<AndroidJavaObject[]>("signatures");
                if (signatures == null || signatures.Length == 0) return "";
                byte[] bytes = signatures[0].Call<byte[]>("toByteArray");
                using (System.Security.Cryptography.SHA256 sha = System.Security.Cryptography.SHA256.Create())
                    return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
            }
        }
        catch (Exception) { return ""; }
    }
#endif
}

public class RemoteValidator
{
    const float MaxSpeed = 16f;
    const float MaxReach = 1.9f;
    const float MaxHeight = 45f;

    Vector3 lastHead;
    float lastTime;
    bool hasLast;
    int speedStrikes, reachStrikes;
    float cooldownUntil;
    float[] teleports = new float[8];
    int teleportIndex;

    public int Feed(Vector3 head, Vector3 left, Vector3 right, float now)
    {
        if (!hasLast)
        {
            hasLast = true;
            lastHead = head;
            lastTime = now;
            return 0;
        }

        float dt = now - lastTime;
        if (dt < 0.05f) return 0;

        float distance = Vector3.Distance(lastHead, head);
        lastHead = head;
        lastTime = now;

        if (now < cooldownUntil) return 0;

        if (distance > 8f && dt < 0.5f)
        {
            teleports[teleportIndex] = now;
            teleportIndex = (teleportIndex + 1) % teleports.Length;
            int recent = 0;
            for (int i = 0; i < teleports.Length; i++) if (now - teleports[i] < 30f) recent++;
            speedStrikes = 0;
            if (recent >= 6) return Flag(now, 4);
            return 0;
        }

        speedStrikes = distance / dt > MaxSpeed ? speedStrikes + 1 : Mathf.Max(0, speedStrikes - 1);
        if (speedStrikes >= 8) return Flag(now, 1);

        bool longArms = Vector3.Distance(head, left) > MaxReach || Vector3.Distance(head, right) > MaxReach;
        reachStrikes = longArms ? reachStrikes + 1 : Mathf.Max(0, reachStrikes - 1);
        if (reachStrikes >= 12) return Flag(now, 2);

        if (head.y > MaxHeight) return Flag(now, 3);
        return 0;
    }

    int Flag(float now, int code)
    {
        cooldownUntil = now + 10f;
        speedStrikes = 0;
        reachStrikes = 0;
        return code;
    }
}
