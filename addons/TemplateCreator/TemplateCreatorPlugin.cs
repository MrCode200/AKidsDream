#if TOOLS
using Addons.TemplateCreator.Source;
using Godot;

namespace Addons.TemplateCreator;

[Tool]
public partial class TemplateCreatorPlugin : EditorPlugin
{
    private CreateTemplateContextMenu _menu;
    
    public override void _EnterTree()
    {
        _menu = new CreateTemplateContextMenu();
        AddContextMenuPlugin(EditorContextMenuPlugin.ContextMenuSlot.Filesystem, _menu);
    }

    public override void _Ready()
    {
        TemplatesManager.ValidateTemplates();
    }

    public override void _ExitTree()
    {
        if (_menu is null)
            return;
        
        RemoveContextMenuPlugin(_menu);
        _menu = null;
    }
}
#endif