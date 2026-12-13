using UnityEngine;

public class LobbyInfo
{
    public GameObject root;
    public Vector3 spawn = new Vector3(0f, 0.1f, -4f);
    public float spawnYaw = 0f;
    public Color ambient = new Color(0.55f, 0.55f, 0.6f);
}

public static class LobbyBuilder
{
    public static LobbyInfo Build()
    {
        LobbyInfo lobby = new LobbyInfo();
        lobby.root = new GameObject("Lobby");
        Transform r = lobby.root.transform;

        MapBuilder.Shell(r, new Vector3(16f, 4.5f, 16f), "tile", "lobbywall", "ceiling", 1f, 3f);
        MapBuilder.Box(r, new Vector3(0f, 0.01f, -1f), new Vector3(6f, 0.02f, 8f), "carpet", 2f, new Color(0.6f, 0.9f, 0.6f), 0f, false);

        for (int x = -4; x <= 4; x += 4)
            for (int z = -4; z <= 4; z += 4)
                MapBuilder.Glow(r, new Vector3(x, 4.45f, z), new Vector3(1.6f, 0.05f, 0.8f), new Color(1f, 0.98f, 0.9f), 1.4f);
        MapBuilder.PointLight(r, new Vector3(0f, 3.8f, -3f), new Color(1f, 0.96f, 0.88f), 16f, 1.1f, false);
        MapBuilder.PointLight(r, new Vector3(0f, 3.8f, 4f), new Color(1f, 0.96f, 0.88f), 14f, 1f, false);

        BuildSign(r);
        BuildComputer(r);
        BuildJoinButton(r);
        BuildBoards(r);

        GameObject updater = new GameObject("LobbyUpdater");
        updater.transform.SetParent(r, false);
        return lobby;
    }

    public static TextMesh Text(Transform parent, string content, Vector3 pos, float yaw, float height, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, float pitch = 0f)
    {
        GameObject go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        TextMesh t = go.AddComponent<TextMesh>();
        t.font = UiFont.Get();
        go.GetComponent<MeshRenderer>().sharedMaterial = t.font.material;
        t.text = content;
        t.fontSize = 80;
        t.characterSize = height / 8f;
        t.anchor = anchor;
        t.alignment = anchor == TextAnchor.UpperLeft || anchor == TextAnchor.MiddleLeft ? TextAlignment.Left : TextAlignment.Center;
        t.color = color;
        return t;
    }

    static void BuildSign(Transform r)
    {
        MapBuilder.Box(r, new Vector3(0f, 3.7f, 7.85f), new Vector3(7f, 0.9f, 0.1f), "metal", 3f, null, 0f, false);
        Text(r, "UNNAMED GORILLAS", new Vector3(0f, 3.7f, 7.75f), 0f, 0.5f, new Color(1f, 0.85f, 0.2f));
        Text(r, "FAN GAME", new Vector3(0f, 3.25f, 7.75f), 0f, 0.22f, Color.white);
    }

