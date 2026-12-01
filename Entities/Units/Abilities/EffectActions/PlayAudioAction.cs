using System;
using AKidsDream.Core.Managers.Audio;
using Godot;
using Serilog;
using TweenComp.Resources.Blueprint;

namespace AKidsDream.Abilities.EffectActions;

[Tool]
[GlobalClass]
public partial class PlayAudioAction : EffectAction
{
    [Export] public SoundEffectType AudioType = SoundEffectType.UnassignedSound;
    [Export] public bool PlaySound2D = false;
    [Export] public bool ThrowIfCannotPlaySound2D = false;

    public override void ExecuteAsync(AbilityContext ctx, AbilityPayload payload)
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