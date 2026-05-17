using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;

public class MenuHierarchyBuilder
{
    static readonly Color DimColor    = new Color(0f, 0f, 0f, 180f / 255f);
    static readonly Color PauseDim    = new Color(0f, 0f, 0f, 140f / 255f);
    static readonly Color GameOverDim = new Color(0f, 0f, 0f, 200f / 255f);
    static readonly Color SlotDim     = new Color(0f, 0f, 0f, 160f / 255f);
    static readonly Color StoneColor  = new Color(42f / 255f, 42f / 255f, 42f / 255f, 1f);
    static readonly Color BtnNormal   = new Color(61f / 255f, 43f / 255f, 31f / 255f, 1f);
    static readonly Color BtnHover    = new Color(92f / 255f, 61f / 255f, 30f / 255f, 1f);
    static readonly Color BtnPressed  = new Color(30f / 255f, 21f / 255f, 16f / 255f, 1f);
    static readonly Color TitleGold   = new Color(200f / 255f, 168f / 255f, 75f / 255f, 1f);
    static readonly Color DeadRed     = new Color(139f / 255f, 0f, 0f, 1f);
    static readonly Color LabelCream  = new Color(232f / 255f, 213f / 255f, 163f / 255f, 1f);
    static readonly Color DeleteNormal = new Color(0.18f, 0.18f, 0.18f, 1f);

    [MenuItem("Tools/Build Menu Hierarchy")]
    static void BuildMenuItem() => Build();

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

        // ── Main Menu ────────────────────────────────────────────────
        var mainPanel = MakePanel(canvasGO.transform, "MainMenuPanel");
        MakeDim(mainPanel.transform, DimColor);
        if (banner != null) MakeBanner(mainPanel.transform, banner);
        MakeTitle(mainPanel.transform, "STORY AND SWORD", TitleGold, 72,
            new Vector2(0f, 0.72f), new Vector2(1f, 0.88f));
        var mainGroup = MakeButtonGroup(mainPanel.transform,
            new Vector2(0.35f, 0.35f), new Vector2(0.65f, 0.65f));
        var playBtn = MakeButton(mainGroup.transform, "PlayButton", "PLAY");
        var loadBtn = MakeButton(mainGroup.transform, "LoadButton", "LOAD");
        var exitBtn = MakeButton(mainGroup.transform, "ExitButton", "EXIT");

        var mainCtrl = mainPanel.AddComponent<MainMenuController>();
        SetField(mainCtrl, "loadButton", loadBtn.GetComponent<Button>());
        Wire(playBtn, mainCtrl, "OnPlayClicked");
        Wire(loadBtn, mainCtrl, "OnLoadClicked");
        Wire(exitBtn, mainCtrl, "OnExitClicked");

        // ── Pause Menu ───────────────────────────────────────────────
        var pausePanel = MakePanel(canvasGO.transform, "PauseMenuPanel");
        pausePanel.SetActive(false);
        MakeDim(pausePanel.transform, PauseDim);
        MakeCenteredBox(pausePanel.transform, "StonePanel", StoneColor, new Vector2(420, 520));
        MakeTitle(pausePanel.transform, "PAUSED", TitleGold, 60,
            new Vector2(0.25f, 0.63f), new Vector2(0.75f, 0.73f));
        var pauseGroup = MakeButtonGroup(pausePanel.transform,
            new Vector2(0.35f, 0.28f), new Vector2(0.65f, 0.62f));
        var resumeBtn   = MakeButton(pauseGroup.transform, "ResumeButton",  "RESUME");
        var saveBtn     = MakeButton(pauseGroup.transform, "SaveButton",    "SAVE");
        var pLoadBtn    = MakeButton(pauseGroup.transform, "LoadButton",    "LOAD");
        var exitMainBtn = MakeButton(pauseGroup.transform, "ExitToMainBtn", "MAIN MENU");

        var musicSlider = MakeSlider(pausePanel.transform,
            new Vector2(0.3f, 0.18f), new Vector2(0.7f, 0.26f));

        var pauseCtrl = pausePanel.AddComponent<PauseMenuController>();
        SetField(pauseCtrl, "loadButton",      pLoadBtn.GetComponent<Button>());
        SetField(pauseCtrl, "pauseMenuPanel",  pausePanel);
        SetField(pauseCtrl, "musicSlider",     musicSlider.GetComponent<Slider>());
        Wire(resumeBtn,   pauseCtrl, "OnResumeClicked");
        Wire(saveBtn,     pauseCtrl, "OnSaveClicked");
        Wire(pLoadBtn,    pauseCtrl, "OnLoadClicked");
        Wire(exitMainBtn, pauseCtrl, "OnExitToMainClicked");
        WireSlider(musicSlider.GetComponent<Slider>(), pauseCtrl, "OnMusicVolumeChanged");

