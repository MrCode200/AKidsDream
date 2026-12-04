using System;
using AKidsDream.Abilities.Effects;
using AKidsDream.Core.Managers.Audio;
using Godot;
using Serilog;
using Addons.TweenComp.Resources.Blueprint;

namespace AKidsDream.Abilities.EffectActions;

[Tool]
[GlobalClass]
public partial class PlayAudioAction : EffectAction
{
    [Export] public SoundEffectType AudioType = SoundEffectType.UnassignedSound;
    [Export] public bool PlaySound2D = false;
    [Export] public bool ThrowIfCannotPlaySound2D = false;

    protected override void ApplyAction(AbilityContext ctx, AbilityPayload payload, Effect effect)
    {
        if (AudioType == SoundEffectType.UnassignedSound) return;
        
        if (PlaySound2D)
        {
            if (payload.CurrentOrigin is { } origin)
            {
                AudioManager.Instance.PlayAudioAtLocation(AudioType, origin);
                return;
            }            
            
            if (ThrowIfCannotPlaySound2D)
                throw new InvalidOperationException("Cannot play 2D sound effect without a valid origin. " +
                                                    "Fallback to non 2D Audio Playing");
        }
        
        ctx.GameContext.AudioManager.PlayAudio(AudioType);
    }
}