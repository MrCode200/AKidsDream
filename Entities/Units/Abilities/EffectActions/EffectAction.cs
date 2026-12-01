using Godot;
using TweenComp.Resources.Blueprint;

namespace AKidsDream.Abilities.EffectActions;

[GlobalClass]
[Tool]
public abstract partial class EffectAction : Resource
{
    public abstract void ExecuteAsync(AbilityContext ctx, AbilityPayload payload);
}