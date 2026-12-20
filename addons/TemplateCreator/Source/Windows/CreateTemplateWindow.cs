using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Addons.TemplateCreator.Resources;
using Addons.TemplateCreator.Resources.TemplateObjectType;
using Addons.TemplateCreator.Source.Common;
using Godot;

namespace Addons.TemplateCreator.Source;


[Tool]
public partial class CreateTemplateWindow : Window
{
	[Export] public LineEdit TemplateNameEdit;
	[Export] public Control FirstControlNode;
	[Export] public Label ErrorNotificationLabel;
	
	[ExportGroup("StructureTree")]
	[Export] public TemplateDisplayTree TemplateTree;
	[Export] public PopupMenu TreeActionsPopupMenu;
	[Export] public TemplateObjectType[] TemplateFileTypes = [];
	
	[ExportGroup("DetailsPanel")]
	[Export] public LineEdit ItemNameEdit;
	[Export] public LineEdit ExtensionLabel;

	[ExportGroup("Variables")] 
	[Export] public PackedScene VariableChipScene;
	[Export] public HFlowContainer VariableList;
	[Export] public Label VariableCountLabel;
	[Export] public Label VariableEmptyLabel;
	[Export] public ScrollContainer VariablesScroll;

	[ExportGroup("ActionButtons")] 
	[Export] public Button AddFolderButton;
	[Export] public Button RemoveButton;

	[ExportGroup("NavigationButtons")]
	[Export] public Button LoadTemplatesButton;
	[Export] public ConfirmationDialog LoadTemplateConfirmationDialog;
	[Export] public Button SaveButton;
	[Export] public ConfirmationDialog SaveConfirmationDialog;
	[Export] public Button CancelButton;
	[Export] public ConfirmationDialog CancelConfirmationDialog;
	
	//------ FIELDS ------
	private TreeItem _lastSelectedTreeItem;
	
	private TemplateData _pendingSaveTemplateData;
	private DuplicateTracker _duplicateTracker;
	
	private const string TemplateNameAlreadyExistsError = 
		"Template name '{TemplateName}' already exists. Overwrite Template? (This CANNOT be undone)";
	private bool _hasUnsavedChanges;
	
	//------ LIFECYCLE ------
	public override void _Ready()
	{
		Utils.Utils.ApplyEditorTheme(FirstControlNode);
		
		_duplicateTracker = new DuplicateTracker(null, null);
		
		TemplateTree.SetColumnTitle(0, "Tree Preview");
		TemplateTree.SetColumnTitleAlignment(0, HorizontalAlignment.Center);
		
		TemplateTree.Columns = 1;
		
		TemplateTree.GuiInput += OnStructureTreeGuiInput;
		TemplateTree.ItemSelected += OnStructureTreeItemSelected;
		TemplateTree.DraggedItem += OnDraggedItem;
		
		ItemNameEdit.TextChanged += OnItemNameEditTextChanged;
		
		SetupTreeActionPopupMenu();
		TreeActionsPopupMenu.IdPressed += OnTreeActionsPopupMenuIdPressed;
		InitializeRoot();
		
		var folderPopupMenuIndex = Array.FindIndex(TemplateFileTypes, x => x is TemplateDirectory);
		if (folderPopupMenuIndex >= 0)
			AddFolderButton.Pressed += () => { OnTreeActionsPopupMenuIdPressed(folderPopupMenuIndex); };
		else
		{
			AddFolderButton.Disabled = true;
			AddFolderButton.TooltipText = "No folder template configured in TemplateFileTypes";
		}

		LoadTemplatesButton.Pressed += OnLoadTemplatesButton;
		LoadTemplateConfirmationDialog.Confirmed += OpenLoadTemplateWindow;
		SaveConfirmationDialog.Confirmed += SaveTemplate;
		SaveConfirmationDialog.Canceled += ClearPendingSave;
		SaveConfirmationDialog.CloseRequested += ClearPendingSave;
		
		RemoveButton.Pressed += () => OnTreeActionsPopupMenuIdPressed(TemplateFileTypes.Length);
		
		SaveButton.Pressed += OnSaveButtonPressed;
		CloseRequested += OnCloseRequested;
		CancelButton.Pressed += OnCloseRequested;
		CancelConfirmationDialog.Confirmed += QueueFree;
	}

