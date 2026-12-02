using AKidsDream.Abilities;
using Godot;
using AKidsDream.Managers.SaveSystems;
using AKidsDream.Utilities;
using AKidsDream.Core.Managers.Audio;

namespace AKidsDream.UnitInfoBar.UI;

public partial class AbilityButton : Control
{
    [Export] public Control ContentContainer;
    [Export] public Label AbilityName;
    [Export] public Button Button;
    public Ability Ability;
    public AbilityComponent AbilityComp;

    private bool _cannotAfford;
    private bool _disabled;

    public bool Disabled
    {
        get => _disabled;
        set
        {
            _disabled = _cannotAfford ? true : value;
            Button.Disabled = _disabled;
        }
    }

    public override void _Ready()
    {
        Button.Pressed += OnAbilityButtonPressed;
    }

    public override void _ExitTree()
    {
        Button.Pressed -= OnAbilityButtonPressed;
        if (Ability != null)
            Ability.AbilityCast -= CheckCanAffordCast;
    }

    public void DisplayAbility(AbilityComponent abilityComp, Ability ability)
    {
        // TODO: Display-switching tween animation
        AbilityComp = abilityComp;

        if (Ability != null)
            Ability.AbilityCast -= CheckCanAffordCast;

        Ability = ability;
        AbilityName.Text = ability.Name;
        Button.Icon = ability.Icon;
        Button.TooltipText = ability.Description;

        Ability.AbilityCast += CheckCanAffordCast;

        CheckCanAffordCast(ability);
    }

    private void OnAbilityButtonPressed()
    {
        AudioManager.Instance.PlayAudio(SoundEffectType.ButtonClick);
        EventBus.Instance.EmitSignal(EventBus.SignalName.AbilityBtnPressed, AbilityComp, Ability);
    }

    private void CheckCanAffordCast(Ability ability)
    {
        if (!ability.CanReplenishPool() && 
            AbilityComp.TryCanAffordBaseCost(ability.Name, out var canAfford) &&
            !canAfford)
        {
            _cannotAfford = true;
            Disabled = true;
        }
        else if (_cannotAfford)
            _cannotAfford = false;
    }
}