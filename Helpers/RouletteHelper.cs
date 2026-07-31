using CasinoBot.Models.Entities.Roulette;
using static CasinoBot.Config.RouletteConfig;

namespace CasinoBot.Helpers;

public static class RouletteHelper
{
    public static string FormatBet(RouletteBet bet)
    {
        return bet.BetType switch
        {
            RouletteBetType.Number =>
                $"Number {bet.Number} (${bet.Amount})",

            RouletteBetType.Red =>
                $"🔴 Red (${bet.Amount})",

            RouletteBetType.Black =>
                $"⚫ Black (${bet.Amount})",

            RouletteBetType.Odd =>
                $"Odd (${bet.Amount})",

            RouletteBetType.Even =>
                $"Even (${bet.Amount})",

            RouletteBetType.Low =>
                $"Low (${bet.Amount})",

            RouletteBetType.High =>
                $"High (${bet.Amount})",

            RouletteBetType.Dozen1 =>
                $"1st Dozen (${bet.Amount})",

            RouletteBetType.Dozen2 =>
                $"2nd Dozen (${bet.Amount})",

            RouletteBetType.Dozen3 =>
                $"3rd Dozen (${bet.Amount})",

            _ => $"{bet.BetType} (${bet.Amount})"
        };
    }

    public static decimal CalculatePayout(RouletteBet bet, int winningNumber)
    {
        if (bet.BetType == RouletteBetType.Number)
        {
            return bet.Number == winningNumber
                ? bet.Amount * 35
                : 0;
        }

        return bet.BetType switch
        {
            RouletteBetType.Red when IsRed(winningNumber)
                => bet.Amount,

            RouletteBetType.Black when IsBlack(winningNumber)
                => bet.Amount,

            RouletteBetType.Odd when winningNumber != 0 && winningNumber % 2 == 1
                => bet.Amount,

            RouletteBetType.Even when winningNumber != 0 && winningNumber % 2 == 0
                => bet.Amount,

            RouletteBetType.Low when winningNumber is >= 1 and <= 18
                => bet.Amount,

            RouletteBetType.High when winningNumber is >= 19 and <= 36
                => bet.Amount,

            RouletteBetType.Dozen1 when winningNumber is >= 1 and <= 12
                => bet.Amount * 2,

            RouletteBetType.Dozen2 when winningNumber is >= 13 and <= 24
                => bet.Amount * 2,

            RouletteBetType.Dozen3 when winningNumber is >= 25 and <= 36
                => bet.Amount * 2,

            _ => 0
        };
    }

    public static bool IsRed(int number)
        => RedNumbers.Contains(number);

    private static bool IsBlack(int number)
        => number != 0 && !RedNumbers.Contains(number);
    
    public static string GetColorEmoji(int number)
    {
        if (number == 0)
            return "🟢";

        return RedNumbers.Contains(number) ? "🔴" : "⚫";
    }
}