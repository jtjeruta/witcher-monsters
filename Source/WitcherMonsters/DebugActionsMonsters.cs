using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace WitcherMonsters
{
    public static class DebugActionsMonsters
    {
        [DebugAction("Witcher Monsters", "Spawn Leshen (contract beast)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnLeshenAtMapEdge()
        {
            Map map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            IntVec3 cell = CellFinder.RandomEdgeCell(map);
            if (!cell.Standable(map))
            {
                cell = CellFinder.RandomClosewalkCellNear(cell, map, 8);
            }

            Pawn leshen = MonsterSpawnUtility.SpawnLeshen(cell, map);
            if (leshen != null)
            {
                Messages.Message(
                    "Spawned leshen (contract beast) at map edge.",
                    leshen,
                    MessageTypeDefOf.NeutralEvent,
                    historical: false);
            }
        }

        [DebugAction("Witcher Monsters", "Spawn Drowner pack", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnDrownerPack()
        {
            Map map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            IntVec3 cell = CellFinder.RandomEdgeCell(map);
            if (!cell.Standable(map))
            {
                cell = CellFinder.RandomClosewalkCellNear(cell, map, 8);
            }

            int count = Rand.RangeInclusive(2, 3);
            Pawn first = null;
            for (int i = 0; i < count; i++)
            {
                IntVec3 spawnCell = CellFinder.RandomClosewalkCellNear(cell, map, 6);
                Pawn drowner = PawnGenerator.GeneratePawn(
                    new PawnGenerationRequest(
                        WitcherMonstersDefOf.WitcherMonsters_Drowner,
                        Find.FactionManager.FirstFactionOfDef(FactionDef.Named("Entities")),
                        PawnGenerationContext.NonPlayer,
                        forceGenerateNewPawn: true));
                if (drowner == null)
                {
                    continue;
                }

                DrownerUtility.ApplyHostileState(drowner);
                GenSpawn.Spawn(drowner, spawnCell, map);
                first ??= drowner;
            }

            if (first != null)
            {
                Messages.Message(
                    "Spawned drowner pack at map edge.",
                    first,
                    MessageTypeDefOf.NeutralEvent,
                    historical: false);
            }
        }

        [DebugAction("Witcher Monsters", "Spawn contract quest", actionType = DebugActionType.ToolWorld, allowedGameStates = AllowedGameStates.PlayingOnWorld)]
        private static void SpawnContractQuest()
        {
            if (!TryPickSurfaceTile(out PlanetTile planetTile) || !planetTile.Valid)
            {
                Messages.Message("Click a world tile.", MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            int tileId = planetTile.tileId;
            foreach (WorldObject worldObject in Find.WorldObjects.AllWorldObjects)
            {
                if (worldObject == null)
                {
                    continue;
                }

                int occupiedId = worldObject.Tile;
                if (occupiedId == tileId)
                {
                    Messages.Message("That tile is already occupied.", MessageTypeDefOf.RejectInput, historical: false);
                    return;
                }
            }

            var options = new List<DebugMenuOption>();
            foreach (ContractEncounterDef encounter in ContractEncounterUtility.AllEncounters)
            {
                if (!ContractEncounterUtility.IsEncounterAvailable(encounter))
                {
                    continue;
                }

                ContractEncounterDef local = encounter;
                options.Add(new DebugMenuOption(local.label, DebugMenuOptionMode.Action, () => StartDebugContract(local, tileId)));
            }

            if (options.Count == 0)
            {
                Messages.Message("No contract encounters available.", MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            Find.WindowStack.Add(new Dialog_DebugOptionListLister(options));
        }

        private static void StartDebugContract(ContractEncounterDef encounter, int tileId)
        {
            ContractFlavorDef flavor = ContractEncounterUtility.PickFlavor(encounter);
            if (flavor == null)
            {
                Messages.Message("That encounter has no flavor text.", MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            ContractSceneType scene = ContractEncounterUtility.PickScene(flavor);
            ContractRewardType reward = ContractEncounterUtility.PickRewardType();
            var offer = new ContractOffer(encounter, flavor, scene, reward);
            Map map = Find.AnyPlayerHomeMap;
            Pawn acceptor = map?.mapPawns?.FreeColonists?.FirstOrDefault();
            Quest quest = ContractQuestUtility.StartContractHuntQuest(
                offer,
                origin: null,
                map: map,
                acceptImmediately: true,
                acceptor: acceptor,
                bypassResearch: true,
                forcedSiteTile: tileId);
            if (quest == null || quest.State != QuestState.Ongoing)
            {
                Messages.Message("Could not start contract.", MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            Messages.Message(
                "Started contract: " + encounter.label + ".",
                MessageTypeDefOf.NeutralEvent,
                historical: false);
        }

        private static bool TryPickSurfaceTile(out PlanetTile planetTile)
        {
            planetTile = PlanetTile.Invalid;
            Ray ray = Find.WorldCamera.ScreenPointToRay(UI.MousePositionOnUI * Prefs.UIScale);
            int worldLayerMask = WorldCameraManager.WorldLayerMask;
            PlanetLayer layerOld = PlanetLayer.Selected;
            PlanetLayer.Selected = Find.WorldGrid.FirstLayerOfDef(PlanetLayerDefOf.Surface);
            WorldTerrainColliderManager.EnsureRaycastCollidersUpdated();
            try
            {
                if (!Physics.Raycast(ray, out RaycastHit hitInfo, 1500f, worldLayerMask))
                {
                    return false;
                }

                foreach (WorldDrawLayerBase drawLayer in Find.World.renderer.AllVisibleDrawLayers)
                {
                    if (drawLayer is WorldDrawLayer { Raycastable: true } worldDrawLayer
                        && worldDrawLayer.TryGetTileFromRayHit(hitInfo, out PlanetTile id))
                    {
                        planetTile = id;
                        return planetTile.Valid;
                    }
                }
            }
            finally
            {
                PlanetLayer.Selected = layerOld;
            }

            return false;
        }
    }
}
