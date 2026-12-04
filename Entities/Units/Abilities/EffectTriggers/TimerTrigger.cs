using System.Threading;
using System.Threading.Tasks;
using AKidsDream.Utilities.TypeExtensions;
using Godot;
using Addons.TweenComp.Resources.Blueprint;
using Timer = Godot.Timer;

namespace AKidsDream.Abilities.Triggers;

[Tool]
[GlobalClass]
public partial class TimerTrigger : EffectTrigger
{
    [Export(PropertyHint.Range, "0,1000,0.1,or_greater")] public float TriggerAfterSeconds;
    
    public override async Task AwaitTrigger(AbilityContext ctx, CancellationToken cancellationToken)
    {
        var timer = ctx.GameContext.GameManager
            .GetTree().CreateTimer(TriggerAfterSeconds);
        
        // Delays return to other awaits 1 Frame delayed, thus allows cleanup (here timer.Free).
        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        
        void OnTimeout() => tcs.TrySetResult(true);
        timer.Timeout += OnTimeout;

        try
        {
            await tcs.Task.WaitAsync(cancellationToken);
        }
        finally
        {
            timer.Timeout -= OnTimeout;
            timer.Free();
        }
    }
}