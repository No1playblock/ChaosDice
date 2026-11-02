using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChaosDice.Tests
{
    public sealed class CombatReadabilityPlayModeTests
    {
        private static object Call(ObjectPoolManager pool,string name,params object[] args)
        {
            return typeof(ObjectPoolManager).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(pool,args);
        }
        [UnityTest] public IEnumerator NewEffects_RenderAndExpire_WithoutLegacySpawnOrUpgradeParticles()
        {
            var owner=new GameObject("ReadableEffectPlayFixture");
            try {
                var pool=owner.AddComponent<ObjectPoolManager>();
                var root=new GameObject("EffectCanvas",typeof(RectTransform),typeof(Canvas));
                root.transform.SetParent(owner.transform,false);
                Call(pool,"SetUiRootForTest",root.GetComponent<RectTransform>());
                yield return null;
                var particleRoot=owner.transform.Find("TowerCombatVfxRoot");
                Assert.That(particleRoot.Find("SpawnPopParticles"),Is.Null);
                Assert.That(particleRoot.Find("UpgradeBurstParticles"),Is.Null);
                Call(pool,"EmitSpawnPop",Vector2.zero,TowerFaction.Alley,null);
                pool.ShowSpreadRipple(Vector2.one,.75f);
                Assert.That(root.GetComponentsInChildren<CombatReadabilityGraphic>().Length,Is.EqualTo(3));
                yield return null;
                Canvas.ForceUpdateCanvases();
                foreach(var graphic in root.GetComponentsInChildren<CombatReadabilityGraphic>()) {
                    graphic.Rebuild(UnityEngine.UI.CanvasUpdate.PreRender);
                    Assert.That(graphic.canvasRenderer.GetMesh().vertexCount,Is.GreaterThan(0));
                    Assert.That(graphic.raycastTarget,Is.False);
                }
                Call(pool,"UpdateReadableEffects",1f);
                Assert.That(root.GetComponentsInChildren<CombatReadabilityGraphic>().Length,Is.Zero);
                Call(pool,"EmitSpawnPop",Vector2.zero,TowerFaction.Alley,null);
                pool.enabled=false;
                Assert.That(root.GetComponentsInChildren<CombatReadabilityGraphic>().Length,Is.Zero);
            } finally { Object.Destroy(owner); }
        }
    }
}
