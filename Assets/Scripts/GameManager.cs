using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("UI Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private GameObject gameHUDPanel;

    [Header("Player")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private HealthSystem playerHealth;

    [Header("Persistent Player Data")]
    public float savedCurrentHP = 100f;
    public float savedMaxHP = 100f;

    [Header("Scene Spawn Data")]
    private string nextSpawnPointId = "";

    [Header("Persistent Quest Data")]
    public string savedCurrentQuest = "";
    public int savedQuestProgress = 0;

    [Header("Persistent Inventory Data")]
    public List<string> savedInventoryItems = new List<string>();

    [Header("Game Over")]
    [SerializeField] private GameObject gameOverPanel;

    [Header("Save Slot Panel")]
    [SerializeField] private SaveSlotPanel saveSlotPanel;
    public SaveSlotPanel SaveSlotPanel => saveSlotPanel;

    [Header("Notifications")]
    [SerializeField] private TextMeshProUGUI notificationText;

    private enum State { MainMenu, Playing, Paused, GameOver }
    private State state = State.MainMenu;
    private Coroutine notificationCoroutine;

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;

        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (gameHUDPanel != null) gameHUDPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        if (notificationText != null)
            notificationText.color = new Color(
                notificationText.color.r,
                notificationText.color.g,
                notificationText.color.b,
                0f
            );

        LockPlayer(true);
        Time.timeScale = 1f;
        // GM-1: fire OnSceneLoaded for the initial scene, which already loaded before Awake ran
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void Start()
    {
        if (playerHealth != null)
        {
            savedCurrentHP = playerHealth.currentHealth;
            savedMaxHP = playerHealth.maxHealth;

            if (savedCurrentHP <= 0)
                savedCurrentHP = savedMaxHP;

            playerHealth.SetHealth(savedCurrentHP);

            playerHealth.OnDied -= HandlePlayerDied;
            playerHealth.OnDied += HandlePlayerDied;
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        if (playerHealth != null)
            playerHealth.OnDied -= HandlePlayerDied;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Menu" || scene.name == "Scene 3 (Victory)")
        {
            if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
            if (gameHUDPanel != null) gameHUDPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            state = State.MainMenu;
            return;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            playerMovement = player.GetComponent<PlayerMovement>();
            playerCombat = player.GetComponent<PlayerCombat>();
            playerHealth = player.GetComponent<HealthSystem>();

            // Spawn point logic
            if (!string.IsNullOrEmpty(nextSpawnPointId))
            {
                SpawnPoint[] spawnPoints = FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None);
                bool found = false;
                foreach (SpawnPoint spawnPoint in spawnPoints)
                {
                    if (spawnPoint.spawnId == nextSpawnPointId)
                    {
                        player.transform.position = spawnPoint.transform.position;
                        found = true;
                        break;
                    }
                }
                if (!found) Debug.LogWarning($"[GameManager] Spawn point '{nextSpawnPointId}' not found in scene '{scene.name}'");
                nextSpawnPointId = "";
            }

            if (SaveLoadManager.hasPendingLoad)
            {
                SaveLoadManager.hasPendingLoad = false;
                SaveData d = SaveLoadManager.pendingLoad;
                player.transform.position = new Vector3(d.posX, d.posY, 0f);
                savedCurrentHP = d.currentHP;
                savedMaxHP = d.maxHP;
                // Handle execution order race condition: if QuestManager hasn't Awoken yet, find it
                var qm = QuestManager.Instance ?? FindObjectOfType<QuestManager>();
                qm?.ApplySaveState(d.activeQuestNames, d.questKillCounts, d.completedQuestNames);
                InventorySystem.Instance?.ApplySaveState(d.inventoryIds, d.inventoryCounts);
            }

            if (playerHealth != null)
            {
                playerHealth.maxHealth = savedMaxHP;

                if (savedCurrentHP <= 0)
                    savedCurrentHP = savedMaxHP;

                playerHealth.SetHealth(savedCurrentHP);
                playerHealth.SetInvulnerable(false);

                playerHealth.OnDied -= HandlePlayerDied;
                playerHealth.OnDied += HandlePlayerDied;
            }
        }

        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (gameHUDPanel != null) gameHUDPanel.SetActive(true);

        InventoryUI.Instance?.ForceClose();
        DialogueManager.Instance?.ForceClose();

        LockPlayer(false);
        state = State.Playing;
        Time.timeScale = 1f;
    }

    public void SetNextSpawnPoint(string spawnPointId)
    {
        nextSpawnPointId = spawnPointId;
    }

    public void SavePlayerState()
    {
        if (playerHealth == null) return;

        savedMaxHP = playerHealth.maxHealth;
        savedCurrentHP = playerHealth.currentHealth;

        if (savedCurrentHP <= 0 && !playerHealth.IsDead)
            savedCurrentHP = savedMaxHP;
    }

    private void HandlePlayerDied(HealthSystem _) => OnPlayerDied();

    public void OnPlayerDied()
    {
        state = State.GameOver;
        Time.timeScale = 0f;

        InventoryUI.Instance?.ForceClose();
        DialogueManager.Instance?.ForceClose();
        LockPlayer(true);  // DIALOG-4: re-lock after ForceClose which now calls LockPlayer(false)

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
    }

    void Update()
    {
        if (saveSlotPanel != null && saveSlotPanel.gameObject.activeSelf) return;
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsOpen) return;

        if (state == State.Playing && Input.GetKeyDown(KeyCode.Escape))
            OpenPauseMenu();
        else if (state == State.Paused && Input.GetKeyDown(KeyCode.Escape))
            ClosePauseMenu();
    }

    public void StartGame()
    {
        InventoryUI.Instance?.ForceClose();
        DialogueManager.Instance?.ForceClose();

        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (gameHUDPanel != null) gameHUDPanel.SetActive(true);

        if (playerHealth != null)
        {
            savedMaxHP = playerHealth.maxHealth;

            if (playerHealth.currentHealth <= 0)
                playerHealth.SetHealth(playerHealth.maxHealth);

            savedCurrentHP = playerHealth.currentHealth;
        }

        LockPlayer(false);
        Time.timeScale = 1f;
        state = State.Playing;
    }

    public void HidePauseMenuPanel()
    {
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
    }

    public void OpenPauseMenu()
    {
        if (state == State.GameOver) return;  // GM-3: no-op during game over
        Time.timeScale = 0f;
        LockPlayer(true);

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(true);

        state = State.Paused;
    }

    public void ClosePauseMenu()
    {
        if (state == State.GameOver) return;  // GM-3: no-op during game over
        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(false);

        LockPlayer(false);
        Time.timeScale = 1f;
        state = State.Playing;
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }

    public void ShowNotification(string message)
    {
        if (notificationText == null) return;

        if (notificationCoroutine != null)
            StopCoroutine(notificationCoroutine);

        notificationCoroutine = StartCoroutine(NotificationRoutine(message));
    }

    private IEnumerator NotificationRoutine(string message)
    {
        notificationText.text = message;

        var c = notificationText.color;
        c.a = 1f;
        notificationText.color = c;

        yield return new WaitForSecondsRealtime(1.5f);

        float elapsed = 0f;

        while (elapsed < 0.8f)
        {
            elapsed += Time.unscaledDeltaTime;
            c.a = 1f - (elapsed / 0.8f);
            notificationText.color = c;
            yield return null;
        }

        c.a = 0f;
        notificationText.color = c;
    }

    public PlayerMovement PlayerMovement => playerMovement;
    public HealthSystem PlayerHealth => playerHealth;
    public bool IsPlaying => state == State.Playing;
    public bool IsPaused => state == State.Paused;

    private void LockPlayer(bool locked)
    {
        if (playerMovement != null)
            playerMovement.MovementLocked = locked;

        if (playerCombat != null)
            playerCombat.enabled = !locked;
    }

    public void LockPlayerForDialogue(bool locked) => LockPlayer(locked);
}