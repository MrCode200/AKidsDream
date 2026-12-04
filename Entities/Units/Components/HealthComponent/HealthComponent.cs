#nullable enable
using System;
using AKidsDream.Utilities;
using Godot;
using AKidsDream.Utilities.Logging;
using AKidsDream.Utilities.VFX;
using Serilog;
using Timer = Godot.Timer;

namespace Addons.TweenComp.Resources.Blueprint;

/// <summary>
/// Manages health-related functionality for a game entity.
/// Handles damage, healing, and death events through signals.
/// </summary>
[GlobalClass]
[Icon("res://Entities/Units/Components/HealthComponent/heart.svg")]
public partial class HealthComponent : Node
{
	[Export] public required Unit Unit;
	[Export] public required AnimatedSprite2D Animator;
	[Export] public ShaderMaterial? OnDamageShader;
	[Export] public FloatingText? FloatingText;

	/// <summary>
	/// The stats data containing health information for this component.
	/// </summary>
	public UnitStatsData UnitStats = null!;

	private ILogger _log = GameLogger.For<HealthComponent>();

	/// <summary>
	/// Emitted when the health value changes.
	/// Provides the amount of change (positive for healing, negative for damage).
	/// </summary>
	[Signal]
	public delegate void HealthChangedEventHandler(int amount);

	/// <summary>
	/// Emitted when the entity is killed (health reaches 0 or below).
	/// </summary>
	[Signal]
	public delegate void HealthDepletedEventHandler();

	private Timer? _damageShaderTimer;

	public override async void _Ready()
	{
		try
		{
			if (!Unit.Initialized)
				await ToSignal(Unit, Unit.SignalName.UnitInitialized);
			
			Initialize();
		}
		catch (Exception e)
		{
			_log.Here().Err(e, "Failed to initialize HealthComponent");
		}
	}

	private void Initialize()
	{
		UnitStats = Unit.UnitStats;

		_damageShaderTimer = new Timer { OneShot = true };
		_damageShaderTimer.Timeout += StopDamageShader;
		AddChild(_damageShaderTimer);
		
		_log = _log.ForContext("UnitNameTag", Unit.UnitTypeName)
			.ForContext("UnitIdTag", Unit.UnitId);
	}
	
	/// <summary>
	/// Sets the maximum health value.
	/// If the current health exceeds the new maximum, it will be capped to the new max value.
	/// Note: This method does not emit a HealthChanged signal when capping occurs.
	/// </summary>
	/// <param name="amount">The new maximum health value.</param>
	public void SetMaxHealth(int amount)
	{
		UnitStats.MaxHealth = amount;
		if (UnitStats.Health > amount)
		{
			UnitStats.Health = amount;
			_log.Here().Debug(
				"Max health set to {MaxHealth}, current health capped to {CurrentHealth}",
				amount,
				UnitStats.Health);
		}
		else
		{
			_log.Here().Debug("Max health set to {MaxHealth}", amount);
		}
	}

	/// <summary>
	/// Applies damage to the entity by reducing its health.
	/// Emits HealthChanged signal with the damage amount.
	/// If health reaches 0 or below, the entity is killed.
	/// </summary>
	/// <param name="amount">The amount of damage to apply.</param>
	public void Damage(int amount)
	{
		var previousHealth = UnitStats.Health;
		UnitStats.Health -= amount;

		PlayDamageShader();
		FloatingText?.SetNewFloatingText($"-{amount} HP", Color.Color8(220, 90, 90));

		_log.Here().Info(
			"Took {DamageAmount} damage, health: {PreviousHealth} → {CurrentHealth}/{MaxHealth}",
			amount,
			previousHealth,
			UnitStats.Health,
			UnitStats.MaxHealth);

		EmitSignal(SignalName.HealthChanged, amount);

		if (UnitStats.Health <= 0)
		{
			EmitSignal(SignalName.HealthDepleted);
		}
	}

	/// <summary>
	/// Heals the entity by increasing its health.
	/// Emits HealthChanged signal with the heal amount.
	/// </summary>
	/// <param name="amount">The amount of health to restore.</param>
	public void Heal(int amount)
	{
		var previousHealth = UnitStats.Health;
		amount = Math.Min(UnitStats.MaxHealth - UnitStats.Health, amount);
		UnitStats.Health += amount;
		FloatingText?.SetNewFloatingText($"+{amount} HP", Color.Color8(140, 210, 140));
		
		_log.Here().Info(
			"Healed {HealAmount} health, health: {PreviousHealth} → {CurrentHealth}/{MaxHealth}",
			amount,
			previousHealth,
			UnitStats.Health,
			UnitStats.MaxHealth);
	

		EmitSignal(SignalName.HealthChanged, amount);
	}

	private void PlayDamageShader()
	{
		if (OnDamageShader is null)
			return;

		Animator.Material = OnDamageShader;

		OnDamageShader.SetShaderParameter("get_hit", true);

		var flashSpeedSeconds = (float)OnDamageShader.GetShaderParameter("flash_dur_seconds");
		if (flashSpeedSeconds <= 0f) return;

		_damageShaderTimer?.Start(flashSpeedSeconds);
	}

	private void StopDamageShader()
	{
		OnDamageShader?.SetShaderParameter("get_hit", false);
	}
}
