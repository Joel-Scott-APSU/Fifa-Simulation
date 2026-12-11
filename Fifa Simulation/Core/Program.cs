using Fifa_Simulation.Groups;
using Fifa_Simulation.Helpers;
using Fifa_Simulation.Teams;
using Fifa_Simulation.Tournaments;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Fifa_Simulation.Core
{
    class Program
    {
        static void Main()
        {
            Console.WriteLine("1 - Full FIFA Simulation");
            Console.WriteLine("2 - Individual Match Test");
            Console.Write("Select mode: ");

            string input = Console.ReadLine();

            switch (input)
            {
                case "1":
                        RunFifaSimulation();               
                        break;
                    

                case "2":
                    RunIndividualMatch();
                    break;

                default:
                    Console.WriteLine("Invalid option.");
                    break;
            }

            Console.ReadLine();

            Console.WriteLine("Would you like to run another simulation? (y/n)");
            string again = Console.ReadLine();
            if (again.ToLower() == "y")
            {
                Main();
            }
            else
            {
                Console.WriteLine("Exiting program. Goodbye!");
            }
        }

        static void RunFifaSimulation()
        {
            string folderPathSims = @"C:\Users\Joel\Desktop\Fifa Simulation\Output\Simulations";
            string folderPathSnapshots = @"C:\Users\Joel\Desktop\Fifa Simulation\Output\Snapshots";
            string baseName = "Sim";
            string snapshotBaseName = "Snapshots";
            string extension = ".txt";
            int counter = 1;

            if (!Directory.Exists(folderPathSims))
                Directory.CreateDirectory(folderPathSims);

            if (!Directory.Exists(folderPathSnapshots))
                Directory.CreateDirectory(folderPathSnapshots);

            while (File.Exists(Path.Combine(folderPathSims, $"{baseName} {counter}{extension}")) ||
                   File.Exists(Path.Combine(folderPathSnapshots, $"{snapshotBaseName} {counter}{extension}")))
            {
                counter++;
            }

            string simPath = Path.Combine(folderPathSims, $"{baseName} {counter}{extension}");
            string snapshotPath = Path.Combine(folderPathSnapshots, $"{snapshotBaseName} {counter}{extension}");

            List<SimulationSnapshot> snapshots = new();
            Dictionary<string, TeamStats> teamStatsByName = new();

            using (StreamWriter simWriter = new StreamWriter(simPath))
            {
                simWriter.WriteLine($"\n\n################ FULL RUN {1} ################");

                Tournament tournament = new Tournament();
                SimulationSnapshot snapshot = tournament.RunThreeSimulations(simWriter, 1);

                snapshots.Add(snapshot);
                UpdateTeamStatsFromSnapshot(snapshot, teamStatsByName);
            }

            using (StreamWriter snapshotWriter = new StreamWriter(snapshotPath))
            {
                WriteSnapshots(snapshotWriter, snapshots);
                WriteTeamStats(snapshotWriter, teamStatsByName);
            }

            Console.WriteLine($"Simulation complete! Results saved to: {simPath}");
            Console.WriteLine($"Snapshot results saved to: {snapshotPath}");
            Console.ReadLine();
        }

        static TeamStats GetOrCreateTeamStats(string teamName, Dictionary<string, TeamStats> teamStatsByName)
        {
            if (!teamStatsByName.TryGetValue(teamName, out TeamStats stats))
            {
                stats = new TeamStats
                {
                    TeamName = teamName
                };
                teamStatsByName[teamName] = stats;
            }

            return stats;
        }

        static void UpdateTeamStatsFromSnapshot(SimulationSnapshot snapshot, Dictionary<string, TeamStats> teamStatsByName)
        {
            UpdateEventStats(snapshot.Major1Top4, teamStatsByName, 1);
            UpdateEventStats(snapshot.Major2Top4, teamStatsByName, 2);
            UpdateEventStats(snapshot.Major3Top4, teamStatsByName, 3);
            UpdateEventStats(snapshot.WorldsTop4, teamStatsByName, 4);
        }

        static void UpdateEventStats(List<Team> top4, Dictionary<string, TeamStats> teamStatsByName, int eventNumber)
        {
            if (top4 == null || top4.Count == 0)
                return;

            for (int i = 0; i < top4.Count; i++)
            {
                Team team = top4[i];
                TeamStats stats = GetOrCreateTeamStats(team.name, teamStatsByName);

                switch (eventNumber)
                {
                    case 1:
                        stats.Major1Top4s++;
                        if (i == 0) stats.Major1Wins++;
                        break;

                    case 2:
                        stats.Major2Top4s++;
                        if (i == 0) stats.Major2Wins++;
                        break;

                    case 3:
                        stats.Major3Top4s++;
                        if (i == 0) stats.Major3Wins++;
                        break;

                    case 4:
                        stats.WorldsTop4s++;
                        if (i == 0) stats.WorldsWins++;
                        break;
                }
            }
        }

        static void WriteSnapshots(StreamWriter writer, List<SimulationSnapshot> snapshots)
        {
            writer.WriteLine("==================================================");
            writer.WriteLine("SIMULATION SNAPSHOTS");
            writer.WriteLine("==================================================");

            foreach (var snapshot in snapshots)
            {
                writer.WriteLine($"\n================ RUN {snapshot.SimulationNumber} ================");

                WriteTop4(writer, "Major 1 Top 4", snapshot.Major1Top4);
                WriteTop4(writer, "Major 2 Top 4", snapshot.Major2Top4);
                WriteTop4(writer, "Major 3 Top 4", snapshot.Major3Top4);
                WriteTop4(writer, "Worlds Top 4", snapshot.WorldsTop4);
                WriteWorldsQualifyList(writer, snapshot.WorldsQualifyList);
            }
        }

        static void WriteTop4(StreamWriter writer, string title, List<Team> teams)
        {
            writer.WriteLine($"\n{title}:");

            if (teams == null || teams.Count == 0)
            {
                writer.WriteLine("No teams recorded.");
                return;
            }

            for (int i = 0; i < teams.Count; i++)
            {
                writer.WriteLine($"{i + 1}. {teams[i].name} [{teams[i].Region}]");
            }
        }

        static void WriteWorldsQualifyList(StreamWriter writer, List<Team> teams)
        {
            writer.WriteLine("\nWorlds Qualify List:");
            if (teams == null || teams.Count == 0)
            {
                writer.WriteLine("No teams qualified for Worlds.");
                return;
            }
            for (int i = 0; i < teams.Count; i++)
            {
                var average = teams[i].majorFinishes.Average();
                writer.WriteLine($"{i + 1}. Team Name: {teams[i].name} Team Average: {average:F2}");
            }
        }

        static void WriteTeamStats(StreamWriter writer, Dictionary<string, TeamStats> teamStatsByName)
        {
            writer.WriteLine("\n==================================================");
            writer.WriteLine("AGGREGATE TEAM STATS");
            writer.WriteLine("==================================================");

            var ordered = teamStatsByName.Values
                .OrderByDescending(t => t.WorldsWins)
                .ThenByDescending(t => t.WorldsTop4s)
                .ThenByDescending(t => t.Major1Wins + t.Major2Wins + t.Major3Wins)
                .ThenByDescending(t => t.Major1Top4s + t.Major2Top4s + t.Major3Top4s)
                .ThenBy(t => t.TeamName)
                .ToList();

            foreach (var team in ordered)
            {
                writer.WriteLine($"\n{team.TeamName}");
                writer.WriteLine($"  Major 1  - Wins: {team.Major1Wins}, Top 4s: {team.Major1Top4s}");
                writer.WriteLine($"  Major 2  - Wins: {team.Major2Wins}, Top 4s: {team.Major2Top4s}");
                writer.WriteLine($"  Major 3  - Wins: {team.Major3Wins}, Top 4s: {team.Major3Top4s}");
                writer.WriteLine($"  Worlds   - Wins: {team.WorldsWins}, Top 4s: {team.WorldsTop4s}");
            }
        }

        static void RunIndividualMatch()
        {
            Team Classic_XI = new Team(
                "Classic XI",
                2250,
                "Wildcard",
                92,
                92,
                91);

            Team Zlatan_FC = new Team(
                "Zlatan FC",
                2210,
                "Wildcard",
                91,
                91,
                91);

            Team Serie_A_Historic = new Team(
                "Serie A Historic",
                2200,
                "Wildcard",
                92,
                91,
                89);

            Team La_Liga_Historic = new Team(
                "La Liga Historic",
                2160,
                "Wildcard",
                92,
                90,
                88);

            Team Real_Madrid_Historic = new Team(
                "Real Madrid Historic",
                2140,
                "Wildcard",
                90,
                90,
                87);

            Team Bayern_Munich_Historic = new Team(
                "Bayern Munich Historic",
                2120,
                "Wildcard",
                90,
                88,
                89);

            Team Bundesliga_Historic = new Team(
                "Bundesliga Historic",
                2100,
                "Wildcard",
                90,
                88,
                89);

            Team Ligue_1_Historic = new Team(
                "Ligue 1 Historic",
                2090,
                "Wildcard",
                89,
                89,
                88);

            Team Soccer_Aid = new Team(
                "Soccer Aid",
                2080,
                "Wildcard",
                88,
                89,
                89);

            Team Juventus_Historic = new Team(
                "Juventus Historic",
                2060,
                "Wildcard",
                88,
                89,
                87);

            Team Premier_League_Historic = new Team(
                "Premier League Historic",
                2050,
                "Wildcard",
                89,
                87,
                87);

            Team Chelsea_Historic = new Team(
                "Chelsea Historic",
                2020,
                "Wildcard",
                88,
                87,
                86);

            Team Liverpool_Historic = new Team(
                "Liverpool Historic",
                2010,
                "Wildcard",
                87,
                87,
                86);

            /*Match match1 = new Match(Soccer_Aid, Bayern_Munich_Historic);
            MatchResult result1 = match1.Play();
            Console.WriteLine($"{result1}");

            Match match2 = new Match(Chelsea_Historic, Bundesliga_Historic);
            MatchResult result2 = match2.Play();
            Console.WriteLine($"{result2}");

            Match match3 = new Match(Liverpool_Historic, Premier_League_Historic);
            MatchResult result3 = match3.Play();
            Console.WriteLine($"{result3}");

            Match match4 = new Match(Juventus_Historic, La_Liga_Historic);
            MatchResult result4 = match4.Play();
            Console.WriteLine($"{result4}");

            Match match5 = new Match(Ligue_1_Historic, Real_Madrid_Historic);
            MatchResult result5 = match5.Play();
            Console.WriteLine($"{result5}");

            Match match6 = new Match(Serie_A_Historic, Bundesliga_Historic);
            MatchResult result6 = match6.Play();
            Console.WriteLine($"{result6}"); */
        }
    }
}