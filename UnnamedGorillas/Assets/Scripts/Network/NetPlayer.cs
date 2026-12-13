#if PHOTON_UNITY_NETWORKING
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class NetPlayer : MonoBehaviourPun, IPunObservable
{
    Transform head, left, right;
    PlayerAvatar avatar;

    Vector3 headPos, leftPos, rightPos;
    Quaternion headRot = Quaternion.identity, leftRot = Quaternion.identity, rightRot = Quaternion.identity;
    byte leftCurl, rightCurl, leftThumb, rightThumb;
    bool flashlight;
    bool gotFirstPacket;
    float nextProps;
    AudioSource voiceSource;
    readonly RemoteValidator validator = new RemoteValidator();
    public static readonly System.Collections.Generic.Dictionary<int, NetPlayer> ByActor = new System.Collections.Generic.Dictionary<int, NetPlayer>();
    public Vector3 HeadPos => headPos;
    public bool HasPosition => gotFirstPacket;

    public Team Team => GameManager.TeamOf(photonView.Owner);

    void Start()
    {
        if (photonView.IsMine)
        {
            name = "NetPlayer (mine)";
            return;
        }

        name = "NetPlayer (" + photonView.Owner.NickName + ")";
        ByActor[photonView.OwnerActorNr] = this;
        head = new GameObject("RemoteHead").transform;
        left = new GameObject("RemoteLeft").transform;
        right = new GameObject("RemoteRight").transform;

        avatar = PlayerAvatar.Create(null, false);
        avatar.Bind(head, left, right);

        Rigidbody rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        GameObject bodyGo = new GameObject("TagBody");
        bodyGo.transform.SetParent(transform, false);
        bodyGo.layer = LocalPlayer.BodyLayer;
        CapsuleCollider capsule = bodyGo.AddComponent<CapsuleCollider>();
        capsule.isTrigger = true;
        capsule.radius = 0.28f;
        capsule.height = 0.9f;
        capsule.center = new Vector3(0f, -0.3f, 0f);

        GameObject headGo = new GameObject("TagHead");
        headGo.transform.SetParent(transform, false);
        headGo.layer = LocalPlayer.BodyLayer;
        SphereCollider sphere = headGo.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.radius = 0.2f;

        ApplyProps();
    }

    void OnDestroy()
    {
        if (photonView != null) ByActor.Remove(photonView.OwnerActorNr);
        if (avatar) Destroy(avatar.gameObject);
        if (head) Destroy(head.gameObject);
        if (left) Destroy(left.gameObject);
        if (right) Destroy(right.gameObject);
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            LocalPlayer lp = LocalPlayer.I;
            if (lp == null) return;
            stream.SendNext(lp.head.position);
            stream.SendNext(lp.head.rotation);
            stream.SendNext(lp.leftHand.position);
            stream.SendNext(lp.leftHand.rotation);
            stream.SendNext(lp.rightHand.position);
            stream.SendNext(lp.rightHand.rotation);
            stream.SendNext((byte)(Mathf.Clamp01(lp.avatar.leftCurl) * 255f));
            stream.SendNext((byte)(Mathf.Clamp01(lp.avatar.rightCurl) * 255f));
            stream.SendNext((byte)(Mathf.Clamp01(lp.avatar.leftThumb) * 255f));
            stream.SendNext((byte)(Mathf.Clamp01(lp.avatar.rightThumb) * 255f));
            stream.SendNext(lp.avatar.flashlightOn);
        }
        else
        {
            headPos = (Vector3)stream.ReceiveNext();
            headRot = (Quaternion)stream.ReceiveNext();
            leftPos = (Vector3)stream.ReceiveNext();
            leftRot = (Quaternion)stream.ReceiveNext();
            rightPos = (Vector3)stream.ReceiveNext();
            rightRot = (Quaternion)stream.ReceiveNext();
            leftCurl = (byte)stream.ReceiveNext();
            rightCurl = (byte)stream.ReceiveNext();
            leftThumb = (byte)stream.ReceiveNext();
            rightThumb = (byte)stream.ReceiveNext();
            flashlight = (bool)stream.ReceiveNext();

            int violation = validator.Feed(headPos, leftPos, rightPos, Time.time);
            if (violation != 0) GameManager.ReportOffender(photonView.Owner, violation);

            if (!gotFirstPacket && head != null)
            {
                gotFirstPacket = true;
                head.SetPositionAndRotation(headPos, headRot);
                left.SetPositionAndRotation(leftPos, leftRot);
                right.SetPositionAndRotation(rightPos, rightRot);
            }
        }
    }

    void Update()
    {
        if (photonView.IsMine || avatar == null) return;

        float k = 1f - Mathf.Exp(-18f * Time.deltaTime);
        if (!gotFirstPacket)
        {
            return;
        }

        if ((head.position - headPos).sqrMagnitude > 25f)
        {
            head.SetPositionAndRotation(headPos, headRot);
            left.SetPositionAndRotation(leftPos, leftRot);
            right.SetPositionAndRotation(rightPos, rightRot);
        }
        else
        {
            head.position = Vector3.Lerp(head.position, headPos, k);
            head.rotation = Quaternion.Slerp(head.rotation, headRot, k);
            left.position = Vector3.Lerp(left.position, leftPos, k);
            left.rotation = Quaternion.Slerp(left.rotation, leftRot, k);
            right.position = Vector3.Lerp(right.position, rightPos, k);
            right.rotation = Quaternion.Slerp(right.rotation, rightRot, k);
        }

        transform.position = head.position;

        avatar.leftCurl = leftCurl / 255f;
        avatar.rightCurl = rightCurl / 255f;
        avatar.leftThumb = leftThumb / 255f;
        avatar.rightThumb = rightThumb / 255f;
        avatar.flashlightOn = flashlight;

        if (Time.time > nextProps)
        {
            nextProps = Time.time + 0.25f;
            ApplyProps();
        }

#if PHOTON_VOICE_DEFINED
        if (voiceSource == null) voiceSource = GetComponent<AudioSource>();
        if (voiceSource != null)
        {
            voiceSource.spatialBlend = 1f;
            voiceSource.maxDistance = 30f;
            voiceSource.rolloffMode = AudioRolloffMode.Linear;
            voiceSource.volume = Team == global::Team.Monster ? SettingsStore.MonsterVolume : 1f;
        }
#endif
    }

    void ApplyProps()
    {
        Player owner = photonView.Owner;
        if (owner == null) return;

        avatar.SetName(owner.NickName);
        if (owner.CustomProperties.TryGetValue("col", out object c) && c is Vector3 v)
            avatar.SetColor(new Color(v.x, v.y, v.z));

        Team t = GameManager.TeamOf(owner);
        double reveal = owner.CustomProperties.TryGetValue("rev", out object r) ? (double)r : 0.0;
        bool show = t == Team.Monster && (GameManager.Mode != GameMode.ShapeShifter || reveal > PhotonNetwork.Time);
        avatar.SetMonster(show);
    }
}

#endif
