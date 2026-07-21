using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class ObjectPoolManagerEditModeTests
    {
        [Test]
        public void SetUiRootDoesNotCreateRuntimePoolObjectsInEditMode()
        {
            var managerObject = new GameObject("ObjectPoolManagerTest");
            var uiRootObject = new GameObject("UiRoot", typeof(RectTransform));

            try
            {
                var manager = managerObject.AddComponent<ObjectPoolManager>();
                manager.SetUiRoot(uiRootObject.GetComponent<RectTransform>());

                Assert.That(managerObject.transform.Find("InactivePooledViews"), Is.Null);
                Assert.That(managerObject.transform.childCount, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(uiRootObject);
                Object.DestroyImmediate(managerObject);
            }
        }
    }
}
