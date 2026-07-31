using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CasinoBot.Models.Entities.Roulette;

public class RouletteBet
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Id { get; set; }
    public Guid GameId { get; set; }
    public ulong UserId { get; set; }
    public RouletteBetType BetType { get; set; }
    public uint? Number { get; set; }
    public decimal Amount { get; set; }
}