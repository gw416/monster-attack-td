using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MonsterAttackTD.Tests
{
    /// <summary>The theme plays on the title screen only.</summary>
    public class TitleMusicTests
    {
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            GameManager.LayoutChoice = -1;
            GameManager.DifficultyChoice = -1;
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Theme_PlaysOnTitle_FadesOutInGame_AndComesBack()
        {
            Assert.IsNotNull(Resources.Load<AudioClip>("Music/TitleTheme"), "Render it with Monster Attack TD > Render Title Music");
            GameManager.ShowTitleOnLoad = true;
            SceneManager.LoadScene("Main");
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsTrue(TitleMusic.IsPlaying, "Music on the title screen");

            var hud = Object.FindFirstObjectByType<Hud>();
            hud.OpenNewGame();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsTrue(TitleMusic.IsPlaying, "Music carries on while choosing a path");

            hud.StartChosenGame(0, 0); // a different map, so the scene reloads
            yield return null;
            yield return null;
            Assert.IsFalse(GameManager.Instance.AtTitle);
            Assert.IsTrue(TitleMusic.IsPlaying, "Music fades rather than cutting off");
            yield return new WaitForSecondsRealtime(3f);
            Assert.IsFalse(TitleMusic.IsPlaying, "No title music during the game");

            GameManager.Instance.ReturnToTitle();
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsTrue(TitleMusic.IsPlaying, "Music returns with the main menu");
            Assert.AreEqual(1, Object.FindObjectsByType<TitleMusic>(FindObjectsSortMode.None).Length);
        }

        [UnityTest]
        public IEnumerator SoundButton_OnTitle_Mutes()
        {
            bool before = Sfx.Muted;
            GameManager.ShowTitleOnLoad = true;
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
            Sfx.Muted = false;
            var button = GameObject.Find("Title Screen/Title Sound").GetComponent<UnityEngine.UI.Button>();
            button.onClick.Invoke();
            Assert.IsTrue(Sfx.Muted);
            Assert.AreEqual(0f, AudioListener.volume);
            button.onClick.Invoke();
            Assert.IsFalse(Sfx.Muted);
            Sfx.Muted = before;
        }
    }
}
