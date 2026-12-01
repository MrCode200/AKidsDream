using System.Threading.Tasks;
using Godot;
using TweenComp.Resources.Blueprint;

namespace AKidsDream.Abilities.Triggers;

[Tool]
[GlobalClass]
public partial class TimerTrigger : EffectTrigger
{
    [Export(PropertyHint.Range, "0,1000,0.1,or_greater")] public float TriggerAfterSeconds;
    
    public override async Task AwaitTrigger(AbilityContext ctx)
    {
        var timer = ctx.GameContext.GameManager
            .GetTree().CreateTimer(TriggerAfterSeconds);
        await ToSignal(timer, Timer.SignalName.Timeout);
    }
}