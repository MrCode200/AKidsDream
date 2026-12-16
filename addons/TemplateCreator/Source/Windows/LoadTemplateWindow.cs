using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Addons.TemplateCreator.Resources;
using Addons.TemplateCreator.Resources.TemplateObjectType;
using Godot;
using Godot.Collections;

namespace Addons.TemplateCreator.Source;

[Tool]
public partial class LoadTemplateWindow : Window
{
    [ExportGroup("Header")] [Export] public Label TemplateNameLabel;
    [Export] public Label ErrorNotificationLabel;

    [ExportGroup("TemplatesCard")] [Export]
    public LineEdit SearchEdit;

    [Export] public ItemList TemplateList;

    [ExportGroup("Preview")] [Export] public TemplateDisplayTree TemplateTree;

    [ExportGroup("Variables")] [Export] public PanelContainer FilledColorBadge;
    [Export] public Label VarFilledCountLabel;
    [Export] public Button ClearAllVariablesButton;
    [Export] public ProgressBar FilledVariableProgressBar;
    [Export] public VBoxContainer VariableRowContainer;
    [Export] public Label NoVariablesLabel;
    [Export] public PackedScene VariableInputContainer;

    [ExportGroup("PathInfo")] [Export] public LineEdit SavePathEdit;
    [Export] public Button BrowseSavePathButton;
    [Export] public EditorFileDialog SavePathDialog;

    [ExportGroup("ActionButtons")] [Export]
    public Button DeleteTemplateButton;
    [Export] public ConfirmationDialog DeleteConfirmationDialog;
    [Export] public Button CreateNewButton;
    [Export] public Button EditCloneTemplateButton;
    [Export] public Button LoadTemplateButton;
    [Export] public ConfirmationDialog LoadConfirmationDialog;
    [Export] public Button CancelButton;

    private TemplateData _selectedTemplate;
    private readonly System.Collections.Generic.Dictionary<string, string> _filledVarNameMap = [];

    private const string DeleteTemplateConfirmationText 
        = "Are you sure you want to delete the selected Template: '{templateName}' (´･ω･`)?";

    //------ LIFECYCLE ------
    public override void _Ready()
    {
        FillTemplateList();

        SearchEdit.TextChanged += OnSearchTextChanged;
        TemplateList.ItemSelected += OnTemplateItemSelected;

        BrowseSavePathButton.Pressed += OnBrowseSavePathButtonPressed;
        SavePathDialog.DirSelected += OnDirSelected;

        CreateNewButton.Pressed += OnCreateNewButtonPressed;
        EditCloneTemplateButton.Pressed += OnEditCloneTemplateButtonPressed;
        LoadTemplateButton.Pressed += OnLoadTemplateButtonPressed;
        LoadConfirmationDialog.Confirmed += LoadTemplate;
        DeleteTemplateButton.Pressed += OnDeleteTemplateButtonPressed;
        DeleteConfirmationDialog.Confirmed += DeleteSelectedTemplate;

        CloseRequested += OnCloseRequested;
        CancelButton.Pressed += OnCloseRequested;
    }

    private void OnCloseRequested()
    {
        QueueFree();
    }

    //------ ERROR DISPLAY ------
    private void DisplayError(string error)
    {
        ErrorNotificationLabel.AddThemeColorOverride("font_color", Colors.Red);
        ErrorNotificationLabel.Visible = true;
        ErrorNotificationLabel.Text = error;
    }

    private void DisplaySuccess(string message)
    {
        ErrorNotificationLabel.AddThemeColorOverride("font_color", Colors.Green);
        ErrorNotificationLabel.Visible = true;
        ErrorNotificationLabel.Text = message;
    }

    //------ TEMPLATE LIST MANAGEMENT ------
    private void FillTemplateList(string filter = "")
    {
        TemplateList.Clear();
        foreach (var name in TemplatesManager.GetAllTemplateNames())
        {
            if (name.Contains(filter))
                TemplateList.AddItem(name);
        }
    }

    private void OnSearchTextChanged(string newText)
    {
        FillTemplateList(newText);
    }

    private void OnTemplateItemSelected(long index)
    {
        var templateName = TemplateList.GetItemText((int)index);
        SelectTemplate(templateName);
    }

