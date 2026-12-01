using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Handles scene navigation between MainHall and Bag by scene name.
    /// </summary>
    public class SceneNavigator : MonoBehaviour
    {
        public void OpenBag()
        {
            SceneManager.LoadScene("Bag");
        }

        public void OpenHero()
        {
            SceneManager.LoadScene("Hero");
        }

        public void OpenHeroCostume()
        {
            SceneManager.LoadScene("HeroCostume");
        }

        public void OpenMainHall()
        {
            SceneManager.LoadScene("MainHall");
        }
    }
}
