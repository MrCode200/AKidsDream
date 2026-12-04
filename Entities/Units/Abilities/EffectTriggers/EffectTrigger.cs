using System.Threading;
using System.Threading.Tasks;
using AKidsDream.Abilities.Effects;
using AKidsDream.Commands;
using Godot;
using Addons.TweenComp.Resources.Blueprint;

namespace AKidsDream.Abilities.Triggers;

[GlobalClass]
[Tool]
public abstract partial class EffectTrigger : Resource
{
    public abstract Task AwaitTrigger(AbilityContext ctx, CancellationToken cancellationToken);
}