#nullable enable
using AKidsDream.Abilities;
using TweenComp.Resources.Blueprint;
using AKidsDream.Util.Identifiers;
using AKidsDream.Core.Teams;
using AKidsDream.GameBoard;
using AKidsDream.Managers.SaveSystems;
using AKidsDream.Utilities.Logging;
using Godot;
using Serilog;

namespace AKidsDream.Utilities;

/// <summary>
/// Base class for all unit types in the game.
/// Handles initialization and movement validation.
/// </summary>
[GlobalClass]
[Tool]
public partial class Unit : CharacterBody2D, IAbilityCaster
{
    // -- PROPERTIES --
    public UnitId UnitId { get; private set; }
    public IIdTag CasterId => UnitId; // IAbilityCaster interface
    public string CasterName => UnitTypeName.ToString(); // IAbilityCaster interface

    [Export] public StringName UnitTypeName;

    [Export] public int TeamIdInt;
    [Export] public int OwnerIdInt;

    public PlayerId OwnerId => new(OwnerIdInt);
    public TeamId TeamId => new(TeamIdInt);

    /// <summary>
    /// The current tile location of the unit.
    /// </summary>
    [Export] public Vector2I TileLocation {get; set;}
    Vector2I? IAbilityCaster.OriginTile
    {
        get => TileLocation;
        set
        {
            if (value.HasValue) TileLocation = value.Value;
        }
    }

    [Export] public required UnitStatsData UnitStats;
    [ExportGroup("Optional Dependencies")]
    [Export] public AnimationComponent AnimComp;

    [Signal]
    public delegate void UnitMovedEventHandler(Unit unit, Vector2I from, Vector2I to);
    [Signal]
    public delegate void UnitInitializedEventHandler();
    
    public AbilityComponent AbilityComp { get; private set; }

    public SelectableComponent SelectableComp { get; private set; }
    public Board Board { get; set; }


    private ILogger _log = GameLogger.For<Unit>();
    public bool Initialized { get; private set; }

    
    public override async void _Ready()
    {
        if (Engine.IsEditorHint()) return;

        if (!Initialized)
        {
            await ToSignal(this, SignalName.UnitInitialized);
        }
    }
    
    public override void _ExitTree()
    {
        if (EventBus.Instance != null)
            EventBus.Instance.TurnStarted -= OnTurnStarted;
    }

    // -- LOGIC --

    public void Init(
        PlayerData ownerPlayerData,
        Vector2I tileLocation,
        Board board,
        UnitStatsData? unitStats = null,
        UnitId? unitId = null
    )
    {
        UnitId = unitId ?? UnitId.GetNextId();

        Board = board;
        
        OwnerIdInt = ownerPlayerData.PlayerId.Value;
        TeamIdInt = ownerPlayerData.TeamId.Value;
        TileLocation = tileLocation;
        Position = Board.TileToWorldPosition(TileLocation);

        if (unitStats is not null)
            UnitStats = (UnitStatsData)unitStats.Duplicate();

        AddToGroup(nameof(Global.Groups.Units));
        AddToGroup(ownerPlayerData.TeamId.ToString());
        
        EventBus.Instance.TurnStarted += OnTurnStarted;
        _initializeDependencies(ownerPlayerData.UnitColor);

        Initialized = true;
        EmitSignal(SignalName.UnitInitialized);

        // Set static context for all future log calls
        _log = _log.ForContext("UnitIdTag", UnitId)
            .ForContext("UnitNameTag", UnitTypeName)
            .ForContext("PlayerId", OwnerIdInt);
        _log.Here().Info("Unit initialized");

        EventBus.Instance.EmitSignal(EventBus.SignalName.UnitCreated, this);
    }

    private void _initializeDependencies(Global.UnitColor unitColor)
    {
        SelectableComp = GetNode<SelectableComponent>("SelectableComponent");
        
        GD.Print(unitColor.ToString());
        GD.Print("Unit initialized: " + Initialized);
        AnimComp?.Init(unitColor.ToString(), UnitTypeName, UnitId.ToString());
    }
}