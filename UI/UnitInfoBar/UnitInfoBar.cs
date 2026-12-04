#nullable enable
using System.Linq;
using Godot;
using AKidsDream.Abilities;
using AKidsDream.Utilities.Logging;
using AKidsDream.Core.Managers;
using AKidsDream.Managers.SaveSystems;
using AKidsDream.Utilities;
using Addons.TweenComp.Resources.Blueprint;
using AKidsDream.Res.Common.Components.TweenComponent.Resources;
using AKidsDream.Utilities.TypeExtensions;
using Godot.Collections;
using Serilog;
using Addons.TweenComp.Source;

namespace AKidsDream.UnitInfoBar.UI;

public partial class UnitInfoBar : Control, IBlockable
{
	[Export]
	public required Array<BlockingStrategy> BlockingStrategies { get; set; } =
	[
		BlockingStrategy.BlockOnBlockingTrigger,
		BlockingStrategy.BlockOnEffectApply
	];
	[Export] public float ShowDelay = 0.2f;
	[Export] public int AbilityButtonsCount = 4;
	
	[ExportGroup("Dependencies")]
	[Export] public Label UnitNameLabel = null!;
	[Export] public Label UnitHealthLabel = null!;
	[Export] public HBoxContainer AbilityContainer = null!;
	[Export] public PackedScene AbilityBtnScene = null!;
	[Export] public PoolBar PoolBar = null!;
	[Export] public TweenComponent SpawnTweenComponent = null!;

	private readonly ILogger _log = GameLogger.For<UnitInfoBar>();
	
	private AbilityButton[] _abilityButtons = [];
	private Unit? _selectedUnit;
	public bool IsBlocked { get; set; }
	
	public override void _Ready()
	{
		foreach (Node child in AbilityContainer.GetChildren()) child.QueueFree();
		InstantiateAbilityButtons();
		
		BlockingManager.Instance.Register(this);

		EventBus.Instance.UnitSelected += CreateUnitBar;
		EventBus.Instance.UnitDeselected += OnUnitDeselected;
		EventBus.Instance.UnitChanged += UpdateUnitBar;
	}

	private void InstantiateAbilityButtons()
	{
		_abilityButtons = new AbilityButton[AbilityButtonsCount];
		
		for (int i = 0; i < AbilityButtonsCount; i++)
		{
			var abilityButton = AbilityBtnScene.Instantiate<AbilityButton>();
			AbilityContainer.AddChild(abilityButton);
			_abilityButtons[i] = abilityButton;
		}
	}

	public override void _ExitTree()
	{
		BlockingManager.Instance.Unregister(this);
		EventBus.Instance.UnitSelected -= CreateUnitBar;
		EventBus.Instance.UnitDeselected -= OnUnitDeselected;
		EventBus.Instance.UnitChanged -= UpdateUnitBar;
	}
	
	// -- SIGNAL HANDLING --
	
	private void OnUnitDeselected(Unit _)
	{
		_selectedUnit = null;
		SpawnTweenComponent.PlayTween(TweenAnimationIdentifiers.FadeOut);
	}

	private async void CreateUnitBar(Unit unit)
	{
		// Check if timer create, or use node timer
		_selectedUnit = unit;
		await ToSignal(GetTree().CreateTimer(ShowDelay), "timeout");
		if (_selectedUnit is null || _selectedUnit != unit) return;
		
		Visible = true;
		SpawnTweenComponent.PlayTween(TweenAnimationIdentifiers.FadeInAndBounce);
		
		UpdateUnitBar(_selectedUnit, unit);
	}
	
	private void UpdateUnitBar(Unit? _, Unit newUnit)
	{  
		_selectedUnit = newUnit;

		UnitNameLabel.Text = newUnit.UnitTypeName;
		UnitHealthLabel.Text = newUnit.UnitStats.Health.ToString();

		// Update ability buttons using ZipLongest to handle additions/removals/updates
		var abilityComp = newUnit.GetNodeByType<AbilityComponent>();
		var newAbilities = abilityComp is null ? [] : abilityComp.Abilities.Values.ToList();
		
		if (abilityComp is not null)
			PoolBar.SetPool(abilityComp);
		
		foreach (var (abilityButton, newAbility) in Utils.ZipLongest(_abilityButtons, newAbilities))
		{
			if (abilityButton is null)
			{
				_log.Here().Warn("More Abilities than buttons available for {UnitIdTag}", newUnit.UnitId);
				continue;
			}
			
			if (newAbility is not null)
			{
				abilityButton.DisplayAbility(abilityComp, newAbility);
				abilityButton.Visible = true;
			}
			else
				abilityButton.Visible = false;
			
		}

		_UpdateButtonStates();
	}

	// -- SIGNAL HANDLING --

	private void _UpdateButtonStates(bool enableBtns = true)
	{
		foreach (var btn in _abilityButtons)
		{
			if (enableBtns && !IsBlocked && _selectedUnit != null)
			{
				btn.Disabled = false;
			}
			else
			{
				btn.Disabled = true;
			}
		}
	}

	public void SetBlocked(bool block)
	{
		if (block == IsBlocked) return;
		IsBlocked = block;

		_UpdateButtonStates(!block);
	}
	
}