    public void SelectTemplate(string templateName)
    {
        if (templateName == _selectedTemplate?.Name) 
            return;
        
        DeleteTemplateButton.Disabled = false;
        EditCloneTemplateButton.Disabled = false;
        LoadTemplateButton.Disabled = false;
        
        // Reset Error Notification when new Template Tab opened
        ErrorNotificationLabel.Hide();
        
        var templateIdInList = GetItemIndexByName(TemplateList, templateName);
        if (templateIdInList >= 0)
            TemplateList.Select(templateIdInList);

        _selectedTemplate = TemplatesManager.GetTemplateFromName(templateName);
        if (_selectedTemplate == null)
        {
            DisplayError($"Couldn't load template '{templateName}'. " +
                         $"Template not found under: " +
                         $"{Path.Join(Constants.TemplateSavePath, Utils.Utils.TemplateNameToSaveFileName(templateName))}");
            return;
        }

        TemplateTree.BuildPreviewTree(_selectedTemplate, _filledVarNameMap);
        PopulateVariableList(_selectedTemplate);
    }
    
    private void UnselectCurrentTemplate()
    {
        TemplateList.Deselect(GetItemIndexByName(TemplateList, _selectedTemplate.Name));
        DeleteTemplateButton.Disabled = true;
        EditCloneTemplateButton.Disabled = true;
        LoadTemplateButton.Disabled = true;
        TemplateTree.Clear();
    }

    //------ VARIABE LOGIC ------
    private void PopulateVariableList(TemplateData templateData)
    {
        foreach (var child in VariableRowContainer.GetChildren())
            child.QueueFree();

        foreach (var varName in templateData.Vars)
        {
            var varInput = VariableInputContainer.Instantiate<VariableInput>();
            varInput.Init(varName);
            varInput.ValueEdit.TextChanged += (newValue) => OnVariableInputChanged(varInput, varName, newValue);
            VariableRowContainer.AddChild(varInput);
        }

        UpdateVariablesUI(0, templateData.Vars.Length);
        _filledVarNameMap.Clear();
    }

    private void OnVariableInputChanged(VariableInput varInput, string varName, string inputValue)
    {
        inputValue = inputValue.TrimStart();
        var commonInvalidChars = new[] { '"', '<', '>', ':', '|', '?', '*', '/', '\\' };
        var allInvalidChars = Path.GetInvalidFileNameChars();
        
        var invalidChar = inputValue.FirstOrDefault(c => allInvalidChars.Contains(c));
        
        if (invalidChar != 0)
        {
            var errorMsg = $"File Name cannot contain: {string.Join(", ", commonInvalidChars)}";
            if (!commonInvalidChars.Contains(invalidChar))
                errorMsg += $" (and: '{invalidChar}')";
            varInput.SetError(errorMsg);
            return;
        }       
        else
            varInput.ClearError();
        
        if (string.IsNullOrEmpty(inputValue))
            _filledVarNameMap.Remove(varName);
        else
            _filledVarNameMap[varName] = inputValue;
        
        UpdateVariablesUI(_filledVarNameMap.Count, _selectedTemplate.Vars.Length);
        TemplateTree.BuildPreviewTree(_selectedTemplate, _filledVarNameMap);
    }
    
    private void UpdateVariablesUI(int filledCount, int totalCount)
    {
        VarFilledCountLabel.Text = $"{filledCount} / {totalCount}";

        if (totalCount > 0)
            FilledVariableProgressBar.Value = (float)filledCount / totalCount;
        else
            FilledVariableProgressBar.Value = 0;
        
        if (filledCount == 0 && totalCount > 0)
            FilledColorBadge.Modulate = new Color(0.9f, 0.4f, 0.4f); // Soft red
        else if (filledCount < totalCount)
            FilledColorBadge.Modulate = new Color(0.95f, 0.75f, 0.3f); // Soft amber
        else
            FilledColorBadge.Modulate = new Color(0.5f, 0.85f, 0.5f); // Soft green
    }

    //------ PATH ------
    public void SetSelectedPath(string path) => OnDirSelected(ProjectSettings.GlobalizePath(path));