        // ── HUD ──────────────────────────────────────────────────────
        var hudPanel = MakePanel(canvasGO.transform, "GameHUDPanel");
        hudPanel.SetActive(false);

        // Health Bar
        MakeHealthBar(hudPanel.transform);

        // Quest Log (child of HUD)
        var questLogPanel = MakeQuestLogPanel(hudPanel.transform);
        var questLogUI = hudPanel.AddComponent<QuestLogUI>();
        SetField(questLogUI, "panel",         questLogPanel);
        SetField(questLogUI, "activeText",    questLogPanel.transform.Find("ActiveText").GetComponent<TextMeshProUGUI>());
        SetField(questLogUI, "completedText", questLogPanel.transform.Find("CompletedText").GetComponent<TextMeshProUGUI>());

        // ── Notification ─────────────────────────────────────────────
        var notifGO = new GameObject("NotificationText");
        notifGO.transform.SetParent(canvasGO.transform, false);
        var notifRT = notifGO.AddComponent<RectTransform>();
        notifRT.anchorMin = new Vector2(0.2f, 0.08f);
        notifRT.anchorMax = new Vector2(0.8f, 0.18f);
        notifRT.offsetMin = notifRT.offsetMax = Vector2.zero;
        var notifTMP = notifGO.AddComponent<TextMeshProUGUI>();
        notifTMP.text = "";
        notifTMP.color = new Color(200f / 255f, 168f / 255f, 75f / 255f, 0f);
        notifTMP.fontSize = 36;
        notifTMP.fontStyle = FontStyles.Bold;
        notifTMP.alignment = TextAlignmentOptions.Center;
        notifTMP.raycastTarget = false;

        // ── Game Over ────────────────────────────────────────────────
        var goPanel = MakePanel(canvasGO.transform, "GameOverPanel");
        goPanel.SetActive(false);
        MakeDim(goPanel.transform, GameOverDim);
        MakeCenteredBox(goPanel.transform, "StonePanel", StoneColor, new Vector2(420, 340));
        MakeTitle(goPanel.transform, "YOU DIED", DeadRed, 72,
            new Vector2(0.25f, 0.55f), new Vector2(0.75f, 0.68f));
        var goGroup = MakeButtonGroup(goPanel.transform,
            new Vector2(0.35f, 0.38f), new Vector2(0.65f, 0.54f));
        var goLoad = MakeButton(goGroup.transform, "LoadButton",     "LOAD");
        var goMain = MakeButton(goGroup.transform, "MainMenuButton", "MAIN MENU");

        var goCtrl = goPanel.AddComponent<GameOverController>();
        SetField(goCtrl, "loadButton", goLoad.GetComponent<Button>());
        Wire(goLoad, goCtrl, "OnLoadClicked");
        Wire(goMain, goCtrl, "OnMainMenuClicked");

        // ── Save Slot Panel ──────────────────────────────────────────
        var slotPanelGO = MakePanel(canvasGO.transform, "SaveSlotPanel");
        slotPanelGO.SetActive(false);
        MakeDim(slotPanelGO.transform, SlotDim);
        MakeCenteredBox(slotPanelGO.transform, "StonePanel", StoneColor, new Vector2(520, 420));
        MakeTitle(slotPanelGO.transform, "SELECT SLOT", TitleGold, 44,
            new Vector2(0.28f, 0.635f), new Vector2(0.72f, 0.705f));

        var slotGroup = MakeButtonGroup(slotPanelGO.transform,
            new Vector2(0.32f, 0.45f), new Vector2(0.68f, 0.63f));
        var slot1Btn = MakeButton(slotGroup.transform, "Save1", "SLOT 1  [EMPTY]");
        var slot2Btn = MakeButton(slotGroup.transform, "Save2", "SLOT 2  [EMPTY]");
        var slot3Btn = MakeButton(slotGroup.transform, "Save3", "SLOT 3  [EMPTY]");