	private void OnCloseRequested()
	{
		if (_hasUnsavedChanges)
		{
			CancelConfirmationDialog.PopupCentered();
			return;
		}
		
		QueueFree();
	}
	
	public void LoadTemplate(TemplateData templateData)
	{
		// Deep clone to avoid modifying the original when saving as a clone
		var rootTemplate = (TemplateRoot)templateData.Root.DuplicateDeep();
		TemplateNameEdit.Text = templateData.Name;
		TemplateTree.BuildEditableTree(rootTemplate);
		UpdateVariableList();
		_hasUnsavedChanges = false;
	}

	//------ UI SETUP ------
	private void SetupTreeActionPopupMenu()
	{
		TreeActionsPopupMenu.Clear();
		foreach (var fileType in TemplateFileTypes)
		{
			TreeActionsPopupMenu.AddItem(fileType.ActionName);
		}
		TreeActionsPopupMenu.AddItem("Remove");
	}

	private void InitializeRoot()
	{
		var rootTemplate = new TemplateRoot();
		TemplateTree.BuildEditableTree(rootTemplate);
		_hasUnsavedChanges = false;
	}

	//------ TREE OPERATIONS ------
	private void OnDraggedItem()
	{
		_hasUnsavedChanges = true;
		CheckAndDisplayDuplicateConflicts();
	}

	private void OnStructureTreeGuiInput(InputEvent @event)
	{
		if (@event is InputEventMouseButton mouseButton && mouseButton.ButtonIndex == MouseButton.Right && mouseButton.Pressed)
		{
			TreeActionsPopupMenu.Popup(new Rect2I((Vector2I)mouseButton.Position, Vector2I.Zero));
		}
	}

	private void OnStructureTreeItemSelected()
	{
		// Root node protection
		var templateObject = TemplateTree.GetTemplateObject(TemplateTree.GetSelected());
		if (templateObject is TemplateRoot)
		{
			ItemNameEdit.Editable = false;
		}
		else
		{
			ItemNameEdit.Editable = true;
		}
		
		if (templateObject is null)
			return;
		
		ExtensionLabel.Text = templateObject.FileExtension;
		ItemNameEdit.Text = templateObject.Name;
	}

	private void OnTreeActionsPopupMenuIdPressed(long id)
	{
		var selectedItem = TemplateTree.GetSelected() ?? TemplateTree.GetRootItem();
		
		if (id == TemplateFileTypes.Length)
		{
			RemoveAction(selectedItem);
			return;
		}
		
		// Add to parent directory
		var parentObject = TemplateTree.GetTemplateObject(selectedItem);
		if (parentObject is null)
			return;
		
		if (parentObject is not TemplateDirectory parentDirectory)
		{
			DisplayError("Cannot add child to non-directory parent.");
			return;
		}
		
		var templateType = TemplateFileTypes[(int)id];
		var newInstance = templateType.CreateInstance();
		
		var error = newInstance.Configure(() =>
		{
			if (!parentDirectory.CanContain(newInstance))
			{
				DisplayError($"Parent doesnt support to contain child of type: {templateType.GetType().Name}. ㄟ( ▔, ▔ )ㄏ");
				return;
			}
			
			// Auto-increment name if duplicate exists
			newInstance.Name = _duplicateTracker.GetUniqueName(newInstance.Name, parentDirectory);
			
			// Modification only done if Configuration successful
			parentDirectory.AddChild(newInstance);
			var newItem = selectedItem.CreateChild();

			newInstance.ConfigureItem(TemplateTree, newItem, []);
			TemplateTree.TryAddTemplateObject(newItem, newInstance);
			UpdateVariableList();
			
			// UI LOGIC
			TemplateTree.SetSelected(newItem, 0);
			ItemNameEdit.GrabFocus();
			ItemNameEdit.SelectAll();
			
			GrabFocus();
			OnStructureTreeItemSelected();
			
			_hasUnsavedChanges = true;
		});
		
		if (!string.IsNullOrEmpty(error))
			DisplayError(error);
	}

