using System.Collections.Generic;

/// <summary>
/// What everyone put in for a match. Only the server has one, and it tells everyone what to do with their own cigarettes.
/// </summary>
public class CigarettePot
{
    private readonly List<LobbyPlayer> payers = new();
    private int size;

    // Bots don't pay
    public void Open(List<PlayerNetworkController> fighters, CigaretteConfig config)
    {
        payers.Clear();
        size = 0;
        foreach (PlayerNetworkController fighter in fighters)
        {
            LobbyPlayer payer = FindPayer(fighter);
            if (payer == null) continue;

            payers.Add(payer);
            size += config.entry + config.prisonShare;
            payer.PutInRpc(config.entry);
        }
    }

    // Returns what the winner got. Nobody gets anything when a bot won
    public int PayOut(PlayerNetworkController winner)
    {
        LobbyPlayer paid = winner == null ? null : FindPayer(winner);
        int won = paid == null || !payers.Contains(paid) ? 0 : size;
        foreach (LobbyPlayer payer in payers)
        {
            if (IsHere(payer)) payer.SettleRpc(payer == paid ? won : 0);
        }

        payers.Clear();
        return won;
    }

    // The match didn't get to its end. Whoever hosts only loses his share if it was him who left
    public void GiveBack(bool isHostLeaving)
    {
        foreach (LobbyPlayer payer in payers)
        {
            if (!IsHere(payer)) continue;

            if (isHostLeaving && payer.IsOwner) payer.SettleRpc(0);
            else payer.TakeBackRpc();
        }

        payers.Clear();
    }

    private static bool IsHere(LobbyPlayer payer) { return payer != null && payer.IsSpawned; }

    private static LobbyPlayer FindPayer(PlayerNetworkController fighter)
    {
        if (fighter.TryGetComponent(out PlayerDummyController _)) return null;

        foreach (LobbyPlayer player in LobbyPlayer.All)
        {
            if (player.OwnerClientId == fighter.OwnerClientId) return player;
        }

        return null;
    }
}
