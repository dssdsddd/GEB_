using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StartMenu : MonoBehaviour
{
    [SerializeField] private string title = "Good Rock";
    private const string Stage1Path = "Assets/Scenes/Stage1.unity";

    private void Start()
    {
        SceneManager.sceneLoaded += PrepareBackground;
        SceneManager.LoadSceneAsync(Stage1Path, LoadSceneMode.Additive);
    }

    private void OnDestroy() => SceneManager.sceneLoaded -= PrepareBackground;

    // sceneLoaded runs before gameplay Start methods and the first Update.
    private void PrepareBackground(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Additive || scene.path != Stage1Path)
            return;

        SceneManager.sceneLoaded -= PrepareBackground;
        SceneManager.SetActiveScene(scene);
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (StageController controller in root.GetComponentsInChildren<StageController>(true))
                controller.enabled = false;
            foreach (StageHud hud in root.GetComponentsInChildren<StageHud>(true))
                hud.gameObject.SetActive(false);
            foreach (Player player in root.GetComponentsInChildren<Player>(true))
                player.enabled = false;
            foreach (EnemyA enemy in root.GetComponentsInChildren<EnemyA>(true))
                enemy.enabled = false;
        }

        BuildMenu();
    }

    private Button first;
    private Button second;
    private Button pressed;

    // Handle mouse clicks even if the UI action map does not forward pointer events.
    private void LateUpdate()
    {
        var mouse = Mouse.current;
        if (loading || first == null || mouse == null)
            return;

        var position = mouse.position.ReadValue();
        if (mouse.leftButton.wasPressedThisFrame)
            pressed = ButtonAt(position);

        if (mouse.leftButton.wasReleasedThisFrame)
        {
            if (pressed != null && pressed == ButtonAt(position) && pressed.IsInteractable())
                pressed.onClick.Invoke();
            pressed = null;
        }
    }

    private Button ButtonAt(Vector2 position)
    {
        if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)first.transform, position))
            return first;
        return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)second.transform, position)
            ? second : null;
    }

    private void BuildMenu()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        events.transform.SetParent(transform, false);
        var canvas = new GameObject("Title", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.transform.SetParent(transform, false);
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 1;

        var shade = Element<Image>(canvas.transform, "Shade", 0, Vector2.zero);
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.raycastTarget = false;
        shade.color = new Color32(7, 23, 40, 100);

        var heading = Label(canvas.transform, title, 125, 126);
        var shadow = heading.gameObject.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(0, -6);
        shadow.effectColor = new Color32(8, 32, 48, 200);
        Element<Image>(canvas.transform, "Underline", 42, new Vector2(80, 5)).color =
            new Color32(255, 205, 78, 255);

        first = StageButton(canvas.transform, "STAGE 1", -48, LoadStage1);
        second = StageButton(canvas.transform, "STAGE 2", -140, LoadStage2);
        events.GetComponent<EventSystem>().SetSelectedGameObject(first.gameObject);
    }

    private static T Element<T>(Transform parent, string name, float y, Vector2 size) where T : Graphic
    {
        var item = new GameObject(name, typeof(RectTransform), typeof(T));
        var graphic = item.GetComponent<T>();
        var rect = graphic.rectTransform;
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(0, y);
        return graphic;
    }

    private static Text Label(Transform parent, string value, float y, int size)
    {
        var label = Element<Text>(parent, value, y, new Vector2(960, size * 1.6f));
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontStyle = FontStyle.Bold;
        label.fontSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.text = value;
        label.raycastTarget = false;
        return label;
    }

    private static Button StageButton(Transform parent, string caption, float y, UnityAction action)
    {
        var background = Element<Image>(parent, caption, y, new Vector2(320, 74));
        var button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        var colors = button.colors;
        colors.normalColor = new Color32(248, 249, 241, 245);
        colors.highlightedColor = colors.selectedColor = new Color32(255, 205, 78, 255);
        colors.pressedColor = new Color32(239, 159, 43, 255);
        button.colors = colors;
        Label(background.transform, caption, 0, 30).color = new Color32(14, 40, 56, 255);
        button.onClick.AddListener(action);
        return button;
    }

    private bool loading;

    public void LoadStage1() => LoadStage(Stage1Path);

    public void LoadStage2() => LoadStage("Assets/Scenes/Stage2.unity");

    private void LoadStage(string scenePath)
    {
        if (loading)
            return;

        int sceneIndex = SceneUtility.GetBuildIndexByScenePath(scenePath);
        if (sceneIndex < 0)
        {
            Debug.LogError($"Cannot open {scenePath}. Enable it in the active Scene List.", this);
            return;
        }

        loading = SceneManager.LoadSceneAsync(sceneIndex) != null;
    }
}
