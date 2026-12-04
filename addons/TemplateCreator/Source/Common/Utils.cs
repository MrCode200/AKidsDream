using System.IO;
using Godot;

namespace Addons.TemplateCreator.Utils;

public static class Utils
{
    public static string TemplateNameToSaveFileName(string templateName) => "Template_" + templateName + ".tres";
    public static string TemplateSavePathToName(string templateSavePath) => 
        Path.GetFileNameWithoutExtension(templateSavePath).TrimPrefix("Template_");
    
}