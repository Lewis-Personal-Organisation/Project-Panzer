using System;
using Unity.Collections;
using Unity.Netcode;
using Utilities;

[Serializable]
public class PlayerNetworkAvatar : NetworkBehaviour
{
    public VehicleController vehicle;

    public readonly NetworkVariableAdv<int> netIndex = new NetworkVariableAdv<int>(writePerm: NetworkVariableWritePermission.Server);
    public readonly NetworkVariableAdv<FixedString64Bytes> netId = new NetworkVariableAdv<FixedString64Bytes>(writePerm: NetworkVariableWritePermission.Server);
    public readonly NetworkVariableAdv<FixedString64Bytes> netName = new NetworkVariableAdv<FixedString64Bytes>(writePerm: NetworkVariableWritePermission.Server);
    public readonly NetworkVariableAdv<int> netScore = new NetworkVariableAdv<int>(writePerm: NetworkVariableWritePermission.Owner);

    private int pendingIndex;
    private FixedString64Bytes pendingId;
    private FixedString64Bytes pendingName;
    
    public int Index => netIndex.Value;
    public string Id => netId.Value.ToString();
    public string PlayerName => netName.Value.ToString();

    
    /// Server only: call after Instantiate, before SpawnWithOwnership
    public void Initialise(int index, string id, string playerName)
    {
        pendingIndex = index;
        pendingId = id;
        pendingName = playerName;
    }
    
    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Before Bind and AddPlayerAvatar, so both see the real values
        if (IsServer)
        {
            netIndex.Value = pendingIndex;
            netId.Value = pendingId;
            netName.Value = pendingName;
        }
        
        netName.Bind((old, current) =>
        {
            gameObject.name = $"{current.ToString() + (IsOwner ? "(Local Player)":"(Other Player)")}";
        });
        netScore.Bind((old, current) => UnityEngine.Debug.Log($"Bound {netName.Value}'s Score: {current}"));
        
        GameplayNetworkManager.Instance?.AddPlayerAvatar(this);
        if (IsOwner) GameplayNetworkManager.Instance?.SetLocalAvatar(this);
    }

    public override void OnNetworkDespawn()
    {
        netName.Unbind();
        netScore.Unbind();
        base.OnNetworkDespawn();
    }
}
