using Godot;

namespace Addons.TemplateCreator;

public static class Constants
{
    public const string CreateTemplateIconPath = "res://addons/TemplateCreator/Assets/CreateTemplateIcon.svg";
    public const string LoadTemplateIconPath = "res://addons/TemplateCreator/Assets/LoadTemplateIcon.svg";

    public const string ShowAllTemplatesOption = "Show All Templates";
    public static readonly string[] BlacklistTemplateNames = [ShowAllTemplatesOption];
    
    // Windows
    public const string CreateTemplateScenePath = "res://addons/TemplateCreator/Source/Windows/CreateTemplateWindow.tscn";
    public const string LoadTemplateScenePath = "res://addons/TemplateCreator/Source/Windows/LoadTemplateWindow.tscn";
    public const string FileSelectionScenePath = "res://addons/TemplateCreator/Source/Windows/FileSelectionWindow.tscn";
    
    public const string TemplateSavePath = "res://addons/TemplateCreator/Templates/";
    
    public static string TemplateSavePathGlobal => ProjectSettings.GlobalizePath(TemplateSavePath);
    
    public const int MaxTemplatePopupMenuOptions = 6;
}