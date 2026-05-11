using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUDManager : MonoBehaviour
{
    public static HUDManager Instance { get; private set; }

    [Header("Health / Stamina Bars")]
    public Slider hpBar;
    public Slider staminaBar;
    public Image  hpFill;
    public Image  staminaFill;

    [Header("Souls")]
    public TextMeshProUGUI soulsText;

    [Header("Zone")]
    public TextMeshProUGUI zoneText;
    public float zoneTextDuration = 4f;

    [Header("Message")]
    public TextMeshProUGUI messageText;

    [Header("Bonfire Menu")]
    public GameObject    bonfirePanel;
    public TextMeshProUGUI bonfireName;
    public Button        restButton;
    public Button        levelUpButton;
    public Button        closeBonfireButton;

    [Header("Death Screen")]
    public GameObject deathPanel;
    public Button     respawnButton;

    BonfireCheckpoint _activeBonfire;
    PlayerStats       _localPlayer;

    void Awake()
    {
        if (Instance) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (bonfirePanel)      bonfirePanel.SetActive(false);
        if (deathPanel)        deathPanel.SetActive(false);

        restButton?.onClick.AddListener(OnRestClicked);
        levelUpButton?.onClick.AddListener(OnLevelUpClicked);
        closeBonfireButton?.onClick.AddListener(CloseBonfireMenu);
        respawnButton?.onClick.AddListener(OnRespawn);
    }

    public void RegisterPlayer(PlayerStats player)
    {
        _localPlayer = player;
        player.OnHpChanged      += UpdateHpBar;
        player.OnStaminaChanged += UpdateStaminaBar;
        player.OnSoulsChanged   += UpdateSouls;
        player.OnDeath          += ShowDeathScreen;

        UpdateHpBar(player.CurrentHp, player.MaxHp);
        UpdateStaminaBar(player.CurrentStamina, player.MaxStamina);
        UpdateSouls(player.Souls);
    }

    void UpdateHpBar(float current, float max)
    {
        if (!hpBar) return;
        hpBar.value = current / max;
        if (hpFill) hpFill.color = Color.Lerp(Color.red, new Color(0.6f, 0.9f, 0.2f), hpBar.value);
    }

    void UpdateStaminaBar(float current, float max)
    {
        if (!staminaBar) return;
        staminaBar.value = current / max;
    }

    void UpdateSouls(int amount)
    {
        if (soulsText) soulsText.text = $"{amount:N0}";
    }

    public void ShowZoneText(string name)
    {
        if (!zoneText) return;
        zoneText.text = name;
        zoneText.gameObject.SetActive(true);
        CancelInvoke(nameof(HideZoneText));
        Invoke(nameof(HideZoneText), zoneTextDuration);
    }

    void HideZoneText() { if (zoneText) zoneText.gameObject.SetActive(false); }

    public void ShowMessage(string msg, float duration = 3f)
    {
        if (!messageText) return;
        messageText.text = msg;
        messageText.gameObject.SetActive(true);
        CancelInvoke(nameof(HideMessage));
        Invoke(nameof(HideMessage), duration);
    }

    void HideMessage() { if (messageText) messageText.gameObject.SetActive(false); }

    public void ShowBonfireMenu(BonfireCheckpoint bonfire, PlayerStats player)
    {
        _activeBonfire = bonfire;
        if (bonfirePanel) bonfirePanel.SetActive(true);
        if (bonfireName)  bonfireName.text = bonfire.bonfireName;
        Cursor.lockState = CursorLockMode.None;
    }

    void CloseBonfireMenu()
    {
        if (bonfirePanel) bonfirePanel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
    }

    void OnRestClicked()
    {
        _activeBonfire?.Rest(_localPlayer);
        ShowMessage("You have rested at a bonfire...");
        CloseBonfireMenu();
    }

    void OnLevelUpClicked()
    {
        // TODO: Open level-up stat selection panel
        ShowMessage("Choose a stat to level up.");
    }

    void ShowDeathScreen()
    {
        if (deathPanel) deathPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
    }

    void OnRespawn()
    {
        if (deathPanel) deathPanel.SetActive(false);
        BonfireCheckpoint.RespawnPlayer(_localPlayer);
        Cursor.lockState = CursorLockMode.Locked;
    }
}