        var actionGroup = MakeHorizontalButtonGroup(slotPanelGO.transform,
            new Vector2(0.32f, 0.34f), new Vector2(0.68f, 0.43f));
        var slotResume = MakeButton(actionGroup.transform, "ResumeButton", "RESUME");
        var deletBtn   = MakeButton(actionGroup.transform, "DeleteButton", "DELETE");
        var cancelBtn  = MakeButton(actionGroup.transform, "CancelButton", "CANCEL");
        deletBtn.GetComponent<Image>().color = DeleteNormal;

        var slotComp = slotPanelGO.AddComponent<SaveSlotPanel>();
        SetField(slotComp, "slot1Label",        slot1Btn.transform.Find("Text").GetComponent<TextMeshProUGUI>());
        SetField(slotComp, "slot2Label",        slot2Btn.transform.Find("Text").GetComponent<TextMeshProUGUI>());
        SetField(slotComp, "slot3Label",        slot3Btn.transform.Find("Text").GetComponent<TextMeshProUGUI>());
        SetField(slotComp, "deleteButtonImage", deletBtn.GetComponent<Image>());
        Wire(slot1Btn,  slotComp, "OnSlot1Clicked");
        Wire(slot2Btn,  slotComp, "OnSlot2Clicked");
        Wire(slot3Btn,  slotComp, "OnSlot3Clicked");
        Wire(slotResume, slotComp, "OnResumeClicked");
        Wire(deletBtn,  slotComp, "OnDeleteClicked");
        Wire(cancelBtn, slotComp, "OnCancelClicked");

        // ── Dialogue Panel ───────────────────────────────────────────
        TextMeshProUGUI speakerTMP, dialogueTMP, promptTMP;
        var dialoguePanelGO = MakeDialoguePanel(canvasGO.transform, out speakerTMP, out dialogueTMP, out promptTMP);

        // ── Inventory Panel ──────────────────────────────────────────
        SlotUI[] invSlots;
        var invPanelGO = MakeInventoryPanel(canvasGO.transform, out invSlots);

        var invManagerGO = new GameObject("InventoryUI");
        Undo.RegisterCreatedObjectUndo(invManagerGO, "Create InventoryUI");
        var invUI = invManagerGO.AddComponent<InventoryUI>();
        var soInv = new SerializedObject(invUI);
        soInv.FindProperty("panel").objectReferenceValue = invPanelGO;
        var slotArrProp = soInv.FindProperty("slotUIs");
        slotArrProp.arraySize = invSlots.Length;
        for (int i = 0; i < invSlots.Length; i++)
            slotArrProp.GetArrayElementAtIndex(i).objectReferenceValue = invSlots[i];
        soInv.ApplyModifiedProperties();

        // ── Wire DialogueManager ─────────────────────────────────────
        var dmGO = GameObject.Find("DialogueManager");
        if (dmGO != null)
        {
            var dm = dmGO.GetComponent<DialogueManager>();
            if (dm != null)
            {
                var sodm = new SerializedObject(dm);
                sodm.FindProperty("dialoguePanel").objectReferenceValue    = dialoguePanelGO;
                sodm.FindProperty("speakerNameText").objectReferenceValue  = speakerTMP;
                sodm.FindProperty("dialogueText").objectReferenceValue     = dialogueTMP;
                sodm.FindProperty("promptText").objectReferenceValue       = promptTMP;
                sodm.ApplyModifiedProperties();
            }
        }

        // ── Wire GameManager ─────────────────────────────────────────
        var gmGO = GameObject.Find("GameManager");
        if (gmGO != null)
        {
            var gm = gmGO.GetComponent<GameManager>();
            if (gm != null)
            {
                var so = new SerializedObject(gm);
                so.FindProperty("mainMenuPanel").objectReferenceValue  = mainPanel;
                so.FindProperty("pauseMenuPanel").objectReferenceValue = pausePanel;
                so.FindProperty("gameHUDPanel").objectReferenceValue   = hudPanel;
                so.FindProperty("gameOverPanel").objectReferenceValue  = goPanel;
                so.FindProperty("notificationText").objectReferenceValue = notifTMP;
                so.FindProperty("saveSlotPanel").objectReferenceValue  = slotComp;

                var player = GameObject.FindWithTag("Player");
                if (player != null)
                {
                    so.FindProperty("playerMovement").objectReferenceValue = player.GetComponent<PlayerMovement>();
                    so.FindProperty("playerCombat").objectReferenceValue   = player.GetComponent<PlayerCombat>();
                    so.FindProperty("playerHealth").objectReferenceValue   = player.GetComponent<HealthSystem>();
                }
                so.ApplyModifiedProperties();
            }
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[MenuBuilder] Done — remember to re-assign HealthBar UI references in GameHUDPanel, then Ctrl+S.");
        Selection.activeGameObject = canvasGO;
    }

