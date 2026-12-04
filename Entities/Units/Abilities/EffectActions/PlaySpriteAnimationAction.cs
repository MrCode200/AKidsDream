using System;
using AKidsDream.Abilities.Effects;
using Godot;
using Addons.TweenComp.Resources.Blueprint;

namespace AKidsDream.Abilities.EffectActions;

[Tool]
[GlobalClass]
public partial class PlaySpriteAnimationAction : EffectAction
{
    [Export] public NodePath AnimationComponentPath;
    [Export] public StringName AnimationName;
    [Export] public bool ReplayIfAlreadyPlaying;

    protected override void ApplyAction(AbilityContext ctx, AbilityPayload payload, Effect effect)
    {
        var animComp = ctx.CasterNode.GetNode<AnimationComponent>(AnimationComponentPath);
        if (animComp == null)
            throw new InvalidOperationException("Animation component not found at: " + AnimationComponentPath);
        
        if (!ReplayIfAlreadyPlaying && animComp.GetCurrentAnimation() == AnimationName)
            return;

        animComp.PlayAnimation(AnimationName);
    }
}