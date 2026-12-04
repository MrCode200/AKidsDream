#nullable enable
using System.Collections.Generic;
using Addons.TweenComp.Resources.Blueprint;
using AKidsDream.Utilities.Errors;
using AKidsDream.Utilities.Logging;
using AKidsDream.Utilities.TypeExtensions;
using AKidsDream.Utilities.Results;
using Godot;

namespace AKidsDream.Abilities.Effects;

[GlobalClass]
[Tool]
public partial class DamageEffect : Effect
{
    [Export] public int Amount = 1;
    [Export] public bool RecursiveSearchForHealthComponent = false;

    public override Result<EffectOutcome, EffectError> ApplyEffect(
        AbilityContext context,
        AbilityPayload payload,
        Vector2I[] affectedTiles)
    {
        List<EffectOutcome> outcomes = [];

        foreach (var tile in affectedTiles)
        {
            if (!context.GameContext.Board.TryGetUnitAt(tile, out var target)) continue;

            if (!target.TryGetNodeByType<HealthComponent>(out var healthComp, 
                    recursive: RecursiveSearchForHealthComponent))
            {
                Log.Here().Warn("HealthComponent Not Found for {target}; recursive search: {recursive}", 
                    target, RecursiveSearchForHealthComponent);
                continue;
            };
            
            healthComp.Damage(Amount);
            outcomes.Add(new DamageOutcome
            {
                Target = target,
                Tile = tile,
                Amount = Amount
            });
        }

        if (outcomes.Count == 0)
            return Result.Ok<EffectOutcome, EffectError>(CompositeOutcome.Empty);

        return outcomes.Count == 1
            ? Result.Ok<EffectOutcome, EffectError>(outcomes[0])
            : Result.Ok<EffectOutcome, EffectError>(new CompositeOutcome { Outcomes = outcomes });
    }
}