    private void OnBrowseSavePathButtonPressed()
    {
        if (!string.IsNullOrEmpty(SavePathEdit.Text) &&
            Path.Exists(ProjectSettings.GlobalizePath(SavePathEdit.Text)))
            SavePathDialog.CurrentDir = SavePathEdit.Text;

        SavePathDialog.PopupCentered();
    }

    private void OnDirSelected(string globalPath)
    {
        if (!Path.Exists(globalPath))
        {
            DisplayError("Selected path does not exist (/▽＼)");
            return;
        }

        SavePathEdit.Text = globalPath;
    }

    //------ ACTIONS ------
    public void OnDeleteTemplateButtonPressed()
    {
        DeleteConfirmationDialog.SetText(
            DeleteTemplateConfirmationText.Replace("{templateName}", _selectedTemplate.Name)
        );
        DeleteConfirmationDialog.PopupCentered();
    }

    public void DeleteSelectedTemplate()
    {
        var success = TemplatesManager.DeleteTemplate(_selectedTemplate.Name);
        if (!success)
            DisplayError("Failed to delete template. 〒▽〒");
        
        UnselectCurrentTemplate();
        FillTemplateList();
    }
    
    private void OnCreateNewButtonPressed()
    {
        Utils.Utils.LoadWindow<CreateTemplateWindow>(Constants.CreateTemplateScenePath); 
        QueueFree();
    }

    private void OnEditCloneTemplateButtonPressed()
    {
        var window = Utils.Utils.LoadWindow<CreateTemplateWindow>(Constants.CreateTemplateScenePath);
        window.LoadTemplate(_selectedTemplate);
        
        QueueFree();
    }
    
    // ------ VALIDATION ------
    public void OnLoadTemplateButtonPressed()
    {
        List<string> warnings = [];
        List<string> errors = [];
        if (_filledVarNameMap.Values.Count != _selectedTemplate.Vars.Length)
            warnings.Add("Not all Variables filled ＼（〇_ｏ）／");
        
        if (!Path.Exists(ProjectSettings.GlobalizePath(SavePathEdit.Text)))
            errors.Add("Save path does not exist. Select a valid path. >:(");
            
        var dups = ValidateDuplicateFiles();
        if (dups.Length > 0)
            errors.Add($"Duplicate files/directories found: {string.Join(", ", dups)}");
        
        if (errors.Count > 0)
        {
            DisplayError(string.Join("\n", errors));
            return;
        }

        if (warnings.Count > 0)
        {
            LoadConfirmationDialog.DialogText = string.Join("\n", warnings);
            LoadConfirmationDialog.PopupCentered();
            return;
        }

        LoadTemplate();
    }

    public void LoadTemplate()
    {
        try
        {
            TemplatesManager.LoadTemplate(_selectedTemplate, SavePathEdit.Text, _filledVarNameMap);
        }
        catch (Exception ex)
        {
            DisplayError($"Failed to load Template: {_selectedTemplate.Name}\n{ex.Message}");
            return;
        }
        
        DisplaySuccess($"Loaded Template '{_selectedTemplate.Name}' successfully!:)");
        EditorInterface.Singleton.GetResourceFilesystem().Scan();
    }
    
    private string[] ValidateDuplicateFiles()
    {
        var globalPath = SavePathEdit.Text;

        var existingFiles = new HashSet<string>();
        CollectDuplicateFiles(_selectedTemplate.Root.Content, globalPath, existingFiles);

        return [.. existingFiles];
    }

    private void CollectDuplicateFiles(Array<TemplateObjectType> templateObjects, string basePath, HashSet<string> existingFiles)
    {
        foreach (var templObj in templateObjects)
        {
            var fileName = templObj.GetFileNameWithExtension(true, _filledVarNameMap);
            var fullPath = Path.Join(basePath, fileName);

            if (Path.Exists(fullPath))
                existingFiles.Add(fileName); // CHECK: Why prints here without .tres ?

            if (templObj is TemplateDirectory templDir)
                CollectDuplicateFiles(templDir.Content, fullPath, existingFiles);
        }
    }
    
    // ------ UTILS -------
    private static int GetItemIndexByName(ItemList itemList, string name)
    {
        for (int i = 0; i < itemList.ItemCount; i++)
        {
            if (itemList.GetItemText(i) == name)
            {
                return i;
            }
        }

        return -1;
    }
}