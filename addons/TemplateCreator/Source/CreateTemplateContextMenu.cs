#if TOOLS
using System.IO;
using Godot;
using Godot.Collections;

namespace Addons.TemplateCreator.Source;

[Tool]
public partial class CreateTemplateContextMenu : EditorContextMenuPlugin
{
    private PopupMenu _popupMenuTemplateOptions;
    private string _selectedPath;
    
    public override void _GetMenuOptions(Dictionary<StringName, Variant> data)
    {
        var paths = (string[])data["selected_files"];
        
        _selectedPath = paths.Length > 0 ? paths[0] : "";
        _selectedPath = ProjectSettings.GlobalizePath(_selectedPath);
        
        // Load Template
        _popupMenuTemplateOptions = new PopupMenu();
        foreach (var name in TemplatesManager.GetAllTemplateNames())
        {
            _popupMenuTemplateOptions.AddItem(name);
            if (_popupMenuTemplateOptions.GetItemCount() > Constants.MaxTemplatePopupMenuOptions)
                break;
        }
        
        if (_popupMenuTemplateOptions.GetItemCount() > 0)
            _popupMenuTemplateOptions.AddSeparator();
        
        _popupMenuTemplateOptions.AddItem(Constants.ShowAllTemplatesOption);

        _popupMenuTemplateOptions.IdPressed += OnMenuTemplateOptionsIdPressed;
        
        var loadTemplateIcon = GD.Load<Texture2D>(Constants.LoadTemplateIconPath);
        AddContextSubmenuItem("Load Template", _popupMenuTemplateOptions, loadTemplateIcon);
        
        // Create new Template
        var createTemplateIcon = GD.Load<Texture2D>(Constants.CreateTemplateIconPath);
        AddContextMenuItem("Create New Template", Callable.From((string[] _) => 
            Utils.Utils.LoadWindow<CreateTemplateWindow>(Constants.CreateTemplateScenePath)), createTemplateIcon);
    }

    private void OnMenuTemplateOptionsIdPressed(long id)
    {
        var requestedOption = _popupMenuTemplateOptions.GetItemText((int)id);
    
        var window = Utils.Utils.LoadWindow<LoadTemplateWindow>(Constants.LoadTemplateScenePath);

        if (requestedOption != Constants.ShowAllTemplatesOption)
        {
            window.SelectTemplate(requestedOption);
        }
        
        var loadPath = Directory.Exists(_selectedPath) ? _selectedPath : Path.GetDirectoryName(_selectedPath);
        window.SetSelectedPath(loadPath);
    }
}
#endif