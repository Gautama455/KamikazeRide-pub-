using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private GameObject[] _gameMenus;

    public void OpenMenu(GameObject currentMenu)
    {
        foreach (GameObject menu in _gameMenus)
        {
            if (menu != currentMenu)
                menu.SetActive(false);
        }

        currentMenu.SetActive(true);
    }

    public void LoadLevel(int level)
    {
        SceneManager.LoadScene(level);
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
