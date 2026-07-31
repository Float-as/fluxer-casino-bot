using CasinoBot.Models.Entities.Roulette;

namespace CasinoBot.Models.Roulette;

public class RouletteBetResult
{
    public RouletteBet Bet { get; set; } = null!;
    public decimal Payout { get; set; }
    public bool Won => Payout > 0;
}