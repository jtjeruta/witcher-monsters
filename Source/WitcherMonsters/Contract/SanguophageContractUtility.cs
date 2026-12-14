using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace WitcherMonsters
{
    public static class SanguophageContractUtility
    {
        public static Pawn GenerateHostileThreat(ContractSpawnEntry entry, PawnKindDef kind)
        {
            Faction faction = GetHostileSanguophageFaction();
            if (faction == null)
            {
                return null;
            }

            return PawnGenerator.GeneratePawn(
                new PawnGenerationRequest(
                    kind,
                    faction,
                    PawnGenerationContext.NonPlayer,
                    forceGenerateNewPawn: true,
                    forcedXenotype: entry.XenotypeDef));
        }

        private static Faction GetHostileSanguophageFaction()
        {
            FactionDef factionDef = DefDatabase<FactionDef>.GetNamedSilentFail("Sanguophages");
            if (factionDef == null)
            {
                return null;
            }

            Faction faction = Find.FactionManager.FirstFactionOfDef(factionDef);
            if (faction == null)
            {
                faction = FactionGenerator.NewGeneratedFaction(new FactionGeneratorParms(factionDef));
                Find.FactionManager.Add(faction);
            }

            if (Faction.OfPlayer != null && !faction.HostileTo(Faction.OfPlayer))
            {
                faction.SetRelationDirect(Faction.OfPlayer, FactionRelationKind.Hostile);
            }

            return faction;
        }

        public static void AssignAssaultLord(Map map, List<Pawn> pawns)
        {
            if (map == null || pawns == null || pawns.Count == 0)
            {
                return;
            }

            Faction faction = pawns[0].Faction;
            if (faction == null)
            {
                return;
            }

            LordMaker.MakeNewLord(
                faction,
                new LordJob_AssaultColony(
                    faction,
                    canKidnap: false,
                    canTimeoutOrFlee: false,
                    sappers: false,
                    useAvoidGridSmart: false,
                    canSteal: false),
                map,
                pawns);
        }
    }
}
