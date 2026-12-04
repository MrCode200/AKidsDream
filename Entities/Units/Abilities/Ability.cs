#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AKidsDream.Abilities.CostModifiers;
using AKidsDream.Abilities.Effects;
using Addons.TweenComp.Resources.Blueprint;
using AKidsDream.Utilities.Errors;
using AKidsDream.Utilities.Logging;
using AKidsDream.Utilities.Results;
using AKidsDream.Core.Managers.Audio;
using AKidsDream.Managers.SaveSystems;
using Godot;
using Serilog;

namespace AKidsDream.Abilities;

[GlobalClass]
[Tool]
public partial class Ability : Resource
{
    [Export] public Texture2D? Icon;
    [Export] public StringName Name = "AbilityName";
    [Export] public StringName? Description;

    [ExportGroup("Reach & Effects")]
    /// <summary>
    /// The pattern that determines which tiles an ability can select.
    /// </summary>
    [Export] public required AccessFieldPattern? ReachPattern;
    [Export] public Global.AtlasCoordsSprite ReachAtlasCoords = Global.AtlasCoordsSprite.TransparentTile;

    /// <summary>
    /// Contains the effects to apply to the selected tiles in insertion order.
    /// </summary>
    [Export] public Effect[] Effects = [];

    [ExportGroup("Cost Settings")]
    [Export] public int BaseCost = 1;
    [Export] public CostModifier? CostMod;
    /// <summary>
    /// From which Pool the cost should be reduced.
    /// </summary>
    [Export] public required StringName PoolName;
    
    /// <summary>
    /// The minimum number of Tiles the User needs to select.
    /// </summary>
    [ExportGroup("Ability Targets")]
    private int _minTargets = 1;
    
    [Export]
    public int MinTargets
    {
        get => _minTargets;
        set
        {
            // Clamp value to be at most MaxTargets
            _minTargets = value;
            if (_minTargets > MaxTargets)
                MaxTargets = _minTargets;
        }
    }

    /// <summary>
    /// The maximum number of Tiles the User needs to select.
    /// </summary>
    private int _maxTargets = 1;

    [Export]
    public int MaxTargets
    {
        get => _maxTargets;
        set
        {
            // Clamp value to be at least MinTargets
            _maxTargets = value;
            if (_maxTargets < MinTargets)
                MinTargets = _maxTargets;
        }
    }

    /// <summary>
    /// Whether the User can select the same Tile multiple times.
    /// </summary>
    private int _maxDuplicateTargets = 1;

    [Export]
    public int MaxDuplicateTargets
    {
        get => _maxDuplicateTargets;
        set
        {
            if (value < 1) value = 1;
            _maxDuplicateTargets = value;
        }
    }

    private protected static readonly ILogger Log = GameLogger.For(typeof(Effect));
    
    [Signal]
    public delegate void AbilityCastEventHandler(Ability ability);

    [Signal]
    public delegate void AbilityCastingStartedEventHandler(Ability ability);
    
    // -- LOGIC --
    /// <summary>
    /// Updates the payload by calling all effects' UpdatePayload in insertion order.
    /// This allows effects to modify the payload (origin, counters, flags, etc.) in sequence.
    /// </summary>
    /// <param name="context">The context, containing unmodifiable classes</param>
    /// <param name="payload">The payload, containing modifiable data</param>
    public void UpdatePayload(AbilityContext context, AbilityPayload payload)
    {
        foreach (var effect in Effects)
        {
            effect.UpdatePayload(context, payload);
        }
    }

