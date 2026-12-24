using AKidsDream.Utilities;
using Godot;

namespace AKidsDream.Core.Content;

public enum ControllerType
{
    PlayerInteractionController
}

public enum UnitTypeName
{
    Unassigned,
    Soldier,
    King
}

public static class UnitPaths
{
    public const string SoldierScene = "res://Core/Content/Units/Soldier/Soldier.tscn";
    public const string SoldierStats = "res://Core/Content/Units/Soldier/SoldierStats.tres";
    public const string KingScene = "res://Core/Content/Units/King/King.tscn";
    public const string KingStats = "res://Core/Content/Units/King/KingStats.tres";
}

public static class CardPaths
{
    public const string SoldierCardData = "res://Core/Content/Units/Soldier/Cards/SummoningCard/SoldierCardData.tres";
}

public static class GameModeIds
{
    public const string KingSlayer = "kingslayer";
}

public static class ConsoleCommandIds
{
    public const string CrudUnitConsoleCommand = "crud_unit_command";
    public const string GameModeConsoleCommand = "game_mode_command";
}

public static class CardIds
{
    public const string SpawnSoldier = "spawn_soldier";
}