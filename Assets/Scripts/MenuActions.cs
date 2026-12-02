using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Ações dos botões do menu, vitória e derrota.</summary>
public class MenuActions : MonoBehaviour
{
    public string gameScene = "BaseMilitar";
    public string menuScene = "Menu_IA";
    public GameObject creditsPanel;

    void Start()
    {
        Time.timeScale = 1;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Play() => SceneManager.LoadScene(gameScene);

    public void PlayAgain() =>
        SceneManager.LoadScene(string.IsNullOrEmpty(GameFlow.LastGameScene) ? gameScene : GameFlow.LastGameScene);

    public void Menu() => SceneManager.LoadScene(menuScene);

    public void ToggleCredits()
    {
        if (creditsPanel) creditsPanel.SetActive(!creditsPanel.activeSelf);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
