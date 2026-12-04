using AKidsDream.Abilities.Effects;
using AKidsDream.Utilities.Logging;
using Godot;
using Serilog;
using Addons.TweenComp.Resources.Blueprint;

namespace AKidsDream.Abilities.EffectActions;

[GlobalClass]
[Tool]
public abstract partial class EffectAction : Resource
{
    protected static readonly ILogger Log = GameLogger.For(typeof(Effect));
    [Export] public bool Disable;
    
    public void Execute(AbilityContext ctx, AbilityPayload payload, Effect effect)
    {
        if (Disable) return;
        ApplyAction(ctx, payload, effect);
    }

    protected abstract void ApplyAction(AbilityContext ctx, AbilityPayload payload, Effect effect);
}