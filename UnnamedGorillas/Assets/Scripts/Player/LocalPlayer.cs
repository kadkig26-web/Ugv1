using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class LocalPlayer : MonoBehaviour
{
    public const int BodyLayer = 8;

    public static LocalPlayer I;

    public Transform head, leftCtrl, rightCtrl, leftHand, rightHand;
    public GorillaMovement move;
    public PlayerAvatar avatar;
    public Rigidbody body;
    public Team team = Team.Spectator;

    TextMesh watch;
    bool bPrev;

    public static LocalPlayer Create()
    {
        GameObject root = new GameObject("LocalPlayer");
        LocalPlayer lp = root.AddComponent<LocalPlayer>();
        I = lp;

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 1f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        lp.body = rb;

        lp.head = MakeTracked(root.transform, "Head", XRNode.Head, new Vector3(0f, 1.6f, 0f));
        lp.leftCtrl = MakeTracked(root.transform, "LeftController", XRNode.LeftHand, new Vector3(-0.25f, 1.1f, 0.3f));
        lp.rightCtrl = MakeTracked(root.transform, "RightController", XRNode.RightHand, new Vector3(0.25f, 1.1f, 0.3f));

        Camera cam = lp.head.gameObject.AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.nearClipPlane = 0.02f;
        cam.farClipPlane = 250f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        lp.head.gameObject.AddComponent<AudioListener>();

        GameObject bodyGo = new GameObject("Body");
        bodyGo.transform.SetParent(root.transform, false);
        bodyGo.layer = BodyLayer;
        CapsuleCollider capsule = bodyGo.AddComponent<CapsuleCollider>();
        capsule.radius = 0.2f;
        capsule.height = 0.5f;

        lp.leftHand = new GameObject("LeftHandTarget").transform;
        lp.rightHand = new GameObject("RightHandTarget").transform;
        lp.leftHand.SetParent(root.transform.parent, false);
        lp.rightHand.SetParent(root.transform.parent, false);

        GorillaMovement m = root.AddComponent<GorillaMovement>();
        m.head = lp.head;
        m.leftController = lp.leftCtrl;
        m.rightController = lp.rightCtrl;
        m.leftHand = lp.leftHand;
        m.rightHand = lp.rightHand;
        m.bodyCollider = capsule;
        m.climbableLayers = ~((1 << BodyLayer) | (1 << PressTarget.Layer));
        lp.move = m;

        root.AddComponent<GorillaTurning>();

        HandPresser presser = root.AddComponent<HandPresser>();
        presser.leftTip = lp.leftHand;
        presser.rightTip = lp.rightHand;

        lp.avatar = PlayerAvatar.Create(root.transform.parent, true);
        lp.avatar.Bind(lp.head, lp.leftHand, lp.rightHand);
        lp.avatar.SetColor(SettingsStore.PlayerColor);
        lp.avatar.SetName(SettingsStore.PlayerName);

        lp.BuildWatch();
        return lp;
    }

    static Transform MakeTracked(Transform parent, string name, XRNode node, Vector3 fallback)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        TrackedDevice t = go.AddComponent<TrackedDevice>();
        t.node = node;
        t.fallbackPosition = fallback;
        return go.transform;
    }

    void Start()
    {
        List<XRInputSubsystem> subsystems = new List<XRInputSubsystem>();
        SubsystemManager.GetSubsystems(subsystems);
        foreach (XRInputSubsystem s in subsystems) s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
    }

    void BuildWatch()
    {
        GameObject go = new GameObject("Watch");
        go.transform.SetParent(leftCtrl, false);
        go.transform.localPosition = new Vector3(0f, 0.04f, -0.06f);
        go.transform.localRotation = Quaternion.Euler(70f, 0f, 0f);
        watch = go.AddComponent<TextMesh>();
        watch.font = UiFont.Get();
        go.GetComponent<MeshRenderer>().sharedMaterial = watch.font.material;
        watch.anchor = TextAnchor.LowerCenter;
        watch.alignment = TextAlignment.Center;
        watch.characterSize = 0.004f;
        watch.fontSize = 80;
        watch.color = Color.white;
    }

    void Update()
    {
        ReadHand(XRNode.LeftHand, out float leftTrigger, out float leftGrip, out _);
        ReadHand(XRNode.RightHand, out float rightTrigger, out float rightGrip, out bool b);

        avatar.leftCurl = leftTrigger;
        avatar.leftThumb = leftGrip;
        avatar.rightCurl = rightTrigger;
        avatar.rightThumb = rightGrip;

        if (b && !bPrev) avatar.flashlightOn = !avatar.flashlightOn;
        bPrev = b;

        if (watch) watch.text = AntiCheat.Blocked ? "ACCESS DENIED\nCODE " + AntiCheat.Code : GameManager.WatchText;
    }

    static void ReadHand(XRNode node, out float trigger, out float grip, out bool secondary)
    {
        trigger = 0f;
        grip = 0f;
        secondary = false;
        InputDevice d = InputDevices.GetDeviceAtXRNode(node);
        if (!d.isValid) return;
        d.TryGetFeatureValue(CommonUsages.trigger, out trigger);
        d.TryGetFeatureValue(CommonUsages.grip, out grip);
        d.TryGetFeatureValue(CommonUsages.secondaryButton, out secondary);
    }

    public void SetTeam(Team t, bool showMonster)
    {
        team = t;
        avatar.SetMonster(showMonster);
    }

    public void Teleport(Vector3 position, float yaw)
    {
        float current = head.eulerAngles.y;
        transform.RotateAround(head.position, Vector3.up, yaw - current);

        Vector3 delta = new Vector3(position.x - head.position.x, position.y - transform.position.y, position.z - head.position.z);
        transform.position += delta;

        body.linearVelocity = Vector3.zero;
        move.ResetHands();
        Physics.SyncTransforms();
    }
}
