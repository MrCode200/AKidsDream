#nullable enable
using System;
using AKidsDream.Abilities;
using AKidsDream.Commands;
using AKidsDream.Utilities.Logging;
using AKidsDream.Managers.SaveSystems;
using AKidsDream.StateMachines;
using AKidsDream.Utilities;
using AKidsDream.Utilities.TypeExtensions;
using Addons.TweenComp.Resources.Blueprint;
using Godot;
using Serilog;

namespace AKidsDream.Controllers;

/*
Ability Selected:
1. Left-Clicking outside the ability reach cancels the active ability.
The click is consumed and does not select another unit on the same frame. (Config Option) // CONFIG:
2. Left-Clicking inside the reach pattern targets that tile.
Upon reaching Max Targets Selected, cast automatically. (Config Option) // CONFIG:
3. Right-Clicking a selected tile, deselects that tile. If only one tile is selected, the ability is canceled.
4. Hovering inside the reach pattern previews the effect. (removes tile, order remains same)
5. After casting, the unit remains selected and ability state is cleared.
*/
public class OnAbilitySelectedState(PlayerInteractionController pic) : IState
{
	public Action<IState, string, bool> ChangeState { get; set; } = null!;

	private Ability _ability = null!;
	private Unit _caster = null!;
	private AbilityContext _abilityContext = null!;
	private AbilityPayload _abilityPayload = null!;
	private static readonly ILogger Log = GameLogger.For<OnAbilitySelectedState>();
	private Vector2I? _lastHoveredTile;

	public void Enter()
	{
		pic.GCtx.AbilityVisualizer.ClearTilemaps();

		_ability = pic.CurrentSelectedAbility!;
		_caster = pic.CurrentSelectedUnit!;

		var abilityComp = _caster.GetNodeByType<AbilityComponent>();
		
		_abilityPayload = abilityComp.CreatePayload(
			_ability.Name,
			[],
			pic.GCtx.Board
		);
		
		_abilityContext = new AbilityContext
		{
			Caster = _caster,
			CasterNode = _caster,
			Ability = _ability,
			AbilityComp = abilityComp,
			GameContext = pic.GCtx
		};

		pic.GCtx.CommandExecutor.Execute(new SelectAbilityCommand(
			_caster,
			_ability.Name,
			_abilityContext,
			_abilityPayload
		));
	}

	public void Update(object? payload)
	{
		if (payload is not PlayerInteractionPayload interaction)
			return;

		switch (interaction)
		{
			case { IsSelectPressed: true, HasTile: true }:
				HandleSelectClick(interaction);
				break;
			case { IsDeselectPressed: true, HasTile: true }:
				HandleDeselectClick(interaction);
				break;
			default:
				HandleHover(interaction);
				break;
		}

		// Check needed as can inside its own update change state by calling:
		// pic.ClearCurrentAbility
		if (pic.StateMachine.CurrentStateName != nameof(OnAbilitySelectedState))
			return;
		
		if (_abilityContext.AbilityComp!.IsCasting)
		{
			// TODO:REMOVE HIGHLIGHTS OF ALREADY PROCESSED TILES (is this addition good or bad for the game)
			// note if you rmv this if statement then rmv the above check
		}
	}

	public void Exit()
	{
		_abilityContext = null!;
		_abilityPayload = null!;
	}

	// -- HANDLERS --
	private void HandleSelectClick(PlayerInteractionPayload interaction)
	{
		// 1. Clicking outside the ability reach cancels the active ability.
		// The click is consumed and does not select another unit on the same frame.
		if (!IsTileInsideReach(interaction.TileLocationAtMousePos))
		{
			CancelAbilityFromClick();
			return;
		}

		// 2. Clicking inside the reach pattern targets that tile.
		HandleReachTileClick(interaction.TileLocationAtMousePos!.Value);
	}

