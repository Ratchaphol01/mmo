using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Main Panel")]
    public GameObject mainPanel;
    public Button     hostButton;
    public Button     joinButton;
    public Button     quitButton;

    [Header("Join Panel")]
    public GameObject      joinPanel;
    public TMP_InputField  ipInput;
    public TMP_InputField  portInput;
    public TMP_InputField  nameInput;
    public Button          connectButton;
    public Button          backButton;

    [Header("Loading")]
    public GameObject loadingPanel;
    public string     gameSceneName = "GameWorld";

    void Start()
    {
        if (mainPanel) mainPanel.SetActive(true);
        if (joinPanel) joinPanel.SetActive(false);
        if (loadingPanel) loadingPanel.SetActive(false);

        hostButton?.onClick.AddListener(OnHost);
        joinButton?.onClick.AddListener(OnJoin);
        quitButton?.onClick.AddListener(Application.Quit);
        connectButton?.onClick.AddListener(OnConnect);
        backButton?.onClick.AddListener(OnBack);
    }

    void OnHost()
    {
        SavePlayerName();
        if (loadingPanel) loadingPanel.SetActive(true);
        NetworkGameManager.Instance.StartHost();
        SceneManager.LoadScene(gameSceneName);
    }

    void OnJoin()
    {
        if (mainPanel) mainPanel.SetActive(false);
        if (joinPanel) joinPanel.SetActive(true);
    }

    void OnConnect()
    {
        SavePlayerName();
        string ip   = ipInput   ? ipInput.text   : "127.0.0.1";
        string port = portInput ? portInput.text : "7777";

        if (string.IsNullOrWhiteSpace(ip)) ip = "127.0.0.1";
        if (!ushort.TryParse(port, out ushort p)) p = 7777;

        if (loadingPanel) loadingPanel.SetActive(true);
        NetworkGameManager.Instance.StartClient(ip, p);
        SceneManager.LoadScene(gameSceneName);
    }

    void OnBack()
    {
        if (joinPanel) joinPanel.SetActive(false);
        if (mainPanel) mainPanel.SetActive(true);
    }

    void SavePlayerName()
    {
        if (nameInput && !string.IsNullOrWhiteSpace(nameInput.text))
            PlayerPrefs.SetString("PlayerName", nameInput.text);
    }
}
