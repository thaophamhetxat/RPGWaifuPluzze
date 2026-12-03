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
            SceneManager.LoadScene(GameConstants.Scenes.Bag);
        }

        public void OpenHero()
        {
            SceneManager.LoadScene(GameConstants.Scenes.Hero);
        }

        public void OpenHeroCostume()
        {
            SceneManager.LoadScene(GameConstants.Scenes.HeroCostume);
        }

        public void OpenMainHall()
        {
            SceneManager.LoadScene(GameConstants.Scenes.MainHall);
        }

        public void OpenBattle()
        {
            SceneManager.LoadScene(GameConstants.Scenes.Battle);
        }

        public void OpenMatch3Battle()
        {
            SceneManager.LoadScene(GameConstants.Scenes.Match3Battle);
        }
    }
}
