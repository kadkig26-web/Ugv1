#if PHOTON_UNITY_NETWORKING
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class RuntimePool : IPunPrefabPool
{
    public GameObject Instantiate(string prefabId, Vector3 position, Quaternion rotation)
    {
        GameObject go = new GameObject("NetPlayer");
        go.SetActive(false);
        go.transform.SetPositionAndRotation(position, rotation);

        PhotonView view = go.AddComponent<PhotonView>();
        NetPlayer player = go.AddComponent<NetPlayer>();
        view.ObservedComponents = new List<Component> { player };
        view.Synchronization = ViewSynchronization.UnreliableOnChange;
        view.OwnershipTransfer = OwnershipOption.Fixed;

#if PHOTON_VOICE_DEFINED
        Photon.Voice.PUN.PhotonVoiceView voice = go.AddComponent<Photon.Voice.PUN.PhotonVoiceView>();
        voice.UsePrimaryRecorder = true;
        voice.AutoCreateSpeakerIfNotFound = true;
#endif
        return go;
    }

    public void Destroy(GameObject gameObject)
    {
        Object.Destroy(gameObject);
    }
}

#endif
