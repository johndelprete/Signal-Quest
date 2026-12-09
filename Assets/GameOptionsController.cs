using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOptionsController : MonoBehaviour
{
    public void OpenSettings()
{
    SettingsState.cursorWasVisible = Cursor.visible;
    SettingsState.cursorWasLocked = Cursor.lockState;

    Time.timeScale = 0f;
    SettingsState.openedFromGame = true;

    SceneManager.LoadScene(
        "Settings",
        LoadSceneMode.Additive
    );
}

    public void QuitToMainMenu () {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
}
