using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CasinoBot.Models.Entities.Roulette;

public class RouletteGame
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Id { get; set; }
    public ulong MessageId { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime EndsAt { get; set; }
    [MaxLength(256)]
    public RouletteGameStatus Status { get; set; }
    public uint WinningNumber { get; set; }
}