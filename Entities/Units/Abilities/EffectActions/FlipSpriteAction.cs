using AKidsDream.Abilities.Effects;
using AKidsDream.Utilities.Logging;
using Godot;
using Addons.TweenComp.Resources.Blueprint;

namespace AKidsDream.Abilities.EffectActions;

[Tool]
[GlobalClass]
public partial class FlipSpriteAction : EffectAction
{
    // Note uses Only last item of AffectedTiles payload
    // Supports AnimatedSprite2D or Sprite2D
    [Export] public NodePath SpritePath;
    [Export] public bool FlipOnSameX;
    [Export] public bool ReverseFlipX;

    protected override void ApplyAction(AbilityContext ctx, AbilityPayload payload, Effect effect)
    {
        if (payload.AffectedTiles.Length == 0)
        {
            Log.Here().Warn("No AffectedTiles in payload");
            return;
        }

        if (!ctx.Caster.OriginTile.HasValue)
        {
            Log.Here().Warn("Caster has no origin tile.");
            return;
        }

        if (SpritePath.IsEmpty)
        {
            Log.Here().Warn("SpritePath is empty");
            return;
        }

        var targetDistance = payload.AffectedTiles[^1] - ctx.Caster.OriginTile.Value;
        if (!FlipOnSameX && targetDistance.X == 0)
            return;
        
        var flipX = targetDistance.X < 0;
        if (ReverseFlipX)
            flipX = !flipX;
        
        if (ctx.CasterNode.GetNodeOrNull(SpritePath) is not { } node)
            return;

        switch (node)
        {
            case AnimatedSprite2D animatedSprite2D:
                animatedSprite2D.FlipH = flipX;
                break;
            case Sprite2D sprite2D:
                sprite2D.FlipH = flipX;
                break;
        }
    }
}
