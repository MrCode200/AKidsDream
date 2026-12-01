#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AKidsDream.Abilities.EffectActions;
using AKidsDream.Abilities.Triggers;
using AKidsDream.Utilities.Errors;
using AKidsDream.Utilities.Logging;
using AKidsDream.Utilities.Results;
using AKidsDream.Managers.SaveSystems;
using Godot;
using TweenComp.Resources.Blueprint;
using AKidsDream.Core.Managers.Audio;
using Godot.Collections;
using Serilog;

namespace AKidsDream.Abilities.Effects;

[GlobalClass]
[Tool]
public abstract partial class Effect : Resource
{
    [Export] public AccessFieldPattern? EffectPattern;
    [Export] public Global.AtlasCoordsSprite EffectAtlasCoords;
    
    // TODO:
    // make it single EffectAction with compositeEfectAction as option,
    // if you see that you use often only one or none per option
    [ExportGroup("Effect Actions")]
    [Export] public EffectAction[] PreTriggerActions = [];
    [Export] public EffectAction[] PreEffectActions = [];
    [Export] public EffectAction[] PostEffectActions = [];
    
    [ExportGroup("Trigger")]
    [Export] public EffectTrigger? EffectTrigger;
    // CHECK:
    // not clean to have local bool without use for external @BlockingManager which has nth to do with effect
    // how to solve
    [Export] public bool BlockOnTrigger = true;

    /// <summary>
    /// If false, <see cref="ApplyAsync"/> will get be called for each target tile separately.
    /// </summary>
    [ExportGroup("")] [Export] public bool RunSequential;

    private protected static readonly ILogger Log = GameLogger.For(typeof(Effect));

    public override void _ValidateProperty(Dictionary property)
    {
        var propertyName = property["name"].AsString();

        /*var show = true;
        switch (propertyName)
        {
            case nameof(DelaySecondsAudio):
                if (AudioType == SoundEffectType.UnassignedSound || 
                    AudioTrigger != ExecutionTrigger.TimerEnd) show = false;
                break;
        }
        
        if (!show)
        {
            property["usage"] = (int)PropertyUsageFlags.NoEditor;
            return;
        }*/
        
        var disable = propertyName switch
        {
            // nameof(AudioTrigger) => AudioType == SoundEffectType.UnassignedSound,
            _ => false
        };
        
        if (disable)
            property["usage"] = (int)(property["usage"].AsInt32() | (long)PropertyUsageFlags.ReadOnly);
    }

    // -- LOGIC --
    /// <summary>
    /// Checks if the number of Tiles the User selected is valid.
    /// If AllowDuplicateTiles is false, all Tiles must be unique.
    /// Calls <see cref="ApplyEffect"/> if the number of Tiles is valid.
    /// </summary>
    /// <param name="ctx">The context, containing unmodifiable classes</param>
    /// <param name="targetedTiles">The tiles the User selected in insertion order</param>
    /// <param name="payload">The payload, containing modifiable data</param>
    /// <param name="cancellationToken">Throws if cancellation is requested</param>
    /// <remarks>Note: The execution passed may be modified during execution.</remarks>
    /// <returns>Returns a <see cref="Result{EffectOutcome, EffectError}"/> indicating success or failure.</returns>
    public async Task<Result<EffectOutcome, EffectError>> ApplyAsync(
        AbilityContext ctx,
        List<Vector2I> targetedTiles,
        AbilityPayload payload, 
        CancellationToken cancellationToken = default
    )
    {
            if (!RunSequential)
            {
                payload.ProcessingTiles = targetedTiles;
                payload.AccumulatedTargets = targetedTiles;
                
                cancellationToken.ThrowIfCancellationRequested();
                
                return await ApplyEffectAsync(ctx, payload, cancellationToken);
            }

            var outcomes = new List<EffectOutcome>(targetedTiles.Count);

            payload.AccumulatedTargets = [];
            foreach (var tile in targetedTiles)
            {
                cancellationToken.ThrowIfCancellationRequested();

                payload.AccumulatedTargets.Add(tile);
                payload.ProcessingTiles = [tile];

                var effectResult = await ApplyEffectAsync(ctx, payload, cancellationToken);
                if (effectResult.IsFailure)
                    return effectResult;

                outcomes.Add(effectResult.Value);
            }
            
            cancellationToken.ThrowIfCancellationRequested();

            return Result.Ok<EffectOutcome, EffectError>(new CompositeOutcome
            {
                Outcomes = outcomes
            });
    }