    /// <summary>
    /// Casts the ability by executing all effects in insertion order.
    /// </summary>
    /// <param name="context">The context, containing unmodifiable classes</param>
    /// <param name="targetedTiles">The tiles the User selected in insertion order</param>
    /// <param name="state">The state of the ability (Counters etc.)</param>
    /// <param name="cancellationToken">A token passed to cancel this async operation</param>
    /// <returns>Returns a Result containing the composite outcome and payload, or CastError.</returns>
    public async Task<Result<(CompositeOutcome Outcomes, AbilityPayload Payload), GameError>> CastAsync(
        AbilityContext context,
        List<Vector2I> targetedTiles,
        AbilityState? state, 
        CancellationToken cancellationToken = default
    )
    {
        Result<(CompositeOutcome, AbilityPayload), GameError> Fail(GameError e) =>
            Result<(CompositeOutcome, AbilityPayload), GameError>.Fail(e);
        
        state ??= new AbilityState();
        var payload = new AbilityPayload
        {
            CurrentOrigin = context.Caster.OriginTile,
            State = state
        };

        var outcomes = new List<EffectOutcome>(Effects.Length);
        
        EmitSignal(SignalName.AbilityCastingStarted, this);
        
        Log.Here().Verbose("Ability Cast Started for Ability {AbilityName}", Name);
        try
        {
            foreach (var effect in Effects)
            {
                var effectResult = await effect.ApplyAsync(context, targetedTiles, payload, cancellationToken);
                if (effectResult.IsFailure)
                    return Fail(effectResult.Error);

                outcomes.Add(effectResult.Value);
            }

            var compositeOutcome = new CompositeOutcome(outcomes);
            EmitSignal(SignalName.AbilityCast, this);
            return Result.Ok<(CompositeOutcome, AbilityPayload), GameError>((compositeOutcome, payload));
        }
        catch (OperationCanceledException)
        {
            Log.Here().Info("Ability Cast Cancelled for Ability {AbilityName}", Name);
            return Fail(new AbilityError.AbilityCastCancelled(
                context.Caster.CasterId, Name, new CompositeOutcome(outcomes), payload));
        }
    }

    // -- UTIL METHODS --

    public (Vector2I atlasCoord, Vector2I[] tiles) GetReachVisualizationData(
        AbilityContext context,
        AbilityPayload payload)
    {
        if (ReachPattern is null)
            return (Global.AtlasCoordsSpriteVectors[Global.AtlasCoordsSprite.TransparentTile],
                []);

        var tiles = new List<Vector2I>();
        var allReachTiles = new[] { payload.CurrentOrigin };

        foreach (var t in allReachTiles)
        {
            tiles.AddRange(ReachPattern.GetTiles(
                t,
                context.GameContext.Board,
                context.PlayerCasterId,
                context.GameContext.PlayerTeamRegistry) ?? []);
        }

        return (Global.AtlasCoordsSpriteVectors[ReachAtlasCoords], tiles.Distinct().ToArray());
    }

    public int GetCost(AbilityContext context, AbilityPayload payload)
    {
        return CostMod?.GetCost(BaseCost, context, payload) ?? BaseCost;
    }

    public bool CanReplenishPool()
    {
        if (CostMod == null) return BaseCost < 0;
        return CostMod?.CanReplenishPool() ?? false;
    }

    // -- VALIDATION --

    /// <summary>
    /// Checks if the number of Tiles the User selected is valid.
    /// Checks that no duplicate tile counted exceeds <see cref="MaxDuplicateTargets"/>.
    /// </summary>
    /// <param name="targetTiles">The Tiles the User selected.</param>
    public bool ValidateTargetCount(List<Vector2I> targetTiles)
    {
        var count = targetTiles.Count;
        if (count < MinTargets || count > MaxTargets)
            return false;

        return true;
    }

    public bool ValidateTargetDuplicates(List<Vector2I> targetTiles)
    {
        var duplicates = targetTiles.GroupBy(t => t)
            .Select(g => new { Value = g.Key, Count = g.Count() })
            .ToArray();

        foreach (var duplicate in duplicates)
        {
            if (duplicate.Count > _maxDuplicateTargets)
                return false;
        }

        return true;
    }

    public bool CanAfford(int balance, AbilityContext context, AbilityPayload payload)
    {
        return GetCost(context, payload) <= balance;
    }

    /// <summary>
    /// Checks if a single tile is within reach from the specified origin.
    /// Returns true if ReachPattern is null.
    /// </summary>
    public bool IsTileInReach(
        AbilityContext context,
        Vector2I tile,
        Vector2I? origin
    )
    {
        return AllTilesInReach(context, [tile], origin);
    }

    /// <summary>
    /// Checks if all specified tiles are within reach from the specified origin.
    /// Returns true if ReachPattern is null.
    /// </summary>
    public bool AllTilesInReach(
        AbilityContext context,
        IEnumerable<Vector2I> tiles,
        Vector2I? origin
    )
    {
        if (ReachPattern is null) return true;

        var validTiles = ReachPattern.GetTiles(
            origin,
            context.GameContext.Board,
            context.PlayerCasterId,
            context.GameContext.PlayerTeamRegistry
        );
        return tiles.All(validTiles.Contains);
    }

