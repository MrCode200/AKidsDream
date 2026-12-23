using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using Addons.TemplateCreator.Resources.TemplateObjectType;
using Godot;
using Godot.Collections;

namespace Addons.TemplateCreator.Source.Common;

public class DuplicateTracker(
    Action<string> displayError,
    Action clearError)
{
    private Action<string> _displayError = displayError;
    private Action _clearError = clearError;

    /// <summary>
    /// Validates all conflicts in the template tree and returns duplicate file paths
    /// </summary>
    public bool ValidateDuplicateInternalFileNames(
        TemplateDisplayTree templateTree,
        out IEnumerable<string> duplicateFilePaths,
        System.Collections.Generic.Dictionary<string, string> nameVarMap = null
    )
    {
        var duplicatePaths = new HashSet<string>();
        CheckConflictsRecursive(templateTree.GetRootTemplate(), duplicatePaths, "", nameVarMap);
        
        if (duplicatePaths.Count <= 0)
        {
            duplicateFilePaths = [];
            return true;
        }
        
        duplicateFilePaths = duplicatePaths
            .OrderBy(GetDepth)
            .ThenBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        
        return false;
    }
    
    private static int GetDepth(string path) =>     
        path.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries).Length;
    
    /// <summary>
    /// Recursively checks for conflicts and collects duplicate names
    /// If duplicate names are found, they are added to the duplicateNames HashSet
    /// Calls all childs of the passed parentDirectory which are also TemplateDirectory
    /// </summary>
    public void CheckConflictsRecursive(TemplateDirectory parentDirectory, HashSet<string> duplicateFilePaths,
        string currentPath = "", System.Collections.Generic.Dictionary<string, string> nameVarMap = null)
    {
        var siblingNames = new HashSet<string>();
        
        var newPath = Path.Join(currentPath, parentDirectory.GetFileNameWithExtension(nameVarMap));
        
        foreach (var templObj in parentDirectory.Content)
        {
            var fileName = templObj.GetFileNameWithExtension(nameVarMap);
            
            if (!siblingNames.Add(fileName))
                duplicateFilePaths.Add(Path.Join(currentPath, fileName));
            
            if (templObj is TemplateDirectory childDir)
                CheckConflictsRecursive(childDir, duplicateFilePaths, newPath, nameVarMap);
        }
    }


    // ------ Helper Methods -------
    /// <summary>
    /// Generates a unique name by auto-incrementing if duplicate exists
    /// </summary>
    public string GetUniqueName(string baseName, TemplateDirectory parentDirectory,
        TemplateObjectType excludeSelf = null,
        System.Collections.Generic.Dictionary<string, string> nameVarMap = null
        )
    {
        var siblingNames = CollectSiblingNames(parentDirectory, excludeSelf, nameVarMap);
        
        var i = 1;
        while (!siblingNames.Contains($"{baseName} ({i})"))
            i++;
        
        return $"{baseName} ({i})";
    }
    
    /// <summary>
    /// Collects all sibling names with extensions from a parent directory
    /// </summary>
    public HashSet<string> CollectSiblingNames(
        TemplateDirectory parentDirectory,
        TemplateObjectType excludeSelf = null,
        System.Collections.Generic.Dictionary<string, string> nameVarMap = null
    )
    {
        var siblingNames = new HashSet<string>();
        
        foreach (var templObj in parentDirectory.Content)
        {
            if (templObj == excludeSelf)
                continue;
            
            siblingNames.Add(templObj.GetFileNameWithExtension(nameVarMap));
        }
        
        return siblingNames;
    }

    /// <summary>
    /// Validates if template instantiation would cause file overwrite conflicts.
    /// Checks external files (outermost layer) against disk and internal template structure for duplicates.
    /// </summary>
    public string[] ValidateInstantiationConflicts(TemplateDisplayTree tree, string basePath,
        System.Collections.Generic.Dictionary<string, string> nameVarMap = null)
    {
        var externalConflicts = CollectConflictingExternalFiles(tree.GetRootTemplate().Content, basePath, nameVarMap);
        ValidateDuplicateInternalFileNames(tree, out var internalConflicts, nameVarMap);

        return [.. internalConflicts, .. externalConflicts];
    }

    /// <summary>
    /// Collects filenames from the outermost template layer that conflict with existing files on disk.
    /// Only checks the root level since nested files don't exist yet during instantiation.
    /// </summary>
    private HashSet<string> CollectConflictingExternalFiles(
        Array<TemplateObjectType> outermostLayer,
        string basePath,
        System.Collections.Generic.Dictionary<string, string> nameVarMap = null)
    {
        var conflictingFileNames = new HashSet<string>();

        foreach (var templateObject in outermostLayer)
        {
            var fileName = templateObject.GetFileNameWithExtension(nameVarMap);
            var fullPath = Path.Join(basePath, fileName);

            if (Path.Exists(fullPath))
                conflictingFileNames.Add(fileName);
        }

        return conflictingFileNames;
    }
}