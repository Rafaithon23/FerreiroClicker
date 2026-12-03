using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    [Tooltip("Nome exato da cena do jogo (precisa estar adicionada no Build Settings)")]
    public string gameSceneName = "SampleScene";

    // Inicia a partida com a transição entre cenas.
    public void StartGame()
    {
        LoadMode(gameSceneName);
    }

    void Start()
    {
        foreach(var button in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(button.name=="CoopButton")button.gameObject.SetActive(false);
    }
    public void StartCoop() { StartGame(); }

    void LoadMode(string sceneName)
    {

        if (SceneTransition.Instance != null)
        {
            SceneTransition.Instance.LoadScene(sceneName);
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }

    // Encerra o jogo ou o Play Mode no editor.
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
