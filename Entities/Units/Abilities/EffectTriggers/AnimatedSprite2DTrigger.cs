#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Addons.TweenComp.Resources.Blueprint;

namespace AKidsDream.Abilities.Triggers;

public enum AnimationTimingMode
{
    CastOnFrame,
    CastOnLoop,
    CastAfterFrames,
    CastAfterLoops
}

[Tool]
[GlobalClass]
public partial class AnimatedSprite2DTrigger : EffectTrigger
{
    [Export] public required NodePath AnimationComponentPath;
    [Export] public AnimationTimingMode TriggerMode;
    [Export] public int TriggerValue;
    
    private AnimationComponent? _animComp;
    
    public override async Task AwaitTrigger(AbilityContext ctx, CancellationToken cancellationToken)
    {
        _animComp ??= ctx.CasterNode.GetNode<AnimationComponent>(AnimationComponentPath);
        if (_animComp == null)
            throw new InvalidOperationException("Animation component not found at: " + AnimationComponentPath);

        switch (TriggerMode)
        {
            case AnimationTimingMode.CastOnFrame:
                if (_animComp.HasReachedFrame(TriggerValue))
                    break;
                await _animComp.WaitForTargetFrame(TriggerValue).WaitAsync(cancellationToken);
                break;
            
            case AnimationTimingMode.CastAfterLoops:
                await _animComp.WaitForLoopCount(TriggerValue).WaitAsync(cancellationToken);
                break;
            
            case AnimationTimingMode.CastAfterFrames:
                await _animComp.WaitForFrames(TriggerValue).WaitAsync(cancellationToken);
                break;
            
            case AnimationTimingMode.CastOnLoop:
                await _animComp.WaitForTargetLoop(TriggerValue).WaitAsync(cancellationToken);
                break;
            
            default:
                throw new ArgumentOutOfRangeException(
                    nameof(TriggerMode),
                    TriggerMode,
                    $"Unsupported {nameof(AnimationTimingMode)}: {TriggerMode}");        
        }
    }
}