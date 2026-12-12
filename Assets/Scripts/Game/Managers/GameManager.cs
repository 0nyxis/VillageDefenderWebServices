
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(ColorManager), typeof(StatsManager))]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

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
        LoadScene("Menu");
    }

    public void LoadScene(string _name)
    {
        if (isLoading) return;
        StartCoroutine(LoadSceneRoutine(_name));
    }

    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        isLoading = true;

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);

        while (!op.isDone)
        {
            yield return null;
        }

        isLoading = false;
    }
}