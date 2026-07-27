namespace CasinoBot.Models;

public class UpdateStatsResponse
{
    public ulong Spins { get; set; }
    public decimal BlackjackWin { get; set; }
    public decimal RouletteWin { get; set; }
    public decimal Balance { get; set; }
}