    /// <summary>
    /// Updates the payload for a single batch effect: all targeted tiles are
    /// processed together in one call, matching EffectData.Execute's non-sequential branch.
    /// </summary>
    public static void UpdatePayloadBatch(
        Effect effect,
        AbilityContext context,
        List<Vector2I> targetedTiles,
        AbilityPayload payload)
    {
        payload.ProcessingTiles = targetedTiles;
        payload.AccumulatedTargets = targetedTiles;
        effect.UpdatePayload(context, payload);
    }

    /// <summary>
    /// Updates the payload sequentially tile by tile for a sequential effect,
    /// checking reach for each tile if requested.
    /// </summary>
    public Result<AbilityError> TryUpdatePayloadSequential(
        Effect effect,
        AbilityContext context,
        List<Vector2I> targetedTiles,
        AbilityPayload payload
    )
    {
        payload.AccumulatedTargets = [];

        foreach (var tile in targetedTiles)
        {
            if (!IsTileInReach(context, tile, payload.CurrentOrigin))
            {
                return Result.Fail<AbilityError>(new AbilityError.TargetOutOfRange(
                    context.Caster.CasterId, context.Ability.Name, tile, payload.CurrentOrigin));
            }

            payload.AccumulatedTargets.Add(tile);
            payload.ProcessingTiles = [tile];
            effect.UpdatePayload(context, payload);
        }

        return Result.Ok<AbilityError>();
    }

    /// <summary>
    /// Main validation dispatcher for the ability. Validates target count and reachability,
    /// and simulates each effect's payload update (sequential or batch) in insertion order.
    /// Does not check pool costs or affordability unless balance is provided.
    /// </summary>
    public Result<AbilityPayload, AbilityError> ValidateCast(
        AbilityContext context,
        List<Vector2I> targetedTiles,
        int? balance = null,
        AbilityState? state = null)
    {
        if (!ValidateTargetCount(targetedTiles))
            return Result.Fail<AbilityPayload, AbilityError>(new AbilityError.InvalidTargetCount(
                context.Caster.CasterId, context.Ability.Name, MinTargets, MaxTargets, targetedTiles.Count));

        if (!ValidateTargetDuplicates(targetedTiles))
            return Result.Fail<AbilityPayload, AbilityError>(new AbilityError.MaxDuplicateTargetsExceeded(
                context.Caster.CasterId, context.Ability.Name, targetedTiles[0], _maxDuplicateTargets,
                targetedTiles.Count));

        var abilityState = state?.Copy() ?? new AbilityState();

        var payload = new AbilityPayload
        {
            CurrentOrigin = context.Caster.OriginTile,
            ProcessingTiles = targetedTiles,
            AccumulatedTargets = targetedTiles,
            State = abilityState
        };

        foreach (var effect in Effects)
        {
            if (effect.RunSequential)
            {
                var seqResult = TryUpdatePayloadSequential(effect, context, targetedTiles, payload);
                if (seqResult.IsFailure)
                    return Result.Fail<AbilityPayload, AbilityError>(seqResult.Error);
            }
            else
            {
                if (targetedTiles.Count > 0 && !AllTilesInReach(context, targetedTiles, payload.CurrentOrigin))
                {
                    var invalidTile =
                        targetedTiles.FirstOrDefault(t => !IsTileInReach(context, t, payload.CurrentOrigin));
                    return Result.Fail<AbilityPayload, AbilityError>(new AbilityError.TargetOutOfRange(
                        context.Caster.CasterId, context.Ability.Name, invalidTile, payload.CurrentOrigin));
                }

                UpdatePayloadBatch(effect, context, targetedTiles, payload);
            }
        }

        if (balance != null && !CanAfford(balance.Value, context, payload))
        {
            var cost = GetCost(context, payload);
            return Result.Fail<AbilityPayload, AbilityError>(new AbilityError.CannotAfford(
                context.Caster.CasterId, context.Ability.Name, PoolName.ToString(), cost, balance.Value));
        }

        return Result.Ok<AbilityPayload, AbilityError>(payload);
    }
}