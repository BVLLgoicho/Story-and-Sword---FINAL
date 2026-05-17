using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;

public static class SceneSetup
{
    // ── Full Setup ───────────────────────────────────────────────────────────
    // Safe to run on existing scenes: only creates what is missing.
    // Does NOT rebuild MenuCanvas if one already exists (preserves manual edits).

    [MenuItem("Story and Sword/Setup Scene")]
    static void SetupScene()
    {
        bool changed = false;

        // ── Managers ─────────────────────────────────────────────────────────
        changed |= EnsureEventSystem();
        changed |= EnsureManagerGO<AudioManager>("AudioManager", go =>
        {
            while (go.GetComponents<AudioSource>().Length < 2)
                go.AddComponent<AudioSource>();
        });
        changed |= EnsureManagerGO<QuestManager>("QuestManager");
        changed |= EnsureManagerGO<DialogueManager>("DialogueManager");
        changed |= EnsureManagerGO<GameManager>("GameManager");
        changed |= EnsureManagerGO<InventorySystem>("InventorySystem");

        // ── Player ────────────────────────────────────────────────────────────
        var player = GameObject.FindWithTag("Player");
        if (player == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Player.prefab");
            if (prefab != null)
            {
                player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                Undo.RegisterCreatedObjectUndo(player, "Create Player");
                player.transform.position = Vector3.zero;
                changed = true;
                Debug.Log("[Scene Setup] Player instantiated at origin.");
            }
            else
                Debug.LogWarning("[Scene Setup] Player prefab not found at Assets/Prefab/Player.prefab.");
        }

        // ── Menu Canvas ───────────────────────────────────────────────────────
        var canvas = GameObject.Find("MenuCanvas");
        if (canvas == null)
        {
            MenuHierarchyBuilder.Build();
            changed = true;
            Debug.Log("[Scene Setup] MenuCanvas built from scratch.");
        }
        else
        {
            WireGameManager();
            WireDialogueManager();
            WireInventoryUI();
            Debug.Log("[Scene Setup] MenuCanvas already exists — wired refs only.");
        }

        // ── Wire HealthBarUI playerHealth ─────────────────────────────────────
        if (player != null)
            WireHealthBar(player);

        // ── NPC / Quest / Dialogue Assets ─────────────────────────────────────
        CreateStarterNpcAssets.Create();

        if (changed)
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Debug.Log("[Scene Setup] Done. Ctrl+S to save.");
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    static bool EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null) return false;
        var go = new GameObject("EventSystem");
        Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<StandaloneInputModule>();
        Debug.Log("[Scene Setup] Created EventSystem.");
        return true;
    }

    static bool EnsureManagerGO<T>(string goName, System.Action<GameObject> configure = null)
        where T : Component
    {
        if (Object.FindAnyObjectByType<T>() != null) return false;
        var go = new GameObject(goName);
        Undo.RegisterCreatedObjectUndo(go, $"Create {goName}");
        go.AddComponent<T>();
        configure?.Invoke(go);
        Debug.Log($"[Scene Setup] Created {goName}.");
        return true;
    }

    // Wire GameManager serialized fields to existing scene objects by name
    static void WireGameManager()
    {
        var gmGO = GameObject.Find("GameManager");
        if (gmGO == null) return;
        var gm = gmGO.GetComponent<GameManager>();
        if (gm == null) return;

        var so = new SerializedObject(gm);
        SetPanelRef(so, "mainMenuPanel",  "MainMenuPanel");
        SetPanelRef(so, "pauseMenuPanel", "PauseMenuPanel");
        SetPanelRef(so, "gameHUDPanel",   "GameHUDPanel");
        SetPanelRef(so, "gameOverPanel",  "GameOverPanel");

        var slotPanelGO = GameObject.Find("SaveSlotPanel");
        if (slotPanelGO != null)
            SetObjRef(so, "saveSlotPanel", slotPanelGO.GetComponent<SaveSlotPanel>());

        var notifGO = GameObject.Find("NotificationText");
        if (notifGO != null)
            SetObjRef(so, "notificationText", notifGO.GetComponent<TextMeshProUGUI>());

        var player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            SetObjRef(so, "playerMovement", player.GetComponent<PlayerMovement>());
            SetObjRef(so, "playerCombat",   player.GetComponent<PlayerCombat>());
            SetObjRef(so, "playerHealth",   player.GetComponent<HealthSystem>());
        }
        so.ApplyModifiedProperties();
    }

    // Wire DialogueManager UI refs from existing hierarchy
    static void WireDialogueManager()
    {
        var dmGO = GameObject.Find("DialogueManager");
        if (dmGO == null) return;
        var dm = dmGO.GetComponent<DialogueManager>();
        if (dm == null) return;

        var so = new SerializedObject(dm);
        SetPanelRef(so, "dialoguePanel", "DialoguePanel");

        var panel = GameObject.Find("DialoguePanel");
        if (panel != null)
        {
            SetTMPRef(so, "speakerNameText", panel, "SpeakerName");
            SetTMPRef(so, "dialogueText",    panel, "DialogueText");
            SetTMPRef(so, "promptText",      panel, "PromptText");
        }
        so.ApplyModifiedProperties();
    }

    static void WireHealthBar(GameObject player)
    {
        var hbUI = Object.FindAnyObjectByType<HealthBarUI>();
        if (hbUI == null) return;
        var so = new SerializedObject(hbUI);
        SetObjRef(so, "playerHealth", player.GetComponent<HealthSystem>());
        so.ApplyModifiedProperties();
    }

    static void WireInventoryUI()
    {
        var invManagerGO = GameObject.Find("InventoryUI");
        if (invManagerGO == null) return;
        var invUI = invManagerGO.GetComponent<InventoryUI>();
        if (invUI == null) return;

        var so = new SerializedObject(invUI);

        var panelProp = so.FindProperty("panel");
        if (panelProp.objectReferenceValue == null)
        {
            var panelGO = GameObject.Find("InventoryPanel");
            if (panelGO != null) panelProp.objectReferenceValue = panelGO;
        }

        var slotsProp = so.FindProperty("slotUIs");
        if (slotsProp.arraySize == 0)
        {
            var container = GameObject.Find("SlotContainer");
            if (container != null)
            {
                var slots = container.GetComponentsInChildren<SlotUI>();
                slotsProp.arraySize = slots.Length;
                for (int i = 0; i < slots.Length; i++)
                    slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            }
        }

        so.ApplyModifiedProperties();
    }

    // ── Ref helpers ──────────────────────────────────────────────────────────

    static void SetPanelRef(SerializedObject so, string field, string goName)
    {
        var prop = so.FindProperty(field);
        if (prop == null || prop.objectReferenceValue != null) return;
        var go = GameObject.Find(goName);
        if (go != null) prop.objectReferenceValue = go;
    }

    static void SetObjRef(SerializedObject so, string field, Object value)
    {
        if (value == null) return;
        var prop = so.FindProperty(field);
        if (prop == null || prop.objectReferenceValue != null) return;
        prop.objectReferenceValue = value;
    }

    static void SetTMPRef(SerializedObject so, string field, GameObject parent, string childName)
    {
        var prop = so.FindProperty(field);
        if (prop == null || prop.objectReferenceValue != null) return;
        var child = parent.transform.Find(childName);
        if (child != null) prop.objectReferenceValue = child.GetComponent<TextMeshProUGUI>();
    }
}
