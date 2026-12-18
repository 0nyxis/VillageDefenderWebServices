using System;
using TMPro;
using UnityEditor.Rendering;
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


    // [HTTP] Référence vers le script de requêtes joueur (WebService/Player/HttpScriptPlayer.cs).
    // Il faut le poser sur un GameObject de la scène (ou sur Manager(s)) : c'est son Start()
    // qui appelle RestClient.Init() (lecture de "Rest.config") et crée HttpScriptPlayer.restClient.
    // Puis décommenter :
    // [SerializeField] private HttpScriptPlayer httpPlayer;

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

        // ===================================================================================
        // [HTTP] TROU — LogIn
        // -----------------------------------------------------------------------------------
        // Fonction WebService : HttpScriptPlayer.Login()
        //   -> POST "Login" avec un Player { Username, Password } et désérialise la réponse en Player.
        //
        // État actuel de Login() (à corriger côté WebService, PAS ici) :
        //   - elle ne prend aucun paramètre : elle lit username/password dans une liste vide
        //     ("sendButton.GetSendInfo()" en TODO) -> strings[0] plante (ArgumentOutOfRange) ;
        //   - elle ne renvoie rien (void) : impossible de savoir si le LogIn a réussi ;
        //   - le test est inversé : "if (result != null)" log la réponse, et le "else"
        //     désérialise un résultat null.
        // Signature idéale à demander : public Player Login(string username, string password)
        //
        // À brancher ensuite :
        //   Player player = httpPlayer.Login(username, password);
        //   if (player == null) { SetStatus("Pseudo ou mot de passe incorrect.", true); return; }
        //   OnLoggedIn(player);
        //
        // En attendant : connexion locale sans serveur, pour pouvoir tester le jeu.
        // ===================================================================================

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

        // ===================================================================================
        // [HTTP] TROU — Création de compte
        // -----------------------------------------------------------------------------------
        // Fonction WebService : HttpScriptPlayer.CreateAccount()
        //   -> POST "CreateAccount" avec un Player { Username, Password }.
        //
        // Même problème que Login() : pas de paramètres (liste vide -> plantage) et pas de
        // retour. Signature idéale : public bool CreateAccount(string username, string password)
        //
        // À brancher ensuite :
        //   bool created = httpPlayer.CreateAccount(username, password);
        //   if (!created) { SetStatus("Ce pseudo est déjà pris.", true); return; }
        //   SetStatus("Compte créé, vous pouvez vous connecter.", false);
        //
        // ===================================================================================
        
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

        // [HTTP] Optionnel : HttpScriptPlayer.GetPlayer(username) pour récupérer l'Id du joueur
        // si la réponse du LogIn ne le contient pas (GetPlayer a aussi le test "result != null" inversé).
        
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
