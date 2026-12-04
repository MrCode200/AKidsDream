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

public static class Units
{
    public static PackedScene KingScene;
}