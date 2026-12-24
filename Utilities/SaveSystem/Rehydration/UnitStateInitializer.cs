#nullable enable
using System.Diagnostics.CodeAnalysis;
using AKidsDream.Utilities.Logging;
using AKidsDream.Util.Identifiers;
using AKidsDream.GameBoard;
using AKidsDream.Utilities;
using Godot;
using Godot.Collections;
using Serilog;

namespace AKidsDream.Managers.SaveSystems.Rehydration;

/// <summary>
/// Sole responsibility: build live <see cref="Unit"/> scene instances from saved
/// <see cref="UnitStateData"/> and add them under the given parent node.
/// Ownership validation is delegated to <see cref="UnitOwnershipResolver"/>; scene
/// loading and instantiation live here.
/// </summary>
public static class UnitStateInitializer
{
    private static readonly ILogger Log = GameLogger.For(typeof(UnitStateInitializer));

    public static Array<Unit> InitializeUnits(
        Node parent,
        Array<UnitStateData> units,
        PlayerTeamRegistry playerTeamRegistry,
        Board board
    )
    {
        var initializedUnits = new Array<Unit>();

        if (units == null)
            return initializedUnits;
        
        foreach (var state in units)
        {
            if (TryCreateUnit(parent, state, playerTeamRegistry, board, out var unit))
                initializedUnits.Add(unit);
        }

        return initializedUnits;
    }

    private static bool TryCreateUnit(
        Node parent,
        UnitStateData state,
        PlayerTeamRegistry playerTeamRegistry,
        Board board,
        [NotNullWhen(true)] out Unit? unit)
    {
        unit = null;

        Log.Here()
            .Debug("Attempting to create unit '{UnitName}' at {TileLocation}",
                state.UnitKey, state.TileLocation);

        if (!UnitOwnershipResolver.TryResolve(state, playerTeamRegistry, out var ownership))
            return false;

        var unitKey = state.UnitKey;
        var unitScene = LoadUnitScene(unitKey);
        if (unitScene == null)
            return false;

        UnitId? unitId = state.UnitId >= 1 ? new UnitId(state.UnitId) : null;
        var newUnit = unitScene.Instantiate<Unit>();
        newUnit.UnitTypeName = unitKey;
        var unitDefinition = Global.UnitRegistry.Get(unitKey);

        newUnit.Init(
            ownership.Value.PlayerData,
            state.TileLocation,
            board,
            state.UnitStats,
            unitId,
            displayName: unitDefinition?.DisplayName
        );

        // Set position directly (rather than via movement) to skip the signal emission
        // that a normal Unit move would trigger during initial load.
        newUnit.Position = Board.TileToWorldPosition(state.TileLocation);

        parent.AddChild(newUnit);

        unit = newUnit;
        return true;
    }

    private static PackedScene? LoadUnitScene(string unitKey)
    {
        var unitScene = Global.UnitRegistry.Get(unitKey)?.Prefab;

        if (unitScene == null)
        {
            Log.Here().Warn("Failed to load unit scene at '{ScenePath}' for '{UnitName}'", unitKey, unitKey);
        }

        return unitScene;
    }
}