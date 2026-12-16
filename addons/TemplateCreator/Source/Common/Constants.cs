using Godot;

namespace Addons.TemplateCreator;

public static class Constants
{
    public static readonly string CreateTemplateIconPath = "res://addons/TemplateCreator/Assets/CreateTemplateIcon.svg";
    public static readonly string LoadTemplateIconPath = "res://addons/TemplateCreator/Assets/LoadTemplateIcon.svg";

    public static readonly string ShowAllTemplatesOption = "Show All Templates";
    public static readonly string[] BlacklistTemplateNames = [ShowAllTemplatesOption];
    
    // Windows
    public static readonly string CreateTemplateScenePath = "res://addons/TemplateCreator/Source/Windows/CreateTemplateWindow.tscn";
    public static readonly string LoadTemplateScenePath = "res://addons/TemplateCreator/Source/Windows/LoadTemplateWindow.tscn";
    public static readonly string FileSelectionScenePath = "res://addons/TemplateCreator/Source/Windows/FileSelectionWindow.tscn";
    
    public static readonly string TemplateSavePath = "res://addons/TemplateCreator/Templates/";
    
    public static string TemplateSavePathGlobal => ProjectSettings.GlobalizePath(TemplateSavePath);
}