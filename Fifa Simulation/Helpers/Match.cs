using Fifa_Simulation.Teams;
using System;

namespace Fifa_Simulation.Helpers
{
    public class Match
    {
        private static readonly Random rng = new Random();

        private readonly Team teamA;
        private readonly Team teamB;

        // Performance variance
        private const int MaxBiasEloSwing = 120;

        // Fatigue
        private const double FatiguePerMatch = 0.02;
        private const double MaxFatigue = 0.40;


        public Match(Team teamA, Team teamB)
        {
            this.teamA = teamA;
            this.teamB = teamB;
        }


        public MatchResult Play()
        {
            double effectiveEloA = GetEffectiveElo(teamA);
            double effectiveEloB = GetEffectiveElo(teamB);


            int goalsA = GenerateGoals(
                teamA,
                teamB,
                effectiveEloA,
                effectiveEloB);


            int goalsB = GenerateGoals(
                teamB,
                teamA,
                effectiveEloB,
                effectiveEloA);


            Team winner;
            bool wentToPenalties = false;
            PenaltyResult penalties = null;


            // Normal result
            if (goalsA > goalsB)
            {
                winner = teamA;
            }
            else if (goalsB > goalsA)
            {
                winner = teamB;
            }
            else
            {
                penalties = PenaltyShootout(teamA, teamB);

                winner = penalties.TeamAPenalties > penalties.TeamBPenalties
                    ? teamA
                    : teamB;

                wentToPenalties = true;
            }


            // Update team records
            teamA.MatchCounter++;
            teamB.MatchCounter++;

            winner.Wins++;

            Team loser = winner == teamA
                ? teamB
                : teamA;

            loser.Losses++;


            return new MatchResult(
                teamA,
                teamB,
                goalsA,
                goalsB,
                winner,
                wentToPenalties,
                penalties
            );
        }



        private static int GenerateGoals(
            Team attackingTeam,
            Team defendingTeam,
            double attackingElo,
            double defendingElo)
        {
            double expectedGoals;


            // Use detailed ratings if available
            if (attackingTeam.Attack > 0 &&
                attackingTeam.Midfield > 0 &&
                defendingTeam.Defense > 0)
            {
                double attackPower =
                    (attackingTeam.Attack * 0.60) +
                    (attackingTeam.Midfield * 0.40);


                double defensePower =
                    defendingTeam.Defense;


                double difference =
                    attackPower - defensePower;


                expectedGoals =
                    1.35 + (difference / 20);
            }
            else
            {
                // Fallback to Elo
                double eloDifference =
                    attackingElo - defendingElo;


                expectedGoals =
                    1.35 + (eloDifference / 400);
            }


            expectedGoals = Math.Clamp(
                expectedGoals,
                0.2,
                5.0);


            return RollGoals(expectedGoals);
        }



        private static int RollGoals(double expectedGoals)
        {
            double roll = rng.NextDouble();


            if (roll < 0.20)
                return 0;


            if (roll < 0.55)
                return Math.Max(
                    0,
                    (int)Math.Round(expectedGoals - 1));


            if (roll < 0.90)
                return (int)Math.Round(expectedGoals);


            return (int)Math.Round(expectedGoals + 1);
        }



        private static PenaltyResult PenaltyShootout(
    Team teamA,
    Team teamB)
        {
            int scoreA = 0;
            int scoreB = 0;


            // Five penalties each
            for (int i = 0; i < 5; i++)
            {
                if (rng.NextDouble() < 0.75)
                    scoreA++;

                if (rng.NextDouble() < 0.75)
                    scoreB++;
            }


            // Sudden death
            while (scoreA == scoreB)
            {
                if (rng.NextDouble() < 0.75)
                    scoreA++;

                if (rng.NextDouble() < 0.75)
                    scoreB++;
            }


            return new PenaltyResult(scoreA, scoreB);
        }



        private static double GetEffectiveElo(Team team)
        {
            bool aboveBaseline =
                rng.NextDouble() < 0.5;


            double swing =
                rng.NextDouble() * MaxBiasEloSwing;


            double fatigue =
                team.MatchCounter * FatiguePerMatch;


            fatigue = Math.Min(
                fatigue,
                MaxFatigue);


            if (aboveBaseline)
            {
                swing *= (1.0 - fatigue);
            }
            else
            {
                swing *= -(1.0 + fatigue);
            }


            return team.elo + swing;
        }



        private static double GetWinProbability(
            double eloA,
            double eloB)
        {
            return 1.0 /
                (1.0 +
                Math.Pow(10,
                (eloB - eloA) / 400.0));
        }
    }



    public class MatchResult
    {
        public Team TeamA { get; }
        public Team TeamB { get; }

        public int GoalsA { get; }
        public int GoalsB { get; }

        public Team Winner { get; }

        public bool WentToPenalties { get; }
        public PenaltyResult Penalties { get; }


        public MatchResult(
            Team teamA,
            Team teamB,
            int goalsA,
            int goalsB,
            Team winner,
            bool wentToPenalties,
            PenaltyResult penalties)
        {
            TeamA = teamA;
            TeamB = teamB;

            GoalsA = goalsA;
            GoalsB = goalsB;

            Winner = winner;

            WentToPenalties = wentToPenalties;

            Penalties = penalties;
        }


        public override string ToString()
        {
            string result =
                $"{TeamA.name} {GoalsA} - {GoalsB} {TeamB.name}";

            if (WentToPenalties)
            {
                result +=
                    $" | Winner: {Winner.name} " +
                    $"(Penalties {Penalties.TeamAPenalties}-{Penalties.TeamBPenalties})";
            }
            else
            {
                result += $" | Winner: {Winner.name}";
            }

            return result;
        }
    }

    public class PenaltyResult
    {
        public int TeamAPenalties { get; }
        public int TeamBPenalties { get; }


        public PenaltyResult(int teamAPenalties, int teamBPenalties)
        {
            TeamAPenalties = teamAPenalties;
            TeamBPenalties = teamBPenalties;
        }
    }
}