    static void BuildComputer(Transform r)
    {
        GameObject root = new GameObject("Computer");
        root.transform.SetParent(r, false);
        LobbyComputer computer = root.AddComponent<LobbyComputer>();

        MapBuilder.Box(root.transform, new Vector3(0f, 0.45f, 6.95f), new Vector3(3.4f, 0.9f, 1.1f), "wood", 1.5f);
        MapBuilder.Box(root.transform, new Vector3(0f, 1.45f, 7.5f), new Vector3(0.3f, 1f, 0.2f), "metal", 1f, null, 0f, false);
        MapBuilder.Box(root.transform, new Vector3(0f, 2.15f, 7.62f), new Vector3(2.9f, 1.55f, 0.12f), "metal", 3f, null, 0f, false);
        MapBuilder.Glow(root.transform, new Vector3(0f, 2.15f, 7.55f), new Vector3(2.75f, 1.4f, 0.02f), new Color(0.02f, 0.12f, 0.05f), 0.5f);
        computer.screen = Text(root.transform, "", new Vector3(-1.3f, 2.8f, 7.52f), 0f, 0.085f, new Color(0.3f, 1f, 0.4f), TextAnchor.UpperLeft);

        GameObject swatch = MapBuilder.Glow(root.transform, new Vector3(1.9f, 2.15f, 7.6f), new Vector3(0.5f, 0.5f, 0.05f), SettingsStore.PlayerColor, 0.8f);
        computer.swatch = swatch.GetComponent<Renderer>();

        GameObject kb = new GameObject("Keyboard");
        kb.transform.SetParent(root.transform, false);
        kb.transform.localPosition = new Vector3(0f, 0.95f, 6.7f);
        kb.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
        MapBuilder.Box(kb.transform, new Vector3(0.1f, 0f, -0.02f), new Vector3(1.55f, 0.04f, 0.62f), "metal", 1f, new Color(0.5f, 0.5f, 0.55f), 0f, false);

        string[] rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
        float[] rowZ = { 0.2f, 0.115f, 0.03f, -0.055f };
        float[] rowOffset = { 0f, 0.02f, 0.045f, 0.07f };
        float pitch = 0.085f;
        for (int row = 0; row < rows.Length; row++)
        {
            string letters = rows[row];
            for (int i = 0; i < letters.Length; i++)
            {
                float x = -0.4f + rowOffset[row] + i * pitch;
                MakeKey(kb.transform, computer, letters[i].ToString(), letters[i].ToString(), new Vector3(x, 0.035f, rowZ[row]), new Vector3(0.07f, 0.03f, 0.07f));
            }
        }
        MakeKey(kb.transform, computer, "DEL", "DEL", new Vector3(-0.4f + 0.07f + 7 * pitch + 0.03f, 0.035f, -0.055f), new Vector3(0.12f, 0.03f, 0.07f));
        MakeKey(kb.transform, computer, "SPACE", "SPACE", new Vector3(-0.15f, 0.035f, -0.14f), new Vector3(0.5f, 0.03f, 0.07f));
        MakeKey(kb.transform, computer, "ENTER", "ENTER", new Vector3(0.22f, 0.035f, -0.14f), new Vector3(0.18f, 0.03f, 0.07f));

        MakeKey(kb.transform, computer, "LEFT", "<", new Vector3(0.58f, 0.035f, -0.14f), new Vector3(0.07f, 0.03f, 0.07f));
        MakeKey(kb.transform, computer, "DOWN", "v", new Vector3(0.665f, 0.035f, -0.14f), new Vector3(0.07f, 0.03f, 0.07f));
        MakeKey(kb.transform, computer, "RIGHT", ">", new Vector3(0.75f, 0.035f, -0.14f), new Vector3(0.07f, 0.03f, 0.07f));
        MakeKey(kb.transform, computer, "UP", "^", new Vector3(0.665f, 0.035f, -0.055f), new Vector3(0.07f, 0.03f, 0.07f));
    }

    static void MakeKey(Transform parent, LobbyComputer computer, string id, string label, Vector3 pos, Vector3 size)
    {
        GameObject key = GameObject.CreatePrimitive(PrimitiveType.Cube);
        key.name = "Key_" + id;
        key.transform.SetParent(parent, false);
        key.transform.localPosition = pos;
        key.transform.localScale = size;
        key.GetComponent<Renderer>().sharedMaterial = TexGen.Flat(id.Length > 1 && id != "SPACE" ? new Color(0.25f, 0.45f, 0.8f) : new Color(0.12f, 0.12f, 0.14f));

        BoxCollider box = key.GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(1f, 3f, 1f);
        key.layer = PressTarget.Layer;

        PressTarget press = key.AddComponent<PressTarget>();
        press.id = id;
        press.travel = 0.012f;
        press.onPress = computer.OnKey;

        GameObject text = new GameObject("Label");
        text.transform.SetParent(key.transform, false);
        text.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        text.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        text.transform.localScale = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
        TextMesh tm = text.AddComponent<TextMesh>();
        tm.font = UiFont.Get();
        text.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
        tm.text = label;
        tm.fontSize = 80;
        tm.characterSize = (label.Length > 2 ? 0.02f : 0.032f) / 8f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.white;
    }

