#nullable enable
using System;
using System.Linq;
using AKidsDream.Commands;
using AKidsDream.Utilities.Logging;
using Godot;
using Godot.Collections;
using AKidsDream.Utilities;
using AKidsDream.Managers.SaveSystems;
using AKidsDream.Managers.SaveSystems.Rehydration;
using Limbo.Console.Sharp;
using Serilog;

namespace AKidsDream.Util.Identifiers.Commands;

public partial class UnitCrudConsoleCommands : ConsoleCommandBase<UnitCrudConsoleCommands>
{
    private static readonly string[] ValidUnitNames =
        Global.UnitRegistry.GetAllKeys().Select(u => u.ToString()).ToArray();

    private GameContext _context = null!;

    public override void Init(GameContext context, ConsoleRegistrar registrar)
    {
        _context = context;

        registrar.RegisterCommand(new Callable(this, nameof(CreateUnit)),
            "unit create", "Creates a unit at a specified tile location");
        registrar.AddArgumentAutocompleteSource("unit create", 0,
            Callable.From(() => ValidUnitNames));
        registrar.AddArgumentAutocompleteSource("unit create", 1,
            Callable.From(() => _context.PlayerTeamRegistry
                .GetAllPlayers()
                .Select(p => p.PlayerId.Value)
                .ToArray())
        );
    }

    public override void Exit(ConsoleRegistrar registrar)
    {
        registrar.UnregisterCommand("unit create");
    }

    // -- Console Commands --

    private void CreateUnit(string unitKey, string playerId, int tileX, int tileY)
    {
        var ok = true;
        ok &= TryInt(playerId, "playerId", out var playerIdInt,
            allowedValues: [.. _context.PlayerTeamRegistry.GetAllPlayers().Select(p => p.PlayerId.Value)]);
        ok &= ValidateInt(tileX, min: 0, max: _context.Board.State.Width);
        ok &= ValidateInt(tileY, min: 0, max: _context.Board.State.Height);
        ok &= StringIn(unitKey, ValidUnitNames);

        if (!ok) return;

        var unitDefinition = Global.UnitRegistry.Get(unitKey);
        var unitStateData = new UnitStateData
        {
            UnitId = 0,
            OwnerId = playerIdInt,
            UnitKey = unitKey,
            TileLocation = new Vector2I(tileX, tileY),
            UnitStats = unitDefinition.DefaultStats
        };

        var createdUnits =
            UnitStateInitializer.InitializeUnits(
                _context.EntityLayer,
                [unitStateData],
                _context.PlayerTeamRegistry,
                _context.Board
            );

        if (createdUnits.Count > 0)
        {
            Log.Here().Info("Creating unit {UnitName}:{UnitId} at ({TileX}, {TileY}) for player {PlayerId}",
                unitKey, createdUnits[0].UnitId, tileX, tileY, playerIdInt);
            LimboConsole.Info(
                $"Created unit {unitKey} at tile ({tileX}, {tileY}) for player {playerIdInt}");
        }
        else
        {
            Log.Here().Err("Failed to create unit. CreatedUnits.Count == 0, unitStateData: {UnitStateData}",
                unitStateData);
            LimboConsole.Error("Failed to create unit");
        }
    }
}