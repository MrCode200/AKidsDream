#if TOOLS
using Godot;

namespace Addons.TemplateCreator.Source;

[Tool]
public partial class CreateTemplateContextMenu : EditorContextMenuPlugin
{
    private PopupMenu _popupMenuTemplateOptions;
    
    public override void _PopupMenu(string[] paths)
    {
        // Load Template
        _popupMenuTemplateOptions = new PopupMenu();
        foreach (var name in TemplatesManager.GetAllTemplateNames())
        {
            _popupMenuTemplateOptions.AddItem(name);
        }
        _popupMenuTemplateOptions.AddSeparator();
        _popupMenuTemplateOptions.AddItem(Constants.ShowAllTemplatesOption);

        _popupMenuTemplateOptions.IdPressed += OnMenuTemplateOptionsIdPressed;
        
        AddContextSubmenuItem("Load Template", _popupMenuTemplateOptions);
        
        // Create new Template
        var createTemplateIcon = GD.Load<Texture2D>(Constants.CreateTemplateIconPath);
        AddContextMenuItem("Create New Template", 
            Callable.From(OpenCreateNewTemplateWindow), createTemplateIcon);
    }

    private void OnMenuTemplateOptionsIdPressed(long id)
    {
        var requestedOption = _popupMenuTemplateOptions.GetItemText((int)id);
        if (requestedOption == Constants.ShowAllTemplatesOption)
        {
            LoadWindow(Constants.LoadTemplateScenePath);
            return;
        }
        
        TemplatesManager.LoadTemplate(requestedOption);
    }

    private void OpenCreateNewTemplateWindow() => LoadWindow(Constants.CreateTemplateScenePath);

    private void LoadWindow(string windowScenePath)
    {
        var scene = GD.Load<PackedScene>(windowScenePath);
        var window = scene.Instantiate<CreateTemplateWindow>();
        EditorInterface.Singleton.PopupDialogCentered(window);
    }
}
#endif