    // ── Helpers ──────────────────────────────────────────────────────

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
        rt.anchorMin = new Vector2(0.2f, 0.83f);
        rt.anchorMax = new Vector2(0.8f, 0.97f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
    }

    static void MakeTitle(Transform parent, string text, Color color, float size,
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

    static GameObject MakeHorizontalButtonGroup(Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        var go = new GameObject("ActionGroup");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 12;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;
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

        // Label above slider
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

    static Sprite LoadSubSprite(string path, string name)
    {
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
            if (obj is Sprite s && s.name == name) return s;
        return null;
    }

    static GameObject MakeHealthBar(Transform parent)
    {
        // BigBar_Base is 3 parts: left cap (0), middle (1), right cap (2)
        var sprLeft   = LoadSubSprite("Assets/Sprites/UI/Bars/BigBar_Base.png", "BigBar_Base_0");
        var sprMid    = LoadSubSprite("Assets/Sprites/UI/Bars/BigBar_Base.png", "BigBar_Base_1");
        var sprRight  = LoadSubSprite("Assets/Sprites/UI/Bars/BigBar_Base.png", "BigBar_Base_2");
        var sprFill   = LoadSubSprite("Assets/Sprites/UI/Bars/BigBar_Fill.png", "BigBar_Fill_0");

        var bar = new GameObject("HealthBar");
        Undo.RegisterCreatedObjectUndo(bar, "Create HealthBar");
        bar.transform.SetParent(parent, false);
        var rt = bar.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.01f, 0.87f);
        rt.anchorMax = new Vector2(0.26f, 0.97f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        // Fill — sits behind the frame, clips from right as HP drops
        var fill = new GameObject("Fill");
        fill.transform.SetParent(bar.transform, false);
        var fillRT = fill.AddComponent<RectTransform>();
        Stretch(fillRT);
        var fillImg = fill.AddComponent<Image>();
        fillImg.sprite = sprFill;
        fillImg.color = Color.white;
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = 1f;
        fillImg.raycastTarget = false;

        // Frame: left cap | stretching middle | right cap
        // Cap pixel width is proportional to source ratio (26px wide, 53px tall → ~0.49 ratio)
        // At ~108px bar height (10% of 1080) this equals ~53px caps
        const float capW = 53f;

        var frameLeft = new GameObject("FrameLeft");
        frameLeft.transform.SetParent(bar.transform, false);
        var flRT = frameLeft.AddComponent<RectTransform>();
        flRT.anchorMin = new Vector2(0f, 0f);
        flRT.anchorMax = new Vector2(0f, 1f);
        flRT.offsetMin = new Vector2(0f, 0f);
        flRT.offsetMax = new Vector2(capW, 0f);
        var flImg = frameLeft.AddComponent<Image>();
        flImg.sprite = sprLeft;
        flImg.color = Color.white;
        flImg.type = Image.Type.Simple;
        flImg.raycastTarget = false;

        var frameMid = new GameObject("FrameMiddle");
        frameMid.transform.SetParent(bar.transform, false);
        var fmRT = frameMid.AddComponent<RectTransform>();
        Stretch(fmRT);
        fmRT.offsetMin = new Vector2(capW, 0f);
        fmRT.offsetMax = new Vector2(-capW, 0f);
        var fmImg = frameMid.AddComponent<Image>();
        fmImg.sprite = sprMid;
        fmImg.color = Color.white;
        fmImg.type = Image.Type.Simple;
        fmImg.raycastTarget = false;

        var frameRight = new GameObject("FrameRight");
        frameRight.transform.SetParent(bar.transform, false);
        var frRT = frameRight.AddComponent<RectTransform>();
        frRT.anchorMin = new Vector2(1f, 0f);
        frRT.anchorMax = new Vector2(1f, 1f);
        frRT.offsetMin = new Vector2(-capW, 0f);
        frRT.offsetMax = new Vector2(0f, 0f);
        var frImg = frameRight.AddComponent<Image>();
        frImg.sprite = sprRight;
        frImg.color = Color.white;
        frImg.type = Image.Type.Simple;
        frImg.raycastTarget = false;

        // HP label on top
        var label = new GameObject("Label");
        label.transform.SetParent(bar.transform, false);
        Stretch(label.AddComponent<RectTransform>());
        var tmp = label.AddComponent<TextMeshProUGUI>();
        tmp.text = "100 / 100";
        tmp.color = LabelCream;
        tmp.fontSize = 16;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        var ui = bar.AddComponent<HealthBarUI>();
        SetField(ui, "fillImage", fillImg);
        SetField(ui, "label", tmp);

        return bar;
    }

    static GameObject MakeQuestLogPanel(Transform parent)
    {
        var bg = new GameObject("QuestLogPanel");
        bg.transform.SetParent(parent, false);
        var rt = bg.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.72f, 0.15f);
        rt.anchorMax = new Vector2(0.99f, 0.90f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        bg.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.08f, 0.92f);
        bg.SetActive(false);

        // Title
        MakeTMPChild(bg.transform, "TitleText", "QUEST LOG", TitleGold, 28, FontStyles.Bold,
            new Vector2(0f, 0.90f), new Vector2(1f, 1f), TextAlignmentOptions.Center);

        // Divider
        MakeDivider(bg.transform, 0.875f);

        // Active header
        MakeTMPChild(bg.transform, "ActiveHeader", "ACTIVE", LabelCream, 18, FontStyles.Bold,
            new Vector2(0.04f, 0.78f), new Vector2(0.96f, 0.86f), TextAlignmentOptions.Left);

        // Active quests text
        var activeText = MakeTMPChild(bg.transform, "ActiveText", "", Color.white, 16, FontStyles.Normal,
            new Vector2(0.04f, 0.44f), new Vector2(0.96f, 0.78f), TextAlignmentOptions.TopLeft);
        activeText.enableWordWrapping = true;

        // Divider
        MakeDivider(bg.transform, 0.415f);

        // Completed header
        MakeTMPChild(bg.transform, "CompletedHeader", "COMPLETED", LabelCream, 18, FontStyles.Bold,
            new Vector2(0.04f, 0.33f), new Vector2(0.96f, 0.40f), TextAlignmentOptions.Left);

        // Completed quests text
        var completedText = MakeTMPChild(bg.transform, "CompletedText", "", Color.white, 16, FontStyles.Normal,
            new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.33f), TextAlignmentOptions.TopLeft);
        completedText.enableWordWrapping = true;

        // Hint
        MakeTMPChild(bg.transform, "HintText", "[L] Close", new Color(0.5f, 0.5f, 0.5f, 1f), 14, FontStyles.Normal,
            new Vector2(0f, 0f), new Vector2(1f, 0.05f), TextAlignmentOptions.Center);

        return bg;
    }

