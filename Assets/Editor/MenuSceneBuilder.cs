using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;

public class MenuSceneBuilder
{
    static readonly Color DimColor   = new Color(0f, 0f, 0f, 180f / 255f);
    static readonly Color SlotDim    = new Color(0f, 0f, 0f, 160f / 255f);
    static readonly Color StoneColor = new Color(42f / 255f, 42f / 255f, 42f / 255f, 1f);
    static readonly Color BtnNormal  = new Color(61f / 255f, 43f / 255f, 31f / 255f, 1f);
    static readonly Color BtnHover   = new Color(92f / 255f, 61f / 255f, 30f / 255f, 1f);
    static readonly Color BtnPressed = new Color(30f / 255f, 21f / 255f, 16f / 255f, 1f);
    static readonly Color TitleGold  = new Color(200f / 255f, 168f / 255f, 75f / 255f, 1f);
    static readonly Color LabelCream = new Color(232f / 255f, 213f / 255f, 163f / 255f, 1f);

    [MenuItem("Tools/Setup Menu Scene")]
    static void BuildMenuItem()
    {
        var activeScene = SceneManager.GetActiveScene();
        if (activeScene.name != "Menu")
        {
            EditorUtility.DisplayDialog("Wrong Scene",
                "Please open the Menu.unity scene first, then run this tool.", "OK");
            return;
        }
        Build();
    }

    public static void Build()
    {
        // Remove old canvas
        var old = GameObject.Find("MenuCanvas");
        if (old != null) Undo.DestroyObjectImmediate(old);

        // EventSystem
        if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        // Root Canvas
        var canvasGO = new GameObject("MenuCanvas");
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create MenuCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();

        var banner = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/Banner_Horizontal.png");
        var titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset");

        // ── Main Menu Panel ───────────────────────────────────────────
        var mainPanel = MakePanel(canvasGO.transform, "MainMenuPanel");
        MakeDim(mainPanel.transform, DimColor);
        if (banner != null) MakeBanner(mainPanel.transform, banner);
        var titleTMP = MakeTitle(mainPanel.transform, "STORY AND SWORD", TitleGold, 72,
            new Vector2(0f, 0.72f), new Vector2(1f, 0.88f));
        if (titleFont != null) titleTMP.font = titleFont;
        var mainGroup = MakeButtonGroup(mainPanel.transform,
            new Vector2(0.35f, 0.35f), new Vector2(0.65f, 0.65f));
        var playBtn = MakeButton(mainGroup.transform, "PlayButton", "PLAY");
        var loadBtn = MakeButton(mainGroup.transform, "LoadButton", "LOAD");
        var exitBtn = MakeButton(mainGroup.transform, "ExitButton", "EXIT");

        var musicSlider = MakeSlider(mainPanel.transform,
            new Vector2(0.35f, 0.14f), new Vector2(0.65f, 0.22f));

        // ── Load Slot Panel (hidden by default) ───────────────────────
        var slotPanel = MakePanel(canvasGO.transform, "LoadSlotPanel");
        slotPanel.SetActive(false);
        MakeDim(slotPanel.transform, new Color(0f, 0f, 0f, 160f / 255f));
        MakeCenteredBox(slotPanel.transform, "StonePanel", StoneColor, new Vector2(520, 360));
        MakeTitle(slotPanel.transform, "SELECT SLOT", TitleGold, 44,
            new Vector2(0.28f, 0.635f), new Vector2(0.72f, 0.705f));

        var slotGroup = MakeButtonGroup(slotPanel.transform,
            new Vector2(0.32f, 0.47f), new Vector2(0.68f, 0.63f));
        var slot1Btn = MakeButton(slotGroup.transform, "Slot1Button", "SLOT 1  [EMPTY]");
        var slot2Btn = MakeButton(slotGroup.transform, "Slot2Button", "SLOT 2  [EMPTY]");
        var slot3Btn = MakeButton(slotGroup.transform, "Slot3Button", "SLOT 3  [EMPTY]");

        var cancelGroup = MakeButtonGroup(slotPanel.transform,
            new Vector2(0.38f, 0.35f), new Vector2(0.62f, 0.45f));
        var cancelBtn = MakeButton(cancelGroup.transform, "CancelButton", "CANCEL");

        // ── MenuSceneController ───────────────────────────────────────
        var ctrl = mainPanel.AddComponent<MenuSceneController>();
        SetField(ctrl, "loadButton",  loadBtn.GetComponent<Button>());
        SetField(ctrl, "musicSlider", musicSlider.GetComponent<Slider>());
        SetField(ctrl, "saveSlotPanel", slotPanel);

        Wire(playBtn, ctrl, "OnPlayClicked");
        Wire(loadBtn, ctrl, "OnLoadClicked");
        Wire(exitBtn, ctrl, "OnExitClicked");
        WireSlider(musicSlider.GetComponent<Slider>(), ctrl, "OnMusicVolumeChanged");

        Wire(slot1Btn, ctrl, "OnLoadSlot1");
        Wire(slot2Btn, ctrl, "OnLoadSlot2");
        Wire(slot3Btn, ctrl, "OnLoadSlot3");
        Wire(cancelBtn, ctrl, "OnCancelLoad");

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[MenuSceneBuilder] Done — press Ctrl+S to save the Menu scene.");
        Selection.activeGameObject = canvasGO;
    }

