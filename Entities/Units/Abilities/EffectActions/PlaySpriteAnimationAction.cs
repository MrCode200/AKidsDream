using System;
using Godot;
using TweenComp.Resources.Blueprint;

namespace AKidsDream.Abilities.EffectActions;

[Tool]
[GlobalClass]
public partial class PlaySpriteAnimationAction : EffectAction
{
    [Export] public NodePath AnimationComponentPath;
    [Export] public StringName AnimationName;
    [Export] public bool ReplayIfAlreadyPlaying;
    
    public override void ExecuteAsync(AbilityContext ctx, AbilityPayload payload)
    {
        var animComp = ctx.CasterNode.GetNode<AnimationComponent>(AnimationComponentPath);
        if (animComp == null)
            throw new InvalidOperationException("Animation component not found at: " + AnimationComponentPath);
        
        if (!ReplayIfAlreadyPlaying && animComp.GetCurrentAnimation() == AnimationName)
            return;

        animComp.PlayAnimation(AnimationName);
    }
}