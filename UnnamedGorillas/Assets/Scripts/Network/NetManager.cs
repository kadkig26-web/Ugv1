#if PHOTON_UNITY_NETWORKING
using System.Text;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class NetManager : MonoBehaviourPunCallbacks
{
    public static NetManager I;
    public static string StatusText = "OFFLINE";
    public static bool IsConnecting;
    public static bool InRoom => PhotonNetwork.InRoom;
    public static int PlayerCount => PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom.PlayerCount : 0;
    public bool ConnectedToMaster => PhotonNetwork.IsConnectedAndReady;
    public bool Settled => PhotonNetwork.IsConnectedAndReady || !IsConnecting;

    bool pendingJoin;
    GameObject myNet;

    public static string RosterText()
    {
        if (!PhotonNetwork.InRoom) return "NOT IN A SERVER";
        StringBuilder sb = new StringBuilder();
        foreach (Player p in PhotonNetwork.PlayerList)
        {
            Team t = GameManager.TeamOf(p);
            string tag = GameManager.I != null && GameManager.I.RoundActive ? (t == Team.Monster ? " (MONSTER)" : (t == Team.Spectator ? " (OUT)" : "")) : "";
            sb.AppendLine(p.NickName + tag);
        }
        return sb.ToString();
    }

    void Awake()
    {
        I = this;
        PhotonNetwork.PrefabPool = new RuntimePool();
        PhotonNetwork.AutomaticallySyncScene = false;
        PhotonNetwork.SendRate = 20;
        PhotonNetwork.SerializationRate = 20;
        SetupVoice();
    }

    void SetupVoice()
    {
#if PHOTON_VOICE_DEFINED
        GameObject go = new GameObject("PhotonVoice");
        go.transform.SetParent(transform, false);
        Photon.Voice.PUN.PhotonVoiceNetwork voiceNetwork = go.AddComponent<Photon.Voice.PUN.PhotonVoiceNetwork>();
        Photon.Voice.Unity.Recorder recorder = go.AddComponent<Photon.Voice.Unity.Recorder>();
        recorder.TransmitEnabled = true;
        recorder.VoiceDetection = false;
        voiceNetwork.PrimaryRecorder = recorder;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
#endif
    }

    public void Connect()
    {
        if (AntiCheat.Blocked) { StatusText = "ACCESS DENIED " + AntiCheat.Code; return; }
        if (PhotonNetwork.IsConnected || IsConnecting) return;

        AppSettings settings = PhotonNetwork.PhotonServerSettings.AppSettings;
        settings.AppIdRealtime = GameConfig.PunAppId;
        settings.AppIdVoice = GameConfig.VoiceAppId;
        settings.AppVersion = GameConfig.GameVersion;

        PhotonNetwork.NickName = SettingsStore.PlayerName;
        PhotonNetwork.AuthValues = new AuthenticationValues(StableId());
        IsConnecting = true;
        StatusText = "CONNECTING";
        PhotonNetwork.ConnectUsingSettings();
    }

    static string StableId()
    {
        if (!PlayerPrefs.HasKey("uid")) PlayerPrefs.SetString("uid", System.Guid.NewGuid().ToString("N"));
        return PlayerPrefs.GetString("uid");
    }

    void Update()
    {
        if (AntiCheat.Blocked && PhotonNetwork.InRoom) PhotonNetwork.LeaveRoom();
    }

    public void ToggleServer()
    {
        if (AntiCheat.Blocked)
        {
            StatusText = "ACCESS DENIED " + AntiCheat.Code;
            return;
        }
        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
            return;
        }

        if (!PhotonNetwork.IsConnectedAndReady)
        {
            pendingJoin = true;
            Connect();
            return;
        }
        JoinServer();
    }

    void JoinServer()
    {
        pendingJoin = false;
        StatusText = "JOINING";
        RoomOptions options = new RoomOptions
        {
            MaxPlayers = (byte)GameConfig.MaxPlayers,
            IsVisible = true,
            IsOpen = true,
            PublishUserId = true,
            CleanupCacheOnLeave = true
        };
        PhotonNetwork.JoinOrCreateRoom(GameConfig.RoomName, options, TypedLobby.Default);
    }

    public void PushLocalInfo()
    {
        PhotonNetwork.NickName = SettingsStore.PlayerName;
        if (!PhotonNetwork.InRoom) return;
        Color c = SettingsStore.PlayerColor;
        PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { "col", new Vector3(c.r, c.g, c.b) } });
    }

    public override void OnConnectedToMaster()
    {
        IsConnecting = false;
        StatusText = "ONLINE";
        if (pendingJoin) JoinServer();
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        IsConnecting = false;
        StatusText = cause == DisconnectCause.DisconnectByClientLogic ? "OFFLINE" : "DISCONNECTED";
        myNet = null;
    }

    public override void OnJoinedRoom()
    {
        StatusText = "IN SERVER 1";
        PushLocalInfo();
        Vector3 spawn = LocalPlayer.I ? LocalPlayer.I.head.position : Vector3.zero;
        myNet = PhotonNetwork.Instantiate("NetPlayer", spawn, Quaternion.identity);
    }

    public override void OnLeftRoom()
    {
        myNet = null;
        StatusText = PhotonNetwork.IsConnected ? "ONLINE" : "OFFLINE";
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        StatusText = "JOIN FAILED";
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        StatusText = "SERVER ERROR";
    }
}

#endif
