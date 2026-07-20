using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChaosDice.Tests
{
    public sealed class ObjectPoolManagerPlayModeTests
    {
        [UnityTest]
        public IEnumerator ReleasedTowerViewIsReusedFromSingleRuntimeRoot()
        {
            var managerObject = new GameObject("ObjectPoolManagerPlayModeTest");
            var uiRootObject = new GameObject("UiRoot", typeof(RectTransform));

            try
            {
                var manager = managerObject.AddComponent<ObjectPoolManager>();
                var uiRoot = uiRootObject.GetComponent<RectTransform>();
                manager.SetUiRoot(uiRoot);
                yield return null;

                var inactiveRoot = managerObject.transform.Find("InactivePooledViews");
                Assert.That(inactiveRoot, Is.Not.Null);
                Assert.That(inactiveRoot.gameObject.activeSelf, Is.False);
#if UNITY_EDITOR
                Assert.That(inactiveRoot.gameObject.hideFlags & HideFlags.DontSaveInEditor, Is.Not.Zero);
#endif

                var rented = manager.GetTowerView(uiRoot, "Tower_Test");
                Assert.That(rented.activeSelf, Is.True);
                Assert.That(rented.transform.parent, Is.EqualTo(uiRoot));

                manager.ReleaseView(rented);
                Assert.That(rented.activeSelf, Is.False);
                Assert.That(rented.transform.parent, Is.EqualTo(inactiveRoot));

                for (var i = 0; i < 31; i++)
                {
                    manager.GetTowerView(uiRoot, "Tower_Queued_" + i);
                }

                var rentedAgain = manager.GetTowerView(uiRoot, "Tower_Test_Reused");
                Assert.That(rentedAgain, Is.SameAs(rented));
            }
            finally
            {
                Object.Destroy(managerObject);
                Object.Destroy(uiRootObject);
            }
        }
    }
}
