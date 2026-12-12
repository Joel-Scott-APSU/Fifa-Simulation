using Fifa_Simulation.Teams;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Fifa_Simulation.Tournaments
{
    public static class MajorSeeder
    {
        public static List<Team> SeedMajorOne(
            List<Team> westernEurope,
            List<Team> centralEurope,
            List<Team> italy,
            List<Team> easternEurope,
            List<Team> southAmerica,
            List<Team> americas,
            List<Team> RestOfWorld,
            List<Team> MiddleEastAndAfrica)
        {
            if (westernEurope == null) throw new ArgumentNullException(nameof(westernEurope));
            if (centralEurope == null) throw new ArgumentNullException(nameof(centralEurope));
            if (italy == null) throw new ArgumentNullException(nameof(italy));
            if (easternEurope == null) throw new ArgumentNullException(nameof(easternEurope));
            if (southAmerica == null) throw new ArgumentNullException(nameof(southAmerica));
            if (americas == null) throw new ArgumentNullException(nameof(americas));
            if (RestOfWorld == null) throw new ArgumentNullException(nameof(RestOfWorld));
            if (MiddleEastAndAfrica == null) throw new ArgumentNullException(nameof(MiddleEastAndAfrica));

            if (westernEurope.Count < 12) throw new ArgumentException("Western Europe must have at least 12 qualified teams.");
            if (centralEurope.Count < 4) throw new ArgumentException("Central Europe must have at least 4 qualified teams.");
            if (italy.Count < 4) throw new ArgumentException("Italy must have at least 4 qualified teams.");
            if (easternEurope.Count < 2) throw new ArgumentException("Eastern Europe must have at least 2 qualified teams.");
            if (southAmerica.Count < 4) throw new ArgumentException("South America must have at least 4 qualified teams.");
            if (americas.Count < 3) throw new ArgumentException("Americas must have at least 3 qualified teams.");
            if (RestOfWorld.Count < 2) throw new ArgumentException("Rest of World must have at least 2 qualified teams.");
            if (MiddleEastAndAfrica.Count < 1) throw new ArgumentException("Middle East and Africa must have at least 1 qualified team.");

            var seeds = new List<Team>
            {
                // Pot 1 (Seeds 1–8)
                westernEurope[0],
                italy[0],
                southAmerica[0],
                westernEurope[1],
                americas[0],
                westernEurope[2],
                italy[1],
                southAmerica[1],

                // Pot 2 (Seeds 9–16)
                westernEurope[3],
                centralEurope[0],
                easternEurope[0],
                americas[1],
                italy[2],
                southAmerica[2],
                westernEurope[4],
                RestOfWorld[0],

                // Pot 3 (Seeds 17–24)
                westernEurope[5],
                italy[3],
                southAmerica[3],
                centralEurope[1],
                westernEurope[6],
                americas[2],
                westernEurope[7],
                easternEurope[1],

                // Pot 4 (Seeds 25–32)
                westernEurope[8],
                centralEurope[2],
                westernEurope[9],
                RestOfWorld[1],
                westernEurope[10],
                MiddleEastAndAfrica[0],
                westernEurope[11],
                centralEurope[3]
            };



            for (int i = 0; i < seeds.Count; i++)
                seeds[i].Seed = i + 1;

            return seeds;
        }

        public static List<Team> SeedMajorFromPreviousResults(
            List<Team> previousMajorFinalOrder,
            List<Team> westernEurope,
            List<Team> centralEurope,
            List<Team> italy,
            List<Team> easternEurope,
            List<Team> southAmerica,
            List<Team> americas,
            List<Team> RestOfWorld,
            List<Team> MiddleEastAndAfrica)

        {
            if (previousMajorFinalOrder == null) throw new ArgumentNullException(nameof(previousMajorFinalOrder));
            if (previousMajorFinalOrder.Count != 32)
                throw new ArgumentException("Previous major final order must contain exactly 32 teams.", nameof(previousMajorFinalOrder));

            var qualifiersByRegion = new Dictionary<string, List<Team>>(StringComparer.OrdinalIgnoreCase)
            {
                ["Western Europe"] = westernEurope ?? throw new ArgumentNullException(nameof(westernEurope)),
                ["Central Europe"] = centralEurope ?? throw new ArgumentNullException(nameof(centralEurope)),
                ["Italy"] = italy ?? throw new ArgumentNullException(nameof(italy)),
                ["Eastern Europe"] = easternEurope ?? throw new ArgumentNullException(nameof(easternEurope)),
                ["South America"] = southAmerica ?? throw new ArgumentNullException(nameof(southAmerica)),
                ["Americas"] = americas ?? throw new ArgumentNullException(nameof(americas)),
                ["Rest Of World"] = RestOfWorld ?? throw new ArgumentNullException(nameof(RestOfWorld)),
                ["Middle East And Africa"] = MiddleEastAndAfrica ?? throw new ArgumentNullException(nameof(MiddleEastAndAfrica))
            };

            var regionUsage = qualifiersByRegion.Keys.ToDictionary(k => k, _ => 0, StringComparer.OrdinalIgnoreCase);
            var seeded = new List<Team>(32);

            foreach (var priorTeam in previousMajorFinalOrder)
            {
                if (string.IsNullOrWhiteSpace(priorTeam.Region))
                    throw new ArgumentException($"Team {priorTeam.name} is missing Region data in previous major results.");

                if (!qualifiersByRegion.TryGetValue(priorTeam.Region, out var regionList))
                    throw new ArgumentException($"Unknown region in previous major results: {priorTeam.Region}");

                int index = regionUsage[priorTeam.Region];

                if (index >= regionList.Count)
                    throw new ArgumentException(
                        $"Region {priorTeam.Region} does not have enough current qualifiers to fill the slots earned from the previous major.");

                var nextTeam = regionList[index];
                seeded.Add(nextTeam);
                regionUsage[priorTeam.Region]++;
            }

            for (int i = 0; i < seeded.Count; i++)
                seeded[i].Seed = i + 1;

            return seeded;
        }
    }
}