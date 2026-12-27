using System.Collections;
using BreachProtocol.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BreachProtocol.Tests.PlayMode
{
    public sealed class P4RuntimePerformancePlayModeTests
    {
        [UnityTest]
        public IEnumerator 第十六关静态装饰合批后保留出生点导航与玩家交互()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
            for (int i = 0; i < 40; i++)
            {
                yield return null;
                if (BreachGame.Instance && Object.FindObjectOfType<MainMenuController>())
                    break;
            }
            BreachGame game = BreachGame.Instance;
            game.Progress.HighestUnlockedStage = 20;
            Assert.That(game.StartCampaign(0, 16), Is.True);
            for (int i = 0; i < 180; i++)
            {
                yield return null;
                if (SceneManager.GetActiveScene().name == "Arena" && game.Arena != null &&
                    game.Arena.Player != null && game.Arena.Wave != null)
                    break;
            }
            ArenaController arena = game.Arena;
            arena.Wave.Stop();
            Assert.That(arena.StaticBatchCombinedRenderers, Is.GreaterThan(100));
            Assert.That(arena.StaticBatchCount, Is.GreaterThan(0));
            Assert.That(GameObject.Find("玩家"), Is.Not.Null);
            Assert.That(arena.Player.GetComponent<CharacterController>().enabled, Is.True);
            Assert.That(NavMesh.SamplePosition(arena.Player.transform.position, out NavMeshHit hit, 2f,
                NavMesh.AllAreas), Is.True);
            Assert.That(Mathf.Abs(hit.position.y - arena.Player.transform.position.y), Is.LessThan(1.5f));
            Time.timeScale = 1f;
        }
    }
}
