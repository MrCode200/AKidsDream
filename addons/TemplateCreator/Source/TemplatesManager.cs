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
        return Directory.EnumerateFiles(Constants.TemplateSavePath, "*.tres")
            .Select(Utils.Utils.TemplateSavePathToName)
            .ToArray();
    }

    public static TemplateData LoadTemplateFromName(string templateName)
    {
        var templatePath = Path.Join(Constants.TemplateSavePath, Utils.Utils.TemplateNameToSaveFileName(templateName));
        return LoadTemplate(templatePath);
    }
    
    public static TemplateData LoadTemplate(string templatePath)
    {
        var template = ResourceLoader.Load<TemplateData>(templatePath);
        
        if (template == null)
            GD.PushError($"Failed to load template from Path: {templatePath}");
        
        return template;
    }
    
    public static void SaveTemplate(TemplateData templateData)
    {
        var savePath = Path.Join(Constants.TemplateSavePath, Utils.Utils.TemplateNameToSaveFileName(templateData.Name));
        var status = ResourceSaver.Save(templateData, savePath);
        if (status != Error.Ok)
        {
            GD.PushError($"Failed to save template to Path: {Constants.TemplateSavePath}. Error: {status}");
        }
    }
    
    public static void ValidateTemplates()
    {
        foreach (var templatePath in Directory.EnumerateFiles(Constants.TemplateSavePath, "*.tres"))
        {
            var template = LoadTemplate(templatePath);
            if (template.Name != Utils.Utils.TemplateSavePathToName(templatePath))
            {
                GD.PushError($"Template name mismatch: {template.Name} != {Utils.Utils.TemplateSavePathToName(templatePath)}." +
                             $"Rename File to {Utils.Utils.TemplateNameToSaveFileName(template.Name)} Or " +
                             $"Template Name to {Utils.Utils.TemplateSavePathToName(templatePath)}");
            }
        }
    }
}