    private async Task<Result<EffectOutcome, EffectError>> ApplyEffectAsync(
        AbilityContext ctx, 
        AbilityPayload payload, 
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        
        
        // Post-Process Action Executions
        Log.Here().Verbose("Executing PreTriggerActions {EffectName} for Ability {AbilityName}", ResourceName, ctx.Ability.Name);
        ExecuteActions(PreTriggerActions, ctx, payload, cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        // Trigger Logic (& UpdatePayload)
        if (EffectTrigger is not null)
        {
            EventBus.Instance.EmitSignal(EventBus.SignalName.EffectTriggerStart, ctx.CasterNode, ctx.Ability, this);

            try
            {
                Log.Here().Verbose("Awaiting Trigger {EffectName} for Ability {AbilityName}", ResourceName, ctx.Ability.Name);
                var waitTask = EffectTrigger.AwaitTrigger(ctx);
                UpdatePayload(ctx, payload);
                await waitTask;

                cancellationToken.ThrowIfCancellationRequested();
            }
            finally
            {
                EventBus.Instance.EmitSignal(EventBus.SignalName.EffectTriggerEnd, ctx.CasterNode, ctx.Ability, this);
            }
        }
        else
        {
            UpdatePayload(ctx, payload);
        }

        // Effect Application
        var affectedTiles = GetAffectedTiles(ctx, payload);
        
        // Pre-Apply Action Executions
        Log.Here().Verbose("Executing PreEffectActions {EffectName} for Ability {AbilityName}", ResourceName, ctx.Ability.Name);
        ExecuteActions(PreEffectActions, ctx, payload, cancellationToken);

        EventBus.Instance.EmitSignal(EventBus.SignalName.EffectApplyStart, ctx.CasterNode, ctx.Ability, this);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            Log.Here().Verbose("Applying Effect {EffectName} for Ability {AbilityName}", ResourceName, ctx.Ability.Name);
            var result = ApplyEffect(ctx, payload, affectedTiles);
            
            Log.Here().Verbose("Executing PostEffectActions {EffectName} for Ability {AbilityName}", ResourceName, ctx.Ability.Name);
            ExecuteActions(PostEffectActions, ctx, payload, cancellationToken);
            
            return result;
        }
        finally
        {
            EventBus.Instance.EmitSignal(EventBus.SignalName.EffectApplyEnd, ctx.CasterNode, ctx.Ability, this);
        }
    }

    private static void ExecuteActions(
        EffectAction[] actions, 
        AbilityContext ctx,
        AbilityPayload payload,
        CancellationToken cancellationToken)
    {
        foreach (var action in actions)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                action.ExecuteAsync(ctx, payload);
            }
            catch (Exception e)
            {
                Log.Here().Err(e, 
                    "While Executing Action {ActionName} for Ability {AbilityName}, exception occured", 
                    nameof(action), ctx.Ability.Name);
            }
        }

    }
    // -- UTILS --

    /// <summary>
    /// Returns the Tiles that will be affected by the effect.
    /// <param name="context">The context, containing unmodifiable classes</param>
    /// <param name="payload">The payload, containing modifiable data</param>
    /// <returns>An array of <see cref="Vector2I"/> which is the TileData.TileLocation</returns>
    /// </summary>
    protected virtual Vector2I[] GetAffectedTiles(
        AbilityContext context,
        AbilityPayload payload,
        bool useAccumulatedTiles = false
    )
    {
        var tiles = useAccumulatedTiles ? payload.AccumulatedTargets : payload.ProcessingTiles;
        if (EffectPattern != null)
            return tiles
                .SelectMany(tile => EffectPattern.GetTiles(
                    tile,
                    context.GameContext.Board,
                    context.PlayerCasterId,
                    context.GameContext.PlayerTeamRegistry
                ))
                .ToArray();

        Log.ForContext<Effect>().Here().Err("EffectPattern is null {EffectType}", GetType().Name);
        return [];
    }

    /// <summary>
    /// Returns the atlas coordinates and tiles that will be used to visualize the effect.
    /// <param name="context">The context, containing unmodifiable classes</param>
    /// <param name="payload">The payload, containing modifiable data</param>
    /// </summary>
    public virtual (Vector2I atlasCoord, Vector2I[] tiles) GetEffectVisualizationData(
        AbilityContext context,
        AbilityPayload payload,
        bool useAccumulatedTiles = false
    )
    {
        // TODO: Handle visualization of duplicate tiles
        var tiles = GetAffectedTiles(context, payload, useAccumulatedTiles);
        return (Global.AtlasCoordsSpriteVectors[EffectAtlasCoords], tiles);
    }

    public abstract Result<EffectOutcome, EffectError> ApplyEffect(AbilityContext context, AbilityPayload payload,
        Vector2I[] affectedTiles);

    public virtual void UpdatePayload(AbilityContext context, AbilityPayload payload) { }
}