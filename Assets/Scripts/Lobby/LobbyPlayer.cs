using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Someone who is connected: which cell is theirs, their name, their look and what's in their cell. Stays from the lobby through every fight.
/// </summary>
public class LobbyPlayer : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerLookConfig looks;
    [SerializeField] private CellRegistry cellSlots;

    public static readonly List<LobbyPlayer> All = new();
    public static event System.Action OnChanged; // Anyone came, left or looks different

    private readonly NetworkVariable<int> seat = new(-1);
    private readonly NetworkVariable<FixedString32Bytes> shownName = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    private PrisonerLook look;
    private CellLook cell;
    private bool hasLook;

    public int GetSeat() { return seat.Value; }
    public PrisonerLook GetLook() { return look; }
    public CellLook GetCell() { return cell; }
    public bool HasLook() { return hasLook; }

    // Whoever didn't type one goes by the number of their cell
    public string GetShownName()
    {
        string typedName = shownName.Value.ToString();
        return typedName.Length > 0 ? typedName : "P" + (seat.Value + 1);
    }

    public static LobbyPlayer GetMine()
    {
        foreach (LobbyPlayer player in All)
        {
            if (player.IsOwner) return player;
        }

        return null;
    }

    // Server only
    public void SetSeat(int newSeat) { seat.Value = newSeat; }

    public override void OnNetworkSpawn()
    {
        All.Add(this);
        seat.OnValueChanged += HandleSeatChanged;
        shownName.OnValueChanged += HandleNameChanged;
        if (IsOwner) SendProfile();
        OnChanged?.Invoke();
    }

    public override void OnNetworkDespawn()
    {
        All.Remove(this);
        seat.OnValueChanged -= HandleSeatChanged;
        shownName.OnValueChanged -= HandleNameChanged;
        OnChanged?.Invoke();
    }

    public override void OnDestroy()
    {
        All.Remove(this); // Leaving play mode doesn't always despawn first
        base.OnDestroy();
    }

    // For whoever joins later
    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        serializer.SerializeValue(ref hasLook);
        if (!hasLook) return;

        look.NetworkSerialize(serializer);
        cell.NetworkSerialize(serializer);
        if (serializer.IsReader) TakeLook(look, cell);
    }

    // Someone else's, so it may not fit this version of the game
    private void TakeLook(PrisonerLook newLook, CellLook newCell)
    {
        look = looks.KeepWhatExists(newLook);
        cell = cellSlots.KeepWhatExists(newCell);
        hasLook = true;
    }

    // Your own only, also after changing it
    public void SendProfile()
    {
        shownName.Value = ProfileManager.Instance.GetPlayerName();
        SendLookToServerRpc(ProfileManager.Instance.GetLook(), ProfileManager.Instance.GetCell());
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void SendLookToServerRpc(PrisonerLook newLook, CellLook newCell) { SendLookRpc(newLook, newCell); }

    [Rpc(SendTo.ClientsAndHost)]
    private void SendLookRpc(PrisonerLook newLook, CellLook newCell)
    {
        TakeLook(newLook, newCell);
        OnChanged?.Invoke();
    }

    #region CIGARETTES
    // The server decides, and everyone keeps their own
    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    public void PutInRpc(int amount) { CigaretteManager.Instance.PutIn(amount); }

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    public void SettleRpc(int won) { CigaretteManager.Instance.Settle(won); }

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    public void TakeBackRpc() { CigaretteManager.Instance.TakeBack(); }
    #endregion

    private void HandleSeatChanged(int oldSeat, int newSeat) { OnChanged?.Invoke(); }
    private void HandleNameChanged(FixedString32Bytes oldName, FixedString32Bytes newName) { OnChanged?.Invoke(); }
}