    static TextMeshProUGUI MakeTMPChild(Transform parent, string name, string text, Color color,
        float size, FontStyles style, Vector2 anchorMin, Vector2 anchorMax, TextAlignmentOptions align)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.color = color;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    static void MakeDivider(Transform parent, float anchorY)
    {
        var go = new GameObject("Divider");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.02f, anchorY);
        rt.anchorMax = new Vector2(0.98f, anchorY);
        rt.offsetMin = new Vector2(0, -1);
        rt.offsetMax = new Vector2(0, 1);
        go.AddComponent<Image>().color = new Color(0.35f, 0.30f, 0.20f, 1f);
    }

    static GameObject MakeDialoguePanel(Transform parent,
        out TextMeshProUGUI speakerTMP,
        out TextMeshProUGUI dialogueTMP,
        out TextMeshProUGUI promptTMP)
    {
        var panel = new GameObject("DialoguePanel");
        panel.transform.SetParent(parent, false);
        var rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.08f, 0.03f);
        rt.anchorMax = new Vector2(0.92f, 0.33f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        panel.SetActive(false);

        // Background
        var bg = new GameObject("Background");
        bg.transform.SetParent(panel.transform, false);
        Stretch(bg.AddComponent<RectTransform>());
        bg.AddComponent<Image>().color = new Color(0.06f, 0.06f, 0.06f, 0.92f);

        // Speaker name strip (top 20%)
        speakerTMP = MakeTMPChild(panel.transform, "SpeakerName", "Villager",
            TitleGold, 26, FontStyles.Bold,
            new Vector2(0.02f, 0.78f), new Vector2(0.98f, 0.97f),
            TextAlignmentOptions.Left);

        // Divider under speaker name
        var div = new GameObject("Divider");
        div.transform.SetParent(panel.transform, false);
        var divRT = div.AddComponent<RectTransform>();
        divRT.anchorMin = new Vector2(0.01f, 0.76f);
        divRT.anchorMax = new Vector2(0.99f, 0.76f);
        divRT.offsetMin = new Vector2(0, -1);
        divRT.offsetMax = new Vector2(0,  1);
        div.AddComponent<Image>().color = new Color(0.35f, 0.30f, 0.20f, 1f);

        // Dialogue body (middle 60%)
        dialogueTMP = MakeTMPChild(panel.transform, "DialogueText", "",
            LabelCream, 22, FontStyles.Normal,
            new Vector2(0.03f, 0.18f), new Vector2(0.97f, 0.74f),
            TextAlignmentOptions.TopLeft);
        dialogueTMP.enableWordWrapping = true;

        // Prompt hint (bottom 15%)
        promptTMP = MakeTMPChild(panel.transform, "PromptText", "[E] Continue",
            new Color(0.55f, 0.55f, 0.55f, 1f), 18, FontStyles.Normal,
            new Vector2(0f, 0.01f), new Vector2(1f, 0.16f),
            TextAlignmentOptions.Center);

        return panel;
    }

    static GameObject MakeInventoryPanel(Transform parent, out SlotUI[] slotUIs)
    {
        const int slotCount = InventorySystem.SlotCount;

        var panel = new GameObject("InventoryPanel");
        panel.transform.SetParent(parent, false);
        var panelRT = panel.AddComponent<RectTransform>();
        panelRT.anchorMin = new Vector2(0.5f, 0f);
        panelRT.anchorMax = new Vector2(0.5f, 0f);
        panelRT.pivot     = new Vector2(0.5f, 0f);
        panelRT.anchoredPosition = new Vector2(0f, 10f);
        panelRT.sizeDelta = new Vector2(820f, 110f);
        panel.SetActive(false);

        var bg = new GameObject("Background");
        bg.transform.SetParent(panel.transform, false);
        Stretch(bg.AddComponent<RectTransform>());
        bg.AddComponent<Image>().color = new Color(0f, 0f, 0f, 160f / 255f);

        var container = new GameObject("SlotContainer");
        container.transform.SetParent(panel.transform, false);
        Stretch(container.AddComponent<RectTransform>());
        var grid = container.AddComponent<GridLayoutGroup>();
        grid.startCorner     = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis       = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment  = TextAnchor.MiddleCenter;
        grid.constraint      = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = slotCount;
        grid.cellSize        = new Vector2(95f, 95f);
        grid.spacing         = new Vector2(2f, 0f);
        grid.padding         = new RectOffset(5, 5, 5, 5);

        slotUIs = new SlotUI[slotCount];
        for (int i = 0; i < slotCount; i++)
        {
            var slotGO = new GameObject($"Slot_{i}");
            slotGO.transform.SetParent(container.transform, false);
            slotGO.AddComponent<Image>().color = SlotDim;
            var btn  = slotGO.AddComponent<Button>();
            var cols = btn.colors;
            cols.normalColor      = SlotDim;
            cols.highlightedColor = new Color(0.30f, 0.30f, 0.30f, 0.80f);
            cols.pressedColor     = new Color(0.10f, 0.10f, 0.10f, 0.90f);
            btn.colors = cols;

            var iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(slotGO.transform, false);
            Stretch(iconGO.AddComponent<RectTransform>());
            var iconImg = iconGO.AddComponent<Image>();
            iconImg.color = Color.white;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget  = false;

            var countGO = new GameObject("Count");
            countGO.transform.SetParent(slotGO.transform, false);
            var countRT = countGO.AddComponent<RectTransform>();
            countRT.anchorMin = new Vector2(0.5f, 0f);
            countRT.anchorMax = new Vector2(1f,   0.4f);
            countRT.offsetMin = countRT.offsetMax = Vector2.zero;
            var countTMP = countGO.AddComponent<TextMeshProUGUI>();
            countTMP.text      = "";
            countTMP.color     = LabelCream;
            countTMP.fontSize  = 14;
            countTMP.fontStyle = FontStyles.Bold;
            countTMP.alignment = TextAlignmentOptions.BottomRight;
            countTMP.raycastTarget = false;

            var slot = slotGO.AddComponent<SlotUI>();
            SetField(slot, "icon",      iconImg);
            SetField(slot, "countText", countTMP);
            SetField(slot, "button",    btn);
            slotUIs[i] = slot;
        }

        return panel;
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
