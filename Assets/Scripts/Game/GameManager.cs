
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    private void Awake()
    {
        // Vérifie si une instance existe déjà
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // Définit cette instance comme Singleton
        Instance = this;

        // Conserve le GameManager entre les scènes
        DontDestroyOnLoad(gameObject);

        // Appelle la méthode d'initialisation du jeu
        Initialize();
    }

    private static void Initialize()
    {
        var ui = Instance.gameObject.AddComponent<UiManager>();
        ui.Build(Instance);
    }
    protected void Start()
    {
        
    }

    public void Settings()
    {

    }

}
