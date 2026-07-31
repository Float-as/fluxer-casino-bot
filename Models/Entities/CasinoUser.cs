using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CasinoBot.Models.Entities;

public class CasinoUser
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public ulong UserId { get; set; }
    
    [Required]
    [MaxLength(256)]
    public string? UserName { get; set; }

    [Required]
    public ulong WheelSpinsCount { get; set; }

    [Required]
    public ulong BlackjackRounds { get; set; }
    [Required]
    public ulong BlackjackRoundsWon { get; set; }
    [Required]
    public decimal BlackjackWinnings { get; set; }

    [Required]
    public ulong RouletteRounds { get; set; }
    [Required]
    public ulong RouletteRoundsWon { get; set; }
    [Required]
    public decimal RouletteWinnings { get; set; }

    [Required]
    public decimal Balance { get; set; }
    
    [Required]
    public DateTime CreationDate { get; set; }
    
    [Required]
    public DateTime LastUpdate { get; set; }
}