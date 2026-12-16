using System.IO;
using Godot;

namespace Addons.TemplateCreator.Utils;

public static class Utils
{
    public static string TemplateNameToSaveFileName(string templateName) => "Template_" + templateName + ".tres";
    public static string TemplateSavePathToName(string templateSavePath) => 
        Path.GetFileNameWithoutExtension(templateSavePath).TrimPrefix("Template_");
    
    public static void ApplyEditorTheme(Control rootNode)
    {
        if (Engine.IsEditorHint()) return;

        var theme = EditorInterface.Singleton.GetEditorTheme();
        StyleBox style;

        if (theme.HasStylebox("panel", "AcceptDialog"))
        {
            style = theme.GetStylebox("panel", "AcceptDialog");
        }
        else
        {
            var settings = EditorInterface.Singleton.GetEditorSettings();
            var baseColor = settings.GetSetting("interface/theme/base_color").AsColor();
            var contrast = settings.GetSetting("interface/theme/contrast").AsSingle();
            style = new StyleBoxFlat { BgColor = baseColor.Lerp(Colors.Black, contrast * 1.5f) };
        }
		
        rootNode.AddThemeStyleboxOverride("panel", style);
    }
    
    public static T LoadWindow<T>(string windowScenePath) where T : Window
    {
        var scene = GD.Load<PackedScene>(windowScenePath);
        var window = scene.Instantiate<T>();
        EditorInterface.Singleton.PopupDialogCentered(window);
        return window;
    }
}