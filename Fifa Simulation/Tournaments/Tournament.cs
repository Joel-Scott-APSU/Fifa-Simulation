using Fifa_Simulation.Groups;
using Fifa_Simulation.Helpers;
using Fifa_Simulation.Teams;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Fifa_Simulation.Tournaments
{
    public class Tournament
    {
        private List<Team> Major1Top4 = new();
        private List<Team> Major2Top4 = new();
        private List<Team> Major3Top4 = new();
        private List<Team> WorldsTop4 = new();
        private List<Team> averageMajorFinish = new();

        private List<Team> majorWinners = new();

        //private List<Team> 
        public Tournament() 
        { 
            List<Team> allteams = TeamFactory.GetAllTeams(); 
            foreach (Team team in allteams)
            {
                team.ResetTotalPoints();
            }
        }

        public SimulationSnapshot RunThreeSimulations(StreamWriter writer, int simulationNumber)
        {
            if (writer == null)
                throw new ArgumentNullException(nameof(writer));

            List<Team> previousMajorFinalOrder = null;
            List<Team> lastMajorTeams = null;

            for (int sim = 0; sim < 3; sim++)
            {
                writer.WriteLine($"\n================ SIMULATION {sim + 1} ================");

                var regionalQualifiers = RunRegionalSims(writer);

                List<Team> majorTeams = sim == 0
                    ? MajorSeeder.SeedMajorOne(
                        regionalQualifiers.WesternEurope,
                        regionalQualifiers.CentralEurope,
                        regionalQualifiers.Italy,
                        regionalQualifiers.EasternEurope,
                        regionalQualifiers.SouthAmerica,
                        regionalQualifiers.Americas,
                        regionalQualifiers.EastAsia,
                        regionalQualifiers.MiddleEast,
                        regionalQualifiers.Africa,
                        regionalQualifiers.Wildcard)
                    : MajorSeeder.SeedMajorFromPreviousResults(
                        previousMajorFinalOrder,
                        regionalQualifiers.WesternEurope,
                        regionalQualifiers.CentralEurope,
                        regionalQualifiers.Italy,
                        regionalQualifiers.EasternEurope,
                        regionalQualifiers.SouthAmerica,
                        regionalQualifiers.Americas,
                        regionalQualifiers.EastAsia,
                        regionalQualifiers.MiddleEast,
                        regionalQualifiers.Africa,
                        regionalQualifiers.Wildcard);

                PrintMajorSeeds(majorTeams, writer, sim + 1);

                if (sim == 0)
                {
                    previousMajorFinalOrder = RunSwissSingleElimMajor(majorTeams, writer, sim);
                    for (int i = 0; i < previousMajorFinalOrder.Count; i++)
                    {
                        previousMajorFinalOrder[i].majorFinishes[0] = i + 1;
                    }
                    majorWinners.Add(previousMajorFinalOrder[0]);

                    for (int i = 0; i < 4; i++)
                    {
                        Major1Top4.Add(previousMajorFinalOrder[i]);
                    }
                }
                else if (sim == 1)
                {
                    previousMajorFinalOrder = RunDoubleElimMajor(majorTeams, writer, sim);
                    for(int i = 0; i < previousMajorFinalOrder.Count; i++)
                    {
                        previousMajorFinalOrder[i].majorFinishes[1] = i + 1;
                    }
                    majorWinners.Add(previousMajorFinalOrder[0]);

                    for (int i = 0; i < 4; i++)
                    {
                        Major2Top4.Add(previousMajorFinalOrder[i]);
                    }
                }
                else
                {
                    previousMajorFinalOrder = RunGroupSingleElimMajor(majorTeams, writer, sim);
                    for (int i = 0; i < previousMajorFinalOrder.Count; i++)
                    {
                        previousMajorFinalOrder[i].majorFinishes[2] = i + 1;
                    }
                    majorWinners.Add(previousMajorFinalOrder[0]);

                    for (int i = 0; i < 4; i++)
                    {
                        Major3Top4.Add(previousMajorFinalOrder[i]);
                    }
                }

                PrintFinalMajorOrder(previousMajorFinalOrder, writer, sim + 1);

                for (int i = 0; i < previousMajorFinalOrder.Count; i++)
                {
                    previousMajorFinalOrder[i].PreviousMajorFinish = i + 1;
                    previousMajorFinalOrder[i].Seed = i + 1;
                    previousMajorFinalOrder[i].resetRecord();
                }

                lastMajorTeams = previousMajorFinalOrder;
        }

            var worldsTeams = GetWorldsTeams(writer);

            FinalsTournament finalsTournament = new FinalsTournament(worldsTeams);
            WorldsTop4 = finalsTournament.Run(writer);
            writer.Flush();

            return new SimulationSnapshot
            {
                SimulationNumber = simulationNumber,
                Major1Top4 = Major1Top4,
                Major2Top4 = Major2Top4,
                Major3Top4 = Major3Top4,
                WorldsTop4 = WorldsTop4,
                WorldsQualifyList = worldsTeams
            };
        }

        private RegionalQualifierSet RunRegionalSims(StreamWriter writer)
        {
            Regional_Sims sims = new Regional_Sims();

            var westernEuropeTeams = TeamFactory.GetWesternEuropeTeams();
            var centralEuropeTeams = TeamFactory.GetCentralEuropeTeams();
            var italyTeams = TeamFactory.GetItalyTeams();
            var easternEuropeTeams = TeamFactory.GetEasternEuropeTeams();
            var southAmericaTeams = TeamFactory.GetSouthAmericaTeams();
            var americasTeams = TeamFactory.GetAmericasTeams();
            var eastAsiaTeams = TeamFactory.GetEastAsiaTeams();
            var middleEastTeams = TeamFactory.GetMiddleEastTeams();
            var africaTeams = TeamFactory.GetAfricaTeams();
            var wildcardTeams = TeamFactory.GetWildcardTeams();

            var regionalResults = new List<RegionalResult>();

            void RunRegion(List<Team> teams)
            {
                var info = Regional_Sims.GetRegionInfo(teams);

                var qualifiers = sims.RunRegionThreeTimes(teams, writer, resetPoints: true);

                regionalResults.Add(new RegionalResult
                {
                    RegionName = info.RegionName,
                    MajorSpots = info.MajorSpots,
                    Teams = teams,
                    Qualifiers = qualifiers
                });
            }

            RunRegion(westernEuropeTeams);
            RunRegion(centralEuropeTeams);
            RunRegion(italyTeams);
            RunRegion(easternEuropeTeams);
            RunRegion(southAmericaTeams);
            RunRegion(americasTeams);
            RunRegion(eastAsiaTeams);
            RunRegion(middleEastTeams);
            RunRegion(africaTeams);
            RunRegion(wildcardTeams);

            writer.WriteLine("\n==================================================");
            writer.WriteLine("FINAL REGIONAL STANDINGS - ALL REGIONS");
            writer.WriteLine("==================================================");

            foreach (var result in regionalResults)
            {
                sims.PrintFinalRegionalStandings(
                    result.Teams,
                    result.RegionName,
                    result.MajorSpots,
                    writer
                );
            }

            return new RegionalQualifierSet
            {
                WesternEurope = regionalResults.First(r => r.RegionName == "Western Europe").Qualifiers,
                CentralEurope = regionalResults.First(r => r.RegionName == "Central Europe").Qualifiers,
                Italy = regionalResults.First(r => r.RegionName == "Italy").Qualifiers,
                EasternEurope = regionalResults.First(r => r.RegionName == "Eastern Europe").Qualifiers,
                SouthAmerica = regionalResults.First(r => r.RegionName == "South America").Qualifiers,
                Americas = regionalResults.First(r => r.RegionName == "Americas").Qualifiers,
                EastAsia = regionalResults.First(r => r.RegionName == "East Asia").Qualifiers,
                MiddleEast = regionalResults.First(r => r.RegionName == "Middle East").Qualifiers,
                Africa = regionalResults.First(r => r.RegionName == "Africa").Qualifiers,
                Wildcard = regionalResults.First(r => r.RegionName == "Wildcard").Qualifiers
            };
        }
    
        

        private List<Team> RunSwissSingleElimMajor(List<Team> majorTeams, StreamWriter writer, int majorNumber)
        {
            writer.WriteLine("\n==================================================");
            writer.WriteLine($"MAJOR {majorNumber + 1} - SWISS + SINGLE ELIM");
            writer.WriteLine("==================================================");

            SwissTournament swiss = new SwissTournament(majorTeams);
            var top16 = swiss.Run();
            swiss.DisplaySwissResults(writer);

            SingleElimination singleElimination = new SingleElimination(top16, reseedBeforeBracket: false);
            singleElimination.Run(writer);

            return GetFinalMajorOrder(singleElimination, swiss);
        }

        private List<Team> RunDoubleElimMajor(List<Team> majorTeams, StreamWriter writer, int majorNumber)
        {
            writer.WriteLine("\n==================================================");
            writer.WriteLine($"MAJOR {majorNumber + 1} - DOUBLE ELIMINATION");
            writer.WriteLine("==================================================");

            DoubleElim doubleElim = new DoubleElim(majorTeams, reseedBeforeBracket: false);
            doubleElim.Run(writer);

            return GetFinalMajorOrder(doubleElim, majorTeams);
        }

        private List<Team> RunGroupSingleElimMajor(List<Team> majorTeams, StreamWriter writer, int majorNumber)
        {
            writer.WriteLine("\n==================================================");
            writer.WriteLine($"MAJOR {majorNumber + 1} - GROUPS + SINGLE ELIM");
            writer.WriteLine("==================================================");

            ResetMajorEventStats(majorTeams);

            var groups32 = new Groups32(majorTeams);
            return groups32.RunAndFinish(writer, majorNumber);
        }

        private void ResetMajorEventStats(List<Team> teams)
        {
            foreach (var team in teams)
            {
                team.resetRecord();
                team.SwissOpponents.Clear();
            }
        }

        private List<Team> GetFinalMajorOrder(SingleElimination playoffs, SwissTournament swiss)
        {
            if (playoffs == null)
                throw new ArgumentNullException(nameof(playoffs));

            if (swiss == null)
                throw new ArgumentNullException(nameof(swiss));

            var finalOrder = new List<Team>();

            var playoffOrder = playoffs.GetOrderedFinish();
            finalOrder.AddRange(playoffOrder);

            var swissElims = swiss.EliminatedTeams
                .OrderByDescending(t => t.Wins)
                .ThenBy(t => t.Losses)
                .ThenByDescending(t => t.elo)
                .ToList();

            finalOrder.AddRange(swissElims);

            for (int i = 0; i < finalOrder.Count; i++)
                finalOrder[i].Seed = i + 1;

            return finalOrder;
        }

        private List<Team> GetFinalMajorOrder(DoubleElim doubleElim, List<Team> majorTeams)
        {
            if (doubleElim == null)
                throw new ArgumentNullException(nameof(doubleElim));

            if (majorTeams == null)
                throw new ArgumentNullException(nameof(majorTeams));

            var finalOrder = majorTeams
                .OrderBy(t => t.Seed)
                .ThenByDescending(t => t.elo)
                .ToList();

            for (int i = 0; i < finalOrder.Count; i++)
                finalOrder[i].Seed = i + 1;

            return finalOrder;
        }

        private void PrintMajorSeeds(List<Team> seeds, StreamWriter writer, int majorNumber)
        {
            writer.WriteLine("\n==================================================");
            writer.WriteLine($"MAJOR {majorNumber} SEEDS");
            writer.WriteLine("==================================================");

            for (int i = 0; i < seeds.Count; i++)
            {
                writer.WriteLine(
                    $"{i + 1,2}. {seeds[i].name,-35} [{seeds[i].RegionShort}] {seeds[i].RegionPoints,3}  Finishes:[{string.Join(", ", seeds[i].RegionalFinishes)}]"
                );
            }
        }

        private void PrintFinalMajorOrder(List<Team> finalOrder, StreamWriter writer, int majorNumber)
        {
            writer.WriteLine("\n==================================================");
            writer.WriteLine($"MAJOR {majorNumber} FINAL ORDER");
            writer.WriteLine("==================================================");

            for (int i = 0; i < finalOrder.Count; i++)
                writer.WriteLine(
                    $"{i + 1,2}. {finalOrder[i].name,-35} [{finalOrder[i].RegionShort}]"
                );
        }

        public List<Team> PrintGlobalStandings(List<Team> allTeams, StreamWriter writer)
        {
            if (allTeams == null)
                throw new ArgumentNullException(nameof(allTeams));

            if (writer == null)
                throw new ArgumentNullException(nameof(writer));

            var ordered = allTeams
                .OrderByDescending(t => t.TotalPoints)
                .ThenByDescending(t => t.elo)
                .Take(32)
                .ToList();

            var worldsTeams = allTeams
                .OrderByDescending(t => t.TotalPoints)
                .ThenByDescending(t => t.elo)
                .Take(16)
                .ToList();

            writer.WriteLine("\n==================================================");
            writer.WriteLine("GLOBAL STANDINGS (TOP 32 BY TOTAL POINTS)");
            writer.WriteLine("Top 16 qualify for WORLDS");
            writer.WriteLine("==================================================");

            for (int i = 0; i < ordered.Count; i++)
            {
                var team = ordered[i];
                string qualifier = i < 16 ? "  <-- WORLDS" : "";

                writer.WriteLine(
                    $"{i + 1,2}. {team.name,-25}  PTS:{team.TotalPoints,5}  Elo:{team.elo,4} Region{team.Region}{qualifier}");
            }

            writer.Flush();

            return worldsTeams;
        }

        public List<Team> GetWorldsTeams(StreamWriter writer)
        {
            if (writer == null)
                throw new ArgumentNullException(nameof(writer));

            var allTeams = TeamFactory.GetAllTeams();
            var worldsTeams = new List<Team>();
            var qualifiedNames = new HashSet<string>();

            var topSeeds = majorWinners
                .Take(3)
                .DistinctBy(t => t.name)
                .OrderBy(t => GetAverageMajorFinish(t))
                .ThenByDescending(t => t.TotalPoints)
                .ThenByDescending(t => t.elo)
                .ToList();
            
            foreach(var team in topSeeds)
            {
                worldsTeams.Add(team);
                qualifiedNames.Add(team.name);
            }

            int allocatedSpots = topSeeds.Count;
            int remainingSpots = 16 - allocatedSpots;
            // Step 2: fill last 6 at-large spots by TotalPoints
            var atLargeTeams = allTeams
                .Where(t => !qualifiedNames.Contains(t.name))
                .OrderBy(t => GetAverageMajorFinish(t))
                .ThenByDescending(t => t.TotalPoints)
                .ThenByDescending(t => t.elo)
                .Take(remainingSpots)
                .ToList();

            var allTeamPoints = allTeams
                .OrderBy(t => GetAverageMajorFinish(t))
                .ToList();

            foreach (var team in atLargeTeams)
            {
                if (qualifiedNames.Add(team.name))
                    worldsTeams.Add(team);
            }

            if (worldsTeams.Count != 16)
                throw new InvalidOperationException($"Expected 16 Worlds teams, got {worldsTeams.Count}.");

            // Step 3: seed by average major finish (lower is better)

            for (int i = 0; i < worldsTeams.Count; i++)
                worldsTeams[i].Seed = i + 1;

            writer.WriteLine("\n==================================================");
            writer.WriteLine("WORLDS QUALIFIERS + SEEDS");
            writer.WriteLine("Seeds: Major Winners -> Avg Major Finish -> TotalPoints -> Elo");
            writer.WriteLine("==================================================");

            for (int i = 0; i < worldsTeams.Count; i++)
            {
                var team = worldsTeams[i];
                double avgFinish = GetAverageMajorFinish(team);

                writer.WriteLine(
                    $"{team.Seed,2}. {team.name,-32} [{team.RegionShort}]  Majors:[{string.Join(", ", team.majorFinishes),-10}]  Avg:{avgFinish,5:F2}  PTS:{team.TotalPoints,3}  Elo:{team.elo,4}"
                );
            }

            writer.Flush();

            return worldsTeams;
        }

        private double GetAverageMajorFinish(Team team)
        {
            if (team == null)
                throw new ArgumentNullException(nameof(team));

            if (team.majorFinishes == null || team.majorFinishes.Count == 0)
                return double.MaxValue;

            return team.majorFinishes.Average();
        }
        

        private string NormalizeRegion(string region)
        {
            return region?.Replace("Region", "").Trim();
        }



        private class RegionalQualifierSet
        {
            public List<Team> WesternEurope { get; set; }
            public List<Team> CentralEurope { get; set; }
            public List<Team> Italy { get; set; }
            public List<Team> EasternEurope { get; set; }
            public List<Team> SouthAmerica { get; set; }
            public List<Team> Americas { get; set; }
            public List<Team> EastAsia { get; set; }
            public List<Team> MiddleEast { get; set; }
            public List<Team> Africa { get; set; }
            public List<Team> Wildcard { get; set; }
        }

        private class RegionalResult
        {
            public string RegionName { get; set; }
            public int MajorSpots { get; set; }
            public List<Team> Teams { get; set; }
            public List<Team> Qualifiers { get; set; }
        }
    }
}