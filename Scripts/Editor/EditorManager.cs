using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Central orchestrator for the Editor scene.
/// Initialises all sub-systems and wires them together.
/// Attach to an "EditorManager" GameObject in EditorScene.
/// </summary>
public class EditorManager : MonoBehaviour
{
    public static EditorManager Instance { get; private set; }

    [Header("Sub-systems")]
    public BoardManager            boardManager;
    public ComponentPlacer         componentPlacer;
    public ConnectionManager       connectionManager;
    public SelectionManager        selectionManager;
    public EditorCameraController  cameraController;

    [Header("AI Systems")]
    public RouteBuilderAI          routeBuilderAI;
    public SimulationManager       simulationManager;
    public GNNOptimizer            gnnOptimizer;

    [Header("UI")]
    public SM_EditorHUD            editorUI;

    [Header("Registry")]
    public ComponentRegistry       componentRegistry;

    public ChipProject CurrentProject { get; private set; }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        CurrentProject = EditorContext.CurrentProject
            ?? new ChipProject(EditorContext.SelectedTemplate?.displayName ?? "Blank", EditorContext.SelectedTemplate?.template ?? ChipTemplate.Blank);
        EditorContext.CurrentProject = CurrentProject;

        boardManager.Initialize(CurrentProject.boardSize);

        if (CurrentProject.template != ChipTemplate.Blank && CurrentProject.components.Count == 0)
            TemplateLoader.LoadTemplate(CurrentProject, componentRegistry);

        SceneBuilder.RebuildScene(CurrentProject, componentRegistry, componentPlacer);
        editorUI.Initialize(this);
    }

    public void TriggerBuildAndOptimize() => StartCoroutine(routeBuilderAI.BuildRoutesCoroutine(CurrentProject));
    public void TriggerRunSimulation(SimulationParameters p) => StartCoroutine(simulationManager.RunSimulationCoroutine(CurrentProject, p));

    public void SaveProject()
    {
        ProjectSaveLoad.Save(CurrentProject);
        editorUI.ShowToast("Project saved.", SMDesign.Color.StatusGreen);
    }

    public void BackToMenu() { SaveProject(); SceneManager.LoadScene("MainMenuScene"); }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) selectionManager.DeselectAll();
        if ((Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.LeftCommand)) && Input.GetKeyDown(KeyCode.S))
            SaveProject();
    }
}
