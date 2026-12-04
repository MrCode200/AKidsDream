#nullable enable
using System;
using System.Collections.Generic;
using AKidsDream.Utilities;
using Addons.TweenComp.Resources.Blueprint;
using AKidsDream.Utilities.Errors;
using AKidsDream.Utilities.Results;
using Godot;

namespace AKidsDream.Abilities.Effects;

[GlobalClass]
[Tool]
public partial class SummonUnitEffect : Effect
{
    [Export] public required PackedScene SummonedUnit;
    [Export] public UnitStatsData? SummonedUnitStats;

    public override Result<EffectOutcome, EffectError> ApplyEffect(
        AbilityContext context,
        AbilityPayload payload,
        Vector2I[] affectedTiles)
    {
        if (SummonedUnit == null)
            throw new InvalidOperationException("SummonUnitEffect.SummonedUnit is not set. This is a configuration error.");
        
        var outcomes = new List<EffectOutcome>();
        foreach (var tile in affectedTiles)
        {
            if (!context.GameContext.PlayerTeamRegistry.TryGetPlayer(context.Caster.OwnerId, out var playerData))
            {
                throw new InvalidOperationException($"PlayerData for owner ID {context.Caster.OwnerId} not found.");
            }

            var summoned = SummonedUnit.Instantiate<Unit>();
            summoned.Init(
                playerData,
                tile,
                context.GameContext.Board,               
                SummonedUnitStats
            );
            context.GameContext.EntityLayer.AddChild(summoned);

            outcomes.Add(new SummonOutcome
            {
                Summoned = summoned,
                Tile = tile
            });
        }

        return outcomes.Count == 1
            ? Result.Ok<EffectOutcome, EffectError>(outcomes[0])
            : Result.Ok<EffectOutcome, EffectError>(new CompositeOutcome
            {
                Outcomes = outcomes
            });
    }
}