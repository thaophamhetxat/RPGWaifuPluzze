using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Entry scene (Build Settings index 0): loads MainHall immediately in Start.
    /// GameRoot already exists by then (auto-init). No camera/UI needed here.
    /// </summary>
    public class Bootstrap : MonoBehaviour
    {
        private void Start()
        {
            SceneManager.LoadScene(GameConstants.Scenes.MainHall);
        }
    }
}