    // ── Helpers (same style as MenuHierarchyBuilder) ──────────────────

    static GameObject MakePanel(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Stretch(go.AddComponent<RectTransform>());
        return go;
    }

    static void MakeDim(Transform parent, Color color)
    {
        var go = new GameObject("BackgroundDim");
        go.transform.SetParent(parent, false);
        Stretch(go.AddComponent<RectTransform>());
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    static void MakeBanner(Transform parent, Sprite sprite)
    {
        var go = new GameObject("BannerImage");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 310f);
        rt.sizeDelta = new Vector2(-768f, 152f);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
    }

    static TextMeshProUGUI MakeTitle(Transform parent, string text, Color color, float size,
                           Vector2 anchorMin, Vector2 anchorMax)
    {
        var go = new GameObject("TitleText");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.color = color;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    static GameObject MakeButtonGroup(Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        var go = new GameObject("ButtonGroup");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var vlg = go.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 12;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        go.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return go;
    }

    static GameObject MakeButton(Transform parent, string name, string label)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0, 55);

        var img = go.AddComponent<Image>();
        img.color = BtnNormal;

        var btn = go.AddComponent<Button>();
        var cols = btn.colors;
        cols.normalColor      = BtnNormal;
        cols.highlightedColor = BtnHover;
        cols.pressedColor     = BtnPressed;
        cols.selectedColor    = BtnNormal;
        btn.colors = cols;

        var labelGO = new GameObject("Text");
        labelGO.transform.SetParent(go.transform, false);
        Stretch(labelGO.AddComponent<RectTransform>());
        var tmp = labelGO.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.color = LabelCream;
        tmp.fontSize = 28;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.characterSpacing = 2;

        return go;
    }

    static void MakeCenteredBox(Transform parent, string name, Color color, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    static GameObject MakeSlider(Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        var go = new GameObject("MusicSlider");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        var bg = new GameObject("Background");
        bg.transform.SetParent(go.transform, false);
        var bgRT = bg.AddComponent<RectTransform>();
        bgRT.anchorMin = new Vector2(0f, 0.25f);
        bgRT.anchorMax = new Vector2(1f, 0.75f);
        bgRT.offsetMin = bgRT.offsetMax = Vector2.zero;
        bg.AddComponent<Image>().color = new Color(0.2f, 0.2f, 0.2f, 1f);

        var fill = new GameObject("Fill");
        fill.transform.SetParent(go.transform, false);
        var fillRT = fill.AddComponent<RectTransform>();
        fillRT.anchorMin = new Vector2(0f, 0.25f);
        fillRT.anchorMax = new Vector2(0.5f, 0.75f);
        fillRT.offsetMin = fillRT.offsetMax = Vector2.zero;
        fill.AddComponent<Image>().color = TitleGold;

        var handle = new GameObject("Handle");
        handle.transform.SetParent(go.transform, false);
        var handleRT = handle.AddComponent<RectTransform>();
        handleRT.anchorMin = handleRT.anchorMax = new Vector2(0.5f, 0.5f);
        handleRT.sizeDelta = new Vector2(20, 32);
        handle.AddComponent<Image>().color = LabelCream;

        var slider = go.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.5f;
        slider.fillRect = fillRT;
        slider.handleRect = handleRT;
        slider.targetGraphic = handle.GetComponent<Image>();

        var label = new GameObject("Label");
        label.transform.SetParent(parent, false);
        var labelRT = label.AddComponent<RectTransform>();
        labelRT.anchorMin = new Vector2(anchorMin.x, anchorMax.y);
        labelRT.anchorMax = new Vector2(anchorMax.x, anchorMax.y + 0.06f);
        labelRT.offsetMin = labelRT.offsetMax = Vector2.zero;
        var tmp = label.AddComponent<TextMeshProUGUI>();
        tmp.text = "MUSIC VOLUME";
        tmp.color = LabelCream;
        tmp.fontSize = 20;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        return go;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void SetField(MonoBehaviour target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }

    static void Wire(GameObject btnGO, MonoBehaviour target, string methodName)
    {
        var btn = btnGO.GetComponent<Button>();
        if (btn == null) return;
        var method = target.GetType().GetMethod(methodName,
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (method == null) return;
        var action = (UnityAction)System.Delegate.CreateDelegate(typeof(UnityAction), target, method);
        UnityEventTools.AddPersistentListener(btn.onClick, action);
    }

    static void WireSlider(Slider slider, MonoBehaviour target, string methodName)
    {
        if (slider == null) return;
        var method = target.GetType().GetMethod(methodName,
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (method == null) return;
        var action = (UnityAction<float>)System.Delegate.CreateDelegate(typeof(UnityAction<float>), target, method);
        UnityEventTools.AddPersistentListener(slider.onValueChanged, action);
    }
}
