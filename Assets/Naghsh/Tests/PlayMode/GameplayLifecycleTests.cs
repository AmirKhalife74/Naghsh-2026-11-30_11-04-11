using System.Collections;
using Naghsh.Presentation;
using Naghsh.Engine;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Naghsh.Tests
{
    public sealed class GameplayLifecycleTests
    {
        [UnityTest]
        public IEnumerator SceneLoadsResetsSwitchesAndCleansUp()
        {
            yield return SceneManager.LoadSceneAsync("Assets/Naghsh/Scenes/Gameplay.unity", LoadSceneMode.Single);
            yield return null;
            var controller = Object.FindAnyObjectByType<GameplayController>(); Assert.IsNotNull(controller);
            // The shared scene now opens on the production chapter; the development fixtures keep
            // their explicit entry point, so this lifecycle test enters them deliberately.
            controller.LoadLevel(0); yield return null;
            var session = controller.Session;
            Assert.AreEqual("dev-shapes-01", session.State.LevelId); Assert.AreEqual(2, controller.EntityViewCount);
            var snapshot = session.Definition; var original = snapshot.Entities[0].X;
            session.State.Entities["shape-0"].X = 555; controller.RefreshEntities();
            GameObject.Find("Reset").GetComponent<Button>().onClick.Invoke(); yield return null;
            Assert.AreEqual(original, session.State.Entities["shape-0"].X); Assert.AreEqual(original, snapshot.Entities[0].X);
            GameObject.Find("Next DEV Level").GetComponent<Button>().onClick.Invoke(); yield return null;
            Assert.AreEqual("dev-shapes-02", session.State.LevelId); Assert.AreEqual(3, controller.EntityViewCount);
            Assert.AreEqual(3, GameObject.Find("Entity Container").transform.childCount);
            controller.LoadLevel(0); yield return null;
            Assert.AreEqual(2, GameObject.Find("Entity Container").transform.childCount);
            Assert.AreEqual(original, session.State.Entities["shape-0"].X);
            var host = SceneManager.CreateScene("Lifecycle Test Host");
            SceneManager.SetActiveScene(host);
            yield return SceneManager.UnloadSceneAsync("Gameplay"); yield return null;
            Assert.IsNull(session.State); Assert.IsFalse(session.IsInitialized);
            Assert.IsNull(Object.FindAnyObjectByType<GameplayController>());
        }
    }
}
