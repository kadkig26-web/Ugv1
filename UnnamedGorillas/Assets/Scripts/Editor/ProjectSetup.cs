#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class ProjectSetup
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    static ProjectSetup()
    {
        Step("player settings", ConfigurePlayer);
        EditorApplication.delayCall += Run;
    }

    [MenuItem("Unnamed Gorillas/Run Project Setup")]
    public static void Run()
    {
        Step("scene", EnsureScene);
        Step("player settings", ConfigurePlayer);
        Step("layers", ConfigureLayers);
        Step("shaders", ConfigureShaders);
        Step("xr", ConfigureXR);
        Step("photon", ConfigurePhoton);
        AssetDatabase.SaveAssets();
    }

    static void Step(string name, Action action)
    {
        try { action(); }
        catch (Exception e) { Debug.LogWarning("Project setup step '" + name + "' skipped: " + e.Message); }
    }

    static void EnsureScene()
    {
        if (!File.Exists(ScenePath))
        {
            Directory.CreateDirectory("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    static void ConfigurePlayer()
    {
        PlayerSettings.companyName = "UnnamedGorillas";
        PlayerSettings.productName = "Unnamed Gorillas";
        PlayerSettings.colorSpace = ColorSpace.Linear;

        NamedBuildTarget android = NamedBuildTarget.Android;
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetApplicationIdentifier(android, AntiCheat.ExpectedPackage);
        PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Low);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

        PropertyInfo entry = typeof(PlayerSettings.Android).GetProperty("applicationEntry", BindingFlags.Public | BindingFlags.Static);
        if (entry != null) entry.SetValue(null, Enum.Parse(entry.PropertyType, "Activity"));
    }

    static void ConfigureLayers()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0) return;
        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        SetLayer(layers, 8, "PlayerBody");
        SetLayer(layers, 10, "PressTarget");
        tagManager.ApplyModifiedProperties();
    }

    static void SetLayer(SerializedProperty layers, int index, string name)
    {
        SerializedProperty slot = layers.GetArrayElementAtIndex(index);
        if (string.IsNullOrEmpty(slot.stringValue)) slot.stringValue = name;
    }

    static void ConfigureShaders()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
        if (assets == null || assets.Length == 0) return;
        SerializedObject graphics = new SerializedObject(assets[0]);
        SerializedProperty always = graphics.FindProperty("m_AlwaysIncludedShaders");

        foreach (string shaderName in new[] { "Standard", "Unlit/Color", "Unlit/Texture", "Sprites/Default", "UI/Default" })
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) continue;

            bool exists = false;
            for (int i = 0; i < always.arraySize; i++)
                if (always.GetArrayElementAtIndex(i).objectReferenceValue == shader) { exists = true; break; }

            if (!exists)
            {
                always.arraySize++;
                always.GetArrayElementAtIndex(always.arraySize - 1).objectReferenceValue = shader;
            }
        }
        graphics.ApplyModifiedProperties();
    }

    // Turns on OpenXR for Android and enables the Touch controller profile, using reflection so a
    // package API difference can never break compilation.
    static void ConfigureXR()
    {
        BuildTargetGroup group = BuildTargetGroup.Android;
        const string key = "com.unity.xr.management.loader_settings";

        Type perTargetType = Type.GetType("UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget, Unity.XR.Management.Editor");
        Type storeType = Type.GetType("UnityEditor.XR.Management.Metadata.XRPackageMetadataStore, Unity.XR.Management.Editor");
        if (perTargetType == null || storeType == null)
        {
            Debug.LogWarning("XR Management package not found; OpenXR not configured.");
            return;
        }

        ScriptableObject perTarget;
        EditorBuildSettings.TryGetConfigObject(key, out perTarget);
        if (perTarget == null)
        {
            perTarget = ScriptableObject.CreateInstance(perTargetType);
            Directory.CreateDirectory("Assets/XR");
            AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(key, perTarget, true);
        }

        object[] args = { group };
        if (!(bool)Call(perTargetType, perTarget, "HasSettingsForBuildTarget", args)) Call(perTargetType, perTarget, "CreateDefaultSettingsForBuildTarget", args);
        if (!(bool)Call(perTargetType, perTarget, "HasManagerSettingsForBuildTarget", args)) Call(perTargetType, perTarget, "CreateDefaultManagerSettingsForBuildTarget", args);

        object general = Call(perTargetType, perTarget, "SettingsForBuildTarget", args);
        object manager = Call(perTargetType, perTarget, "ManagerSettingsForBuildTarget", args);

        Type generalType = general.GetType();
        generalType.GetProperty("AssignedSettings").SetValue(general, manager);
        generalType.GetProperty("InitManagerOnStart").SetValue(general, true);

        MethodInfo assign = storeType.GetMethod("AssignLoader", BindingFlags.Public | BindingFlags.Static);
        assign.Invoke(null, new object[] { manager, "UnityEngine.XR.OpenXR.OpenXRLoader", group });

        EditorUtility.SetDirty(perTarget);
        EnableTouchProfile(group);
    }

    static object Call(Type type, object target, string method, object[] args)
    {
        return type.GetMethod(method, BindingFlags.Public | BindingFlags.Instance).Invoke(target, args);
    }

    static void EnableTouchProfile(BuildTargetGroup group)
    {
        Type settingsType = Type.GetType("UnityEngine.XR.OpenXR.OpenXRSettings, Unity.XR.OpenXR");
        Type profileType = Type.GetType("UnityEngine.XR.OpenXR.Features.Interactions.OculusTouchControllerProfile, Unity.XR.OpenXR");
        if (settingsType == null || profileType == null) return;

        object settings = settingsType.GetMethod("GetSettingsForBuildTargetGroup", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { group });
        if (settings == null) return;

        object feature = settingsType.GetMethod("GetFeature", new[] { typeof(Type) })?.Invoke(settings, new object[] { profileType });
        if (feature == null) return;

        feature.GetType().GetProperty("enabled").SetValue(feature, true);
        EditorUtility.SetDirty((Object)feature);
    }

    static void ConfigurePhoton()
    {
#if PHOTON_UNITY_NETWORKING
        var settings = Photon.Pun.PhotonNetwork.PhotonServerSettings;
        if (settings == null) return;
        settings.AppSettings.AppIdRealtime = GameConfig.PunAppId;
        settings.AppSettings.AppIdVoice = GameConfig.VoiceAppId;
        settings.AppSettings.AppVersion = GameConfig.GameVersion;
        EditorUtility.SetDirty(settings);
#endif
    }
}
#endif
