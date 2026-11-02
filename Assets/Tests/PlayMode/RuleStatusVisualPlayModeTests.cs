using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChaosDice.Tests
{
    public sealed class RuleStatusVisualPlayModeTests
    {
        [UnityTest] public IEnumerator StatusBadges_ExpireAndPoolDisableClearsThem()
        {
            var host=new GameObject("StatusVisualFixture",typeof(RectTransform));
            try
            {
                var status=host.AddComponent<EnemyStatusSystem>();
                var visual=host.AddComponent<EnemyStatusVisual>();
                status.ApplyStatus(1,StatusKind.Stop,0,0.1f,StatusCategory.Augment,34);
                visual.Render(status.GetActiveKinds(1),status.HasSource(1,34));
                Assert.That(host.transform.Find("EnemyStatusLayer/FrozenDiamond").gameObject.activeSelf,Is.True);
                Assert.That(host.transform.Find("EnemyStatusLayer/StunOrbit").gameObject.activeSelf,Is.False);
                yield return null;
                status.Tick(0.11f);visual.Render(status.GetActiveKinds(1),status.HasSource(1,34));
                Assert.That(host.transform.Find("EnemyStatusLayer/FrozenDiamond").gameObject.activeSelf,Is.False);
                visual.Render(StatusKind.Stop|StatusKind.Dot|StatusKind.Displace,false);
                Assert.That(host.transform.Find("EnemyStatusLayer/StunOrbit").gameObject.activeSelf,Is.True);
                host.SetActive(false);host.SetActive(true);visual.Render(StatusKind.None,false);
                foreach(Transform badge in host.transform.Find("EnemyStatusLayer")) Assert.That(badge.gameObject.activeSelf,Is.False);
                Assert.That(host.transform.Find("EnemyStatusLayer").childCount,Is.EqualTo(8),"Pool reuse must not duplicate badges.");
            }
            finally { Object.Destroy(host); }
        }

        [UnityTest] public IEnumerator SpikeField_OnlyItsRuntimeRootIsCreated_AndEndsWithWave()
        {
            var parent=new GameObject("EntityLayerFixture",typeof(RectTransform));
            try
            {
                var sibling=new GameObject("UserOwnedSibling",typeof(RectTransform));sibling.transform.SetParent(parent.transform,false);
                var root=new GameObject("SpikeFieldFixture",typeof(RectTransform),typeof(SpikeFieldVisual));root.transform.SetParent(parent.transform,false);
                var art=ScriptableObject.CreateInstance<AugmentCombatArt>();
                typeof(AugmentCombatArt).GetField("thorns",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(art,ChaosVisuals.SquareSprite);
                var visual=root.GetComponent<SpikeFieldVisual>();visual.Render(true,2.75f,-2f,-0.7f,art);
                Assert.That(root.transform.childCount,Is.EqualTo(6));
                Assert.That(root.activeSelf,Is.True);yield return null;
                visual.Render(false,2.75f,-2f,-0.7f,art);Assert.That(root.activeSelf,Is.False);
                Assert.That(parent.transform.childCount,Is.EqualTo(2));Assert.That(parent.transform.GetChild(0).name,Is.EqualTo("UserOwnedSibling"));
                Object.Destroy(art);
            }
            finally { Object.Destroy(parent); }
        }
    }
}
