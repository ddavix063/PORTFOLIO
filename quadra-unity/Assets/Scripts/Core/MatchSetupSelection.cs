using UnityEngine;

namespace Quadra
{
    /// <summary>Stores pre-match choices while loading the arena scene.</summary>
    public static class MatchSetupSelection
    {
        public static TeamDefinition HomeTeam { get; private set; }
        public static TeamDefinition AwayTeam { get; private set; }
        public static FormationDefinition HomeFormation { get; private set; }
        public static FormationDefinition AwayFormation { get; private set; }
        public static void SetTeam(TeamSide side, TeamDefinition value) { if (!value) return; if (side == TeamSide.Home) HomeTeam = value; else AwayTeam = value; }
        public static void SetFormation(TeamSide side, FormationDefinition value) { if (!value) return; if (side == TeamSide.Home) HomeFormation = value; else AwayFormation = value; }
        public static TeamDefinition GetTeam(TeamSide side) => side == TeamSide.Home ? HomeTeam : AwayTeam;
        public static FormationDefinition GetFormation(TeamSide side) => side == TeamSide.Home ? HomeFormation : AwayFormation;
        public static void Clear() { HomeTeam = null; AwayTeam = null; HomeFormation = null; AwayFormation = null; }
    }
}