#nullable enable
using System.Threading.Tasks;
using AKidsDream.Abilities;
using AKidsDream.Utilities;
using Addons.TweenComp.Resources.Blueprint;
using AKidsDream.Utilities.Errors;
using AKidsDream.Utilities.Logging;
using AKidsDream.Utilities.Results;
using Godot;
using Serilog;

namespace AKidsDream.Commands;

public class CastAbilityBaseCommand(
    IAbilityCaster caster,
    StringName abilityName,
    AbilityContext abilityContext,
    AbilityPayload payload
) : IAsyncGameBaseCommand
{
    private static readonly ILogger Log = GameLogger.For<CastAbilityBaseCommand>();

    public async Task<Result<GameError>> ExecuteAsync(GameContext context)
    {
        if (abilityContext.AbilityComp is null)
            return Result<GameError>.Fail(new NodeNotFoundError(nameof(AbilityComponent)));
        
        var castResult = await abilityContext.AbilityComp.CastAsync(abilityName, abilityContext, payload.AccumulatedTargets);

        if (castResult.IsFailure)
            return castResult.DropValue();

        context.AbilityVisualizer.ClearTilemaps();

        Log.ForContext("UnitIdTag", caster.CasterId)
            .ForContext("UnitNameTag", caster.CasterName)
            .ForContext("AbilityNameTag", abilityName)
            .Here().Info(
            "Casted ability at {TargetCount} target(s)",
            payload.ProcessingTiles.Count);

        return Result<GameError>.Ok();
    }
}