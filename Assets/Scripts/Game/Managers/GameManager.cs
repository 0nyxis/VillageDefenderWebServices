
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    private LoadScript loadScript;
    private MenuScript menuScript;
    private GameScript gameScript;

    private bool isLoading;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

        InitializeLoad();
    }

    private void InitializeLoad()
    {
        gameObject.AddComponent<ColorManager>();
        gameObject.AddComponent<StatsManager>();

        LoadLoad();
    }

    public void LoadLoad()
    {
        if (isLoading) return;
        StartCoroutine(LoadSceneRoutine("Load", LaunchLoad));
    }

    public void LoadMenu()
    {
        if (isLoading) return;
        StartCoroutine(LoadSceneRoutine("Menu", LaunchMenu));
    }

    public void LoadGame()
    {
        if (isLoading) return;
        StartCoroutine(LoadSceneRoutine("Game", LaunchGame));
    }

    private void LaunchLoad()
    {
        GameObject load = new GameObject("Load");
        loadScript = load.AddComponent<LoadScript>();
    }

    private void LaunchMenu()
    {
        GameObject menu = new GameObject("Menu");
        menuScript = menu.AddComponent<MenuScript>();
    }

    private void LaunchGame()
    {
        StatsManager.Instance.LoadGameStats();

        GameObject game = new GameObject("Game");
        gameScript = game.AddComponent<GameScript>();
    }

    private IEnumerator LoadSceneRoutine(string sceneName, System.Action onLoaded)
    {
        isLoading = true;

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);

        while (!op.isDone)
        {
            yield return null;
        }

        onLoaded?.Invoke();

        isLoading = false;
    }
}