	private void RemoveAction(TreeItem selectedItem)
	{
		// Root node protection
		var templateObject = TemplateTree.GetTemplateObject(selectedItem);
		if (templateObject is TemplateRoot)
			return;
		
		var objectToRemove = TemplateTree.GetTemplateObject(selectedItem);
		if (objectToRemove is null)
			return;

		var parentItem = selectedItem.GetParent();
		if (parentItem != null)
		{
			var parentObject = TemplateTree.GetTemplateObject(parentItem);
			if (parentObject is TemplateDirectory parentDirectory)
			{
				parentDirectory.RemoveChild(objectToRemove);
			}
		}
		
		RemoveAllChildrenFromMap(selectedItem);
		selectedItem.GetParent()?.RemoveChild(selectedItem);
		
		UpdateVariableList();
		_hasUnsavedChanges = true;
		
		// Revalidate conflicts after removal to clear error if item was causing conflict
		CheckAndDisplayDuplicateConflicts();
	}

	private void RemoveAllChildrenFromMap(TreeItem item)
	{
		foreach (var child in item.GetChildren())
		{
			if (child.GetChildCount() > 0)
			{
				RemoveAllChildrenFromMap(child);
			}

			TemplateTree.RemoveTemplateObject(child);
		}
	}

	//------ ITEM DETAILS ------
	private void OnItemNameEditTextChanged(string newText)
	{
		var selectedItem = TemplateTree.GetSelected();
		if (selectedItem == null) return;
		
		var templateObject = TemplateTree.GetTemplateObject(selectedItem);
		if (templateObject is TemplateRoot or null)
		{
			return;
		}
		
		templateObject.Name = newText;
		selectedItem.SetText(0, newText + templateObject.FileExtension);
		
		// Check for rename conflicts
		CheckAndDisplayDuplicateConflicts();
		
		UpdateVariableList();
		_hasUnsavedChanges = true;
	}

	//------ VARIABLE MANAGEMENT ------
	private void UpdateVariableList()
	{
		foreach (var child in VariableList.GetChildren())
		{
			VariableList.RemoveChild(child);
			child.QueueFree();
		}
		
		var allVariables = new HashSet<string>();
		var rootTemplate = TemplateTree.GetRootTemplate();
		CollectVariablesFromTemplate(rootTemplate, allVariables);
		
		foreach (var varName in allVariables)
		{
			var chip = VariableChipScene.Instantiate<VariableChip>();
			chip.Display(varName);
			VariableList.AddChild(chip);
		}
		
		VariableCountLabel.Text = allVariables.Count.ToString();
		VariableEmptyLabel.Visible = allVariables.Count == 0;
		VariablesScroll.Visible = allVariables.Count > 0;
	}
	
	private void CollectVariablesFromTemplate(
		TemplateObjectType templateObject, 
		HashSet<string> variables,
		HashSet<TemplateObjectType> visited = null)
	{
		if (templateObject is null)
			return;
		
		visited ??= [];
		if (visited.Contains(templateObject))
			return;
		
		foreach (var varName in templateObject.GetVarNames())
		{
			variables.Add(varName);
		}
		
		if (templateObject is TemplateDirectory directory)
		{
			foreach (var child in directory.Content)
			{
				CollectVariablesFromTemplate(child, variables, visited);
			}
		}
	}

	//------ VALIDATION HELPERS ------
	private bool CheckAndDisplayDuplicateConflicts()
	{
		if (_duplicateTracker.ValidateDuplicateInternalFileNames(TemplateTree, out var duplicateFilePaths))
		{
			ClearError();
			return true;
		}
		
		DisplayError($"Duplicate internal file names found: {string.Join(", ", duplicateFilePaths)}");
		return false;
	}

