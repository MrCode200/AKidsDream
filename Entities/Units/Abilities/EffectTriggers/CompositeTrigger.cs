using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Godot.Collections;
using Addons.TweenComp.Resources.Blueprint;

namespace AKidsDream.Abilities.Triggers;

public enum AwaitMode
{
    Any,
    All
}

[Tool]
[GlobalClass]
public partial class CompositeTrigger : EffectTrigger
{
    [Export] public Array<EffectTrigger> Triggers = [];
    [Export] public AwaitMode AwaitMode;
    
    public override async Task AwaitTrigger(AbilityContext ctx, CancellationToken cancellationToken)
    {
        switch (AwaitMode)
        {
            case AwaitMode.Any:
                await Task.WhenAny(Triggers.Select(t => t.AwaitTrigger(ctx, cancellationToken)));
                break;
            case AwaitMode.All:
                await Task.WhenAll(Triggers.Select(t => t.AwaitTrigger(ctx, cancellationToken)));
                break;
        }
    }
}