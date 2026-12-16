using System;
using System.Collections.Generic;
using System.Text;
using Godot;

namespace Addons.TemplateCreator.Resources.TemplateObjectType;

[GlobalClass]
[Tool]
public abstract partial class TemplateObjectType : Resource
{
    [Export] public string Name;
    [Export] public Texture2D ItemIcon;
    public abstract string ActionName { get; }
    public abstract string FileExtension { get; }
    
    public abstract void ConfigureItem(Tree tree, TreeItem item, Dictionary<string, string> nameVarMap);
    public virtual string? Configure(Action onComplete = null) { onComplete?.Invoke(); return null; }
    public abstract void CreateFile(string parentDirPath, Dictionary<string, string> nameVarMap);
    
    public string GetFileNameWithExtension(bool interpolated = false, Dictionary<string, string> nameVarMap = null) 
        => $"{(interpolated ? InterpolateVarNames(Name, nameVarMap) : Name)}.{FileExtension}";

    public virtual TemplateObjectType CreateInstance()
    {
        return (TemplateObjectType)DuplicateDeep();
    }
    
    public virtual string[] GetVarNames()
    {
        return ParseVarNames(Name);
    }
    
    public static string[] ParseVarNames(string s)
    {
        var varNames = new List<string>();
        
        if (string.IsNullOrEmpty(s))
            return varNames.ToArray();
        
        for (int i = 0; i < s.Length; i++)
        {
            var start = s.IndexOf("{", i, StringComparison.Ordinal);
            if (start == -1)
                return varNames.ToArray();
            
            var end = s.IndexOf("}", start, StringComparison.Ordinal);
            if (end == -1)
                return varNames.ToArray();

            var varName = s.Substring(start + 1, end - start - 1);
            
            if (!string.IsNullOrEmpty(varName))
                varNames.Add(varName);
        
            i = end;
        }
        
        return varNames.ToArray();
    }
    
    public static string InterpolateVarNames(string template, Dictionary<string, string> nameVarMap)
    {
        if (string.IsNullOrEmpty(template) || nameVarMap == null || nameVarMap.Count == 0)
            return template;
        
        var sb = new StringBuilder();

        for (int i = 0; i < template.Length; i++)
        {
            char c = template[i];

            if (c != '{')
            {
                sb.Append(c);
                continue;
            }

            int end = template.IndexOf('}', i + 1);
            if (end == -1)
            {
                sb.Append(c);
                continue;
            }

            string name = template.Substring(i + 1, end - i - 1);
            if (nameVarMap.TryGetValue(name, out string value))
                sb.Append(value);
            else 
                sb.Append(template.Substring(i, end - i + 1));
            
            i = end;
        }
        
        return sb.ToString();
    }
}