    static void BuildJoinButton(Transform r)
    {
        MapBuilder.Box(r, new Vector3(7.9f, 1.5f, 0f), new Vector3(0.2f, 1.2f, 1.6f), "metal", 2f, null, 0f, false);
        GameObject button = GameObject.CreatePrimitive(PrimitiveType.Cube);
        button.name = "JoinButton";
        button.transform.SetParent(r, false);
        button.transform.localPosition = new Vector3(7.7f, 1.4f, 0f);
        button.transform.localScale = new Vector3(0.2f, 0.45f, 0.9f);
        button.layer = PressTarget.Layer;
        BoxCollider box = button.GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(3f, 1f, 1f);

        Renderer rend = button.GetComponent<Renderer>();
        rend.sharedMaterial = TexGen.Flat(new Color(0.15f, 0.7f, 0.2f), 0.8f);

        PressTarget press = button.AddComponent<PressTarget>();
        press.pressDirection = Vector3.right;
        press.travel = 0.08f;
        press.onPress = _ => { if (NetManager.I) NetManager.I.ToggleServer(); };

        TextMesh label = Text(r, "JOIN SERVER 1", new Vector3(7.75f, 2.35f, 0f), 90f, 0.18f, Color.white);
        TextMesh status = Text(r, "", new Vector3(7.75f, 0.75f, 0f), 90f, 0.12f, new Color(1f, 0.9f, 0.4f));

        JoinButtonView view = button.AddComponent<JoinButtonView>();
        view.label = label;
        view.status = status;
        view.rend = rend;
    }

    static void BuildBoards(Transform r)
    {
        MapBuilder.Box(r, new Vector3(-7.9f, 2.2f, 0f), new Vector3(0.1f, 2.4f, 5f), "chalkboard", 3f, null, 0f, false);
        TextMesh roster = Text(r, "", new Vector3(-7.8f, 3.2f, -2.3f), -90f, 0.14f, Color.white, TextAnchor.UpperLeft);
        RosterView view = roster.gameObject.AddComponent<RosterView>();
        view.text = roster;

        MapBuilder.Box(r, new Vector3(0f, 2.2f, -7.9f), new Vector3(5f, 2f, 0.1f), "chalkboard", 3f, null, 0f, false);
        Text(r, "MAPS CHANGE EVERY ROUND\nBACKROOMS  SCHOOL\nCAVES  FACTORY\n\nPRESS B = FLASHLIGHT", new Vector3(0f, 2.9f, -7.8f), 180f, 0.15f, new Color(0.9f, 0.9f, 0.8f), TextAnchor.UpperCenter);
    }
}

public class JoinButtonView : MonoBehaviour
{
    public TextMesh label, status;
    public Renderer rend;
    float next;

    void Update()
    {
        if (Time.time < next) return;
        next = Time.time + 0.25f;

        bool inRoom = NetManager.InRoom;
        label.text = inRoom ? "LEAVE SERVER 1" : (NetManager.IsConnecting ? "CONNECTING..." : "JOIN SERVER 1");
        status.text = NetManager.StatusText + "\nPLAYERS " + NetManager.PlayerCount + "/" + GameConfig.MaxPlayers;
        rend.sharedMaterial = TexGen.Flat(inRoom ? new Color(0.8f, 0.15f, 0.15f) : new Color(0.15f, 0.7f, 0.2f), 0.8f);
    }
}

public class RosterView : MonoBehaviour
{
    public TextMesh text;
    float next;

    void Update()
    {
        if (Time.time < next) return;
        next = Time.time + 0.5f;
        text.text = "PLAYERS ONLINE\n" + NetManager.RosterText();
    }
}
