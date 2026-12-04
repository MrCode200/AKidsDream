#nullable enable
using System;
using System.Collections.Generic;
using AKidsDream.Utilities;
using Addons.TweenComp.Resources.Blueprint;
using AKidsDream.Utilities.Errors;
using AKidsDream.Utilities.Logging;
using AKidsDream.Utilities.Results;
using AKidsDream.Core.Managers.Audio;
using Godot;
using Serilog;

namespace AKidsDream.Commands;

public abstract class BaseAbilityTargetCommand(Vector2I targetedTile, AbilityContext ctx, AbilityPayload payload)
    : IGameCommand
{
    private static readonly ILogger Log = GameLogger.For<BaseAbilityTargetCommand>();

    protected readonly Vector2I TargetedTile = targetedTile;
    protected readonly AbilityContext Ctx = ctx;
    protected readonly AbilityPayload Payload = payload;

    public Result<GameError> Execute(GameContext context)
    {
        if (ctx.AbilityComp is null)
            throw new InvalidOperationException($"The Context carries no AbilityComponent. Caster type: {Ctx.Caster.GetType().Name}");

        if (!ctx.AbilityComp.Abilities.TryGetValue(Ctx.Ability.Name, out var ability))
            return Result<GameError>.Fail(new AbilityError.AbilityNotFound(ctx.Caster.CasterId, Ctx.Ability.Name));

        var preconditionsResult = ValidatePreconditions();
        if (preconditionsResult.IsFailure)
            return preconditionsResult;

        var modifiedTargets = GetModifiedTargets();

        var validationResult = ctx.AbilityComp.ValidateCast(
            Ctx.Ability.Name,
            Ctx,
            modifiedTargets,
            skipCostCheck: true);

        if (validationResult.IsFailure)
        {
            return Result<GameError>.Fail(validationResult.Error);
        }

        var resimulatedPayload = validationResult.Value;
        Payload.SetValuesTo(resimulatedPayload);

        // Visualization
        context.AbilityVisualizer.ShowEffectVisualization(Ctx, resimulatedPayload, ability.Effects);
        context.AbilityVisualizer.ShowReachVisualization(Ctx, resimulatedPayload, ability);
        if (resimulatedPayload.AccumulatedTargets.Count <= 1)
            context.AbilityVisualizer.ClearNumberedTilemap();
        else
            context.AbilityVisualizer.ShowNumberedTilemap(resimulatedPayload.AccumulatedTargets);
        
        // Audio
        if (AudioManager.Instance.SoundEffectTypeMap.TryGetValue(SoundEffectType.TileSelected, out var soundEffect))
            AudioManager.Instance.PlayAudio(
                SoundEffectType.TileSelected,
                pitch: soundEffect.PitchScale + Mathf.Min(0.16f * resimulatedPayload.AccumulatedTargets.Count, 1.4f)
            );
        
        Log.ForContext("CasterIdTag", ctx.Caster.CasterId)
            .ForContext("CasterNameTag", ctx.Caster.CasterName)
            .ForContext("AbilityName", Ctx.Ability.Name)
            .Here().Info(
            "{Action} target {TargetTile}",
            GetActionName(),
            TargetedTile);

        return Result<GameError>.Ok();
    }

    protected virtual Result<GameError> ValidatePreconditions() => Result<GameError>.Ok();
    protected abstract List<Vector2I> GetModifiedTargets();
    protected abstract string GetActionName();
}
