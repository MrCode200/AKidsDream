using System;
using AKidsDream.Utilities;
using AKidsDream.Utilities.Logging;
using AKidsDream.GameBoard;
using Godot;
using Serilog;

[GlobalClass]
public partial class MoveComponent : Node
{
	[Export] public Unit Unit;
	private Board _board;
	private ILogger _log = GameLogger.For<MoveComponent>();

	[Signal]
	public delegate void UnitMovedEventHandler(Unit unit, Vector2I from, Vector2I to);
	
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
			_log.Here().Err(e,"Exception during initialization of MoveComponent");
		}
	}

	private void Initialize()
	{
		_board = Unit.Board;
		_log = _log.ForContext("NameTag", Unit.Name)
			.ForContext("IdTag", Unit.UnitId);
	}
	
	// --- Logic ---

	public bool Move(Vector2I toTile)
	{
		if (_board is null)
		{
			_log.Here().Err("Board not found");
			return false;
		}
		
		var fromTile = Unit.TileLocation;
		
		if (!_board.MoveUnit(Unit, toTile, out var position))
			return false;

		Unit.Position = position;
		Unit.TileLocation = toTile;
		
		EmitSignal(SignalName.UnitMoved, Unit, fromTile, toTile);
		return true;
	}
}
