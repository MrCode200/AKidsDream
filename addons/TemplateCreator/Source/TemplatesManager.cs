using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Addons.TemplateCreator.Resources;
using Godot;

namespace Addons.TemplateCreator.Source;

public static class TemplatesManager
{
    public static string[] GetAllTemplateNames()
    {
        return Directory.EnumerateFiles(Constants.TemplateSavePathGlobal, "*.tres")
            .Select(path => ProjectSettings.LocalizePath(path))
            .Select(Utils.Utils.TemplateSavePathToName)
            .ToArray();
    }

    public static TemplateData GetTemplateFromName(string templateName)
    {
        var templatePath = Path.Join(
            Constants.TemplateSavePath, 
            Utils.Utils.TemplateNameToSaveFileName(templateName)
            );
        
        return GetTemplate(templatePath);
    }
    
    public static TemplateData GetTemplate(string templatePath)
    {
        var template = ResourceLoader.Load<TemplateData>(
            templatePath
            );
        
        if (template == null)
            GD.PushError($"Failed to load template from Path: {templatePath}");
        
        return template;
    }
    
    public static void ValidateTemplates()
    {
        foreach (var templatePath in Directory.EnumerateFiles(Constants.TemplateSavePathGlobal, "*.tres"))
        {
            var godotPath = ProjectSettings.LocalizePath(templatePath);
            var template = GetTemplate(godotPath);
            if (template.Name != Utils.Utils.TemplateSavePathToName(godotPath))
            {
                GD.PushError($"Template name mismatch: {template.Name} != {Utils.Utils.TemplateSavePathToName(godotPath)}." +
                             $"Rename File to {Utils.Utils.TemplateNameToSaveFileName(template.Name)} Or " +
                             $"Template Name to {Utils.Utils.TemplateSavePathToName(godotPath)}");
            }
        }
    }
    
    public static bool DeleteTemplate(string templateName)
    {
        var templatePath = Path.Join(Constants.TemplateSavePathGlobal, Utils.Utils.TemplateNameToSaveFileName(templateName));
        if (!File.Exists(templatePath))
        {
            GD.PushError($"Template {templateName} does not exist.");
            return false;
        }
        
        File.Delete(templatePath);
        return true;
    }
    
    public static bool LoadTemplate(string templateName, string path, Dictionary<string, string> nameVarMap)
    {
        var template = GetTemplateFromName(templateName);
        return LoadTemplate(template, path, nameVarMap);
    }
    
    public static bool LoadTemplate(TemplateData templateData, string path, Dictionary<string, string> nameVarMap)
    {
        templateData.Root.CreateFile(path, nameVarMap);
        return true;
    }
}