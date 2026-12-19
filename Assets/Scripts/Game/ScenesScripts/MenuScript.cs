using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MenuScript : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private CanvasGroup loginPanel;
    [SerializeField] private CanvasGroup mainMenuPanel;

    [Header("LogIn")]
    [SerializeField] private TMP_InputField usernameInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private Button loginButton;
    [SerializeField] private Button createAccountButton;
    [SerializeField] private TMP_Text statusText;

    [Header("Main menu")]
    [SerializeField] private TMP_Text welcomeText;

    [Header("Webservices")]
    [SerializeField] HttpScriptPlayer httpPlayer;
    [SerializeField] bool skipLogin = false;
    [SerializeField] private HttpScriptVillage httpVillage;
    [SerializeField] private HttpScriptBuilding httpBuilding;


    void Start()
    {
        if (loginButton) loginButton.onClick.AddListener(OnLoginClicked);
        if (createAccountButton) createAccountButton.onClick.AddListener(OnCreateAccountClicked);

        // Entrée dans le champ mot de passe = LogIn
        if (passwordInput) passwordInput.onSubmit.AddListener(_ => OnLoginClicked());

        // Retour du Game vers le Menu : on reste connecté
        bool loggedIn = StatsManager.Instance != null && StatsManager.Instance.IsLoggedIn;
        ShowPanel(loggedIn);
        SetStatus(string.Empty, false);
    }

    private void OnLoginClicked()
    {
        if (!TryReadCredentials(out string username, out string password)) return;

        if (skipLogin)
        {
            Player offlinePlayer = new Player { Username = username };
            OnLoggedIn(offlinePlayer);
            return;
        }

        if (httpPlayer)
        {
            Player connectedPlayer = httpPlayer.Login(username, password);

            if (connectedPlayer != null)
            {
                OnLoggedIn(connectedPlayer);
            }
            else
            {
                SetStatus("Pseudo ou mot de passe incorrect.", true);
            }
        }
    }

    private void OnCreateAccountClicked()
    {
        if (!TryReadCredentials(out string username, out string password)) return;
        
        if (httpPlayer)
        {
            bool created = httpPlayer.CreateAccount(username, password);

            if (created)
            {
                SetStatus("Compte créé, vous pouvez vous connecter.", false);

                Player newPlayer = httpPlayer.Login(username, password);
                if (newPlayer != null && httpVillage != null)
                {
                    httpVillage.PostVillage(newPlayer.Id, $"Village de {username}");
                }
            }
            else
            {
                SetStatus("Ce pseudo est déjà pris.", true);
            }

            return;
        }

        SetStatus("Création de compte pas encore reliée au serveur.", true);
    }

    private void OnLoggedIn(Player _player)
    {
        StatsManager.Instance.SetCurrentPlayer(_player);

        if (httpVillage != null && httpBuilding != null)
        {
            StatsManager.Instance.LoadGameStats(httpBuilding,httpVillage);
        }

        Debug.Log($"[LOGIN] Player Id = {_player.Id}, Username = {_player.Username}");
        if (passwordInput) passwordInput.text = string.Empty;
        SetStatus(string.Empty, false);
        ShowPanel(true);
    }

    private bool TryReadCredentials(out string _username, out string _password)
    {
        _username = usernameInput ? usernameInput.text.Trim() : string.Empty;
        _password = passwordInput ? passwordInput.text : string.Empty;

        if (string.IsNullOrEmpty(_username) || string.IsNullOrEmpty(_password))
        {
            SetStatus("Entrez un pseudo et un mot de passe.", true);
            return false;
        }
        return true;
    }

    private void ShowPanel(bool _loggedIn)
    {
        SetGroupVisible(loginPanel, !_loggedIn);
        SetGroupVisible(mainMenuPanel, _loggedIn);

        if (_loggedIn && welcomeText)
        {
            welcomeText.text = $"Bienvenue {StatsManager.Instance.CurrentPlayer.Username}";
        }
    }

    private static void SetGroupVisible(CanvasGroup _group, bool _visible)
    {
        if (!_group) return;
        _group.alpha = _visible ? 1f : 0f;
        _group.interactable = _visible;
        _group.blocksRaycasts = _visible;
    }

    private void SetStatus(string _message, bool _isError)
    {
        if (!statusText) return;
        statusText.text = _message;
        statusText.color = _isError
            ? ColorManager.Instance.GetColor("P_Red")
            : ColorManager.Instance.GetColor("P_Tan");
    }
}