	private void HandleDeselectClick(PlayerInteractionPayload interaction)
	{
		// Prevent tile removal while ability is being cast
		if (_abilityContext.AbilityComp!.IsCasting)
		{
			Log.Here().Debug(
				"Cannot remove target - ability '{AbilityName}' is currently being cast for unit '{UnitName}' (id: {UnitId})",
				_ability.Name,
				_caster.UnitTypeName,
				_caster.UnitId);
			return;
		}

		// 3. Right-clicking a selected tile deselects that tile.
		if (_abilityPayload.AccumulatedTargets.Count == 1)
		{
			CancelAbilityFromClick();
			return;
		}

		pic.GCtx.CommandExecutor.Execute(new RmvAbilityTargetCommand(
			interaction.TileAtMousePos!.TileLocation,
			_abilityContext,
			_abilityPayload
		));
	}

	private void HandleHover(PlayerInteractionPayload interaction)
	{
		if (_abilityContext.AbilityComp!.IsCasting || _lastHoveredTile == interaction.TileLocationAtMousePos)
			return;

		_lastHoveredTile = interaction.TileLocationAtMousePos;
		var tileIsInsideReach = IsTileInsideReach(interaction.TileLocationAtMousePos);

		AbilityPayload? previewPayload = null;

		// 1. If the tile is inside the reach, add it to the preview payload
		if (tileIsInsideReach)
		{
			previewPayload = _abilityPayload.Copy();
			previewPayload.ProcessingTiles.Add(interaction.TileLocationAtMousePos!.Value);
			previewPayload.AccumulatedTargets.Add(interaction.TileLocationAtMousePos!.Value);
		}

		var visualizationPayload = previewPayload ?? _abilityPayload;

		// 2. Show effect visualization for all effects
		pic.GCtx.AbilityVisualizer.ShowEffectVisualization(
			_abilityContext,
			visualizationPayload,
			_ability.Effects
		);

		// 3. Remove number visualization if only 1 target, if tile is outside reach update visualization
		if (visualizationPayload.AccumulatedTargets.Count <= 1)
			pic.GCtx.AbilityVisualizer.ClearNumberedTilemap();
		else if (!tileIsInsideReach)
			pic.GCtx.AbilityVisualizer.ShowNumberedTilemap(visualizationPayload.AccumulatedTargets);

		// 4. Emit signal to update preview cost on tile hover
		EventBus.Instance.EmitSignal(
			EventBus.SignalName.NewTileHovered,
			_caster,
			_abilityContext,
			visualizationPayload
		);
	}

	private void HandleReachTileClick(Vector2I targetedTile)
	{
		// Visualizes the Effect tiles
		var result = pic.GCtx.CommandExecutor.Execute(new AddAbilityTargetCommand(
			targetedTile,
			_abilityContext,
			_abilityPayload
		));

		if (!result.IsSuccess)
			return; // logs in command executor

		// If reached Max Targets, cast the ability.
		if (_abilityPayload.AccumulatedTargets.Count >= _ability.MaxTargets)
		{
			Log.ForContext("NameTag", _caster.UnitTypeName)
				.ForContext("IdTag", _caster.UnitId)
				.Here()
				.Debug("Max targets reached for ability '{AbilityName}', Auto-Casting...", _ability.Name);
			CastAbility();
		}
	}

	// -- HELPERS --
	private bool IsTileInsideReach(Vector2I? tileLocation)
	{
		if (tileLocation is null) return false;
		var reachData = _ability.GetReachVisualizationData(_abilityContext, _abilityPayload);
		return reachData.tiles.Contains(tileLocation.Value);
	}

	private void CastAbility()
	{
		pic.GCtx.AbilityVisualizer.ClearReachTilemap();

		_ = pic.GCtx.CommandExecutor.ExecuteAsync(new CastAbilityBaseCommand(
			_caster,
			_ability.Name,
			_abilityContext,
			_abilityPayload
		));

		pic.ClearCurrentAbility(); // StateChange is called in that function
	}

	private void CancelAbilityFromClick()
	{
		Log.Here().Debug(
			"Ability '{AbilityName}' cancelled due to click outside reach for unit '{UnitName}' (id: {UnitId})",
			_ability.Name,
			_caster.UnitTypeName,
			_caster.UnitId);
		pic.ClearCurrentAbility(); // StateChange is called in that function
		pic.GetViewport().SetInputAsHandled(); // So that on click doesn't select Unit again when canceled.
	}
}
