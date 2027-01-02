using UnityEngine;

/// <summary>
/// What cards do with whatever lies under his feet: drinking blood and eating flesh. Server only.
/// </summary>
public class PlayerGroundCards
{
    private const float FeetHeight = -22f; // Pixels from the body's centre
    private const int Reach = 7; // Pixels to either side of his feet

    private readonly PlayerNetworkController self;
    private readonly PlayerController player;
    private readonly PlayerCardController cards;
    private int tick;

    public PlayerGroundCards(PlayerNetworkController newSelf)
    {
        self = newSelf;
        player = self.GetPlayerController();
        cards = self.GetCardController();
    }

    public void Run()
    {
        tick++;
        PlayerMoveState state = player.GetMoveState();
        if (player.IsDead() || !state.IsGrounded()) return;

        Vector2 feet = state.position + Vector2.up * (FeetHeight * PixelScale.UnitsPerPixel);
        if (cards.Count(CardID.Vampire) > 0) Drink(feet);
        if (cards.Count(CardID.Cannibal) > 0 && state.playerState == PlayerState.Crouching) Eat(feet);
    }

    private void Drink(Vector2 feet)
    {
        CardConfig config = cards.GetConfig();
        if (tick % config.vampire.drinkTicks != 0 || self.GetHealthController().GetHealth() >= 100f * (1 + cards.GetSynergyCount(SynergyID.Blood_Bag))) return;
        if (!MatterManager.Instance.TryFindGroundBlood(feet, Reach, out int cell, out int volume)) return;

        BloodManager.Instance.TakeOffFloor(cell);
        self.GetDamageController().Drink(volume * config.vampire.floorShare * cards.GetStat(StatID.Blood_Drinking, 0f));
    }

    // What's loose goes straight into his mouth. Off a body he has to bite it first, and the bones stay
    private void Eat(Vector2 feet)
    {
        CardConfig config = cards.GetConfig();
        if (self.GetHealthController().GetHealth() >= 100f) return;
        if (tick % config.cannibal.eatTicks == 0 && MatterManager.Instance.TryEat(feet, Reach)) self.GetDamageController().Drink(config.cannibal.fleshVolume * cards.Count(CardID.Cannibal));
        if (tick % config.cannibal.biteTicks != 0) return;

        Vector2 above = feet + Vector2.up * (12f * PixelScale.UnitsPerPixel);
        foreach (SeveredPiece piece in SeveredPiece.All)
        {
            for (int side = -Reach; side <= Reach; side += Reach)
            {
                Vector2 start = above + Vector2.right * (side * PixelScale.UnitsPerPixel);
                if (!piece.TryHitPixel(start, Vector2.down, 14f * PixelScale.UnitsPerPixel, 2, out float distance, out BodySegment segment, out Vector2Int cell)) continue;

                piece.Hit(segment, cell, start + Vector2.down * distance, Vector2.down, config.cannibal.bite, HitForce.Normal);
                return;
            }
        }
    }
}
