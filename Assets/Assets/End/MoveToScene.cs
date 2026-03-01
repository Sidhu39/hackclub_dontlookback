using UnityEngine;
using UnityEngine.SceneManagement; //

public class SceneLoader : MonoBehaviour
{
    // Function to load a scene by its name
    public void LoadSpecificScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName); //
    }

    // Function to load a scene by its build index
    public void LoadSceneByIndex(int sceneIndex)
    {
        SceneManager.LoadScene(sceneIndex);
    }
}