	//------ SAVE & VALIDATION ------
	private void OnSaveButtonPressed()
	{
		var templateData = new TemplateData();
		
		templateData.Root = TemplateTree.GetRootTemplate();
		templateData.Name = TemplateNameEdit.Text;
		
		HashSet<string> varNames = [];
		CollectVariablesFromTemplate(TemplateTree.GetRootTemplate(), varNames);
		templateData.Vars = varNames.ToArray();
		
		var saveTempName = Utils.Utils.TemplateNameToSaveFileName(templateData.Name);
		
		if (!ValidateNewTemplateData(templateData, out var validationError))
		{
			DisplayError(validationError);
			return;
		}
		
		if (TemplatesManager.GetAllTemplateNames().Contains(templateData.Name))
		{
			_pendingSaveTemplateData = templateData;
			SaveConfirmationDialog.DialogText = TemplateNameAlreadyExistsError.Replace("{TemplateName}", templateData.Name);
			SaveConfirmationDialog.PopupCentered();
			return;
		}
		
		_pendingSaveTemplateData = templateData;
		SaveTemplate();
	}

	private void SaveTemplate()
	{
		var templateData = _pendingSaveTemplateData;
		if (templateData == null)
		{
			DisplayError("Save Requested without pending TemplateData being set");
			return;
		}
		
		var saveTempName = Utils.Utils.TemplateNameToSaveFileName(templateData.Name);
		var savePath = Path.Join(
			Constants.TemplateSavePath,
			Path.ChangeExtension(saveTempName, ".tres")
		);
		
		templateData.TakeOverPath(savePath);
		
		var saverError = ResourceSaver.Save(templateData, savePath);
		if (saverError != Error.Ok)
		{
			DisplayError("Failed to save template to Path: " + savePath +
			             ".\nError: " + saverError);
		}
		else
		{
			DisplaySuccess("Template saved successfully!");
			_hasUnsavedChanges = false;
		}		
		
		EditorInterface.Singleton.GetResourceFilesystem().Scan();
		ClearPendingSave();
	}

	private void ClearPendingSave()
	{
		_pendingSaveTemplateData = null;
	}

	private bool ValidateNewTemplateData(TemplateData templateData, out string error)
	{
		if (string.IsNullOrEmpty(templateData.Name))
		{
			error = "Template name cannot be empty";
			return false;
		}
    
		if (Constants.BlacklistTemplateNames.Contains(templateData.Name))
		{
			error = $"Template name cannot be one of the following: {string.Join(", ", Constants.BlacklistTemplateNames)}";
			return false;
		}
		
		if (templateData.Root.Content.Count == 0)
		{
			error = "Template must contain at least one item";
			return false;
		}
		
		if (!_duplicateTracker.ValidateDuplicateInternalFileNames(TemplateTree, out var duplicateFilePaths))
		{
			error = $"Template has duplicate filenames: {string.Join(", ", duplicateFilePaths)}. Resolve rename conflicts before saving.";
			return false;
		}
    
		error = "";
		return true;
	}

	private void DisplayError(string error)
	{
		ErrorNotificationLabel.AddThemeColorOverride("font_color", Colors.Red);
		ErrorNotificationLabel.Visible = true;
		ErrorNotificationLabel.Text = error;
	}
	
	private void ClearError()
	{
		ErrorNotificationLabel.Visible = false;
	}
	
	private void DisplaySuccess(string message)
	{
		ErrorNotificationLabel.AddThemeColorOverride("font_color", Colors.Green);
		ErrorNotificationLabel.Visible = true;
		ErrorNotificationLabel.Text = message;
	}

	//------ NAVIGATION ------
	private void OnLoadTemplatesButton()
	{
		if (_hasUnsavedChanges)
		{
			LoadTemplateConfirmationDialog.PopupCentered();
			return;
		}

		OpenLoadTemplateWindow();
	}
	
	private void OpenLoadTemplateWindow()
	{
		Utils.Utils.LoadWindow<LoadTemplateWindow>(Constants.LoadTemplateScenePath);
		QueueFree();
	}
}
