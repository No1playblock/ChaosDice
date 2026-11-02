using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChaosDice.Tests
{
    public sealed class TowerUpgradePresentationPlayModeTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static object Call(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, Private).Invoke(target, args);

        [UnityTest]
        public IEnumerator ThreeFactionsAtBothSpeedsKeepAttackFrameOriginAndHitCallback()
        {
            var originalScale = Time.timeScale;
            var owner = new GameObject("UpgradePresentationAttackComparison");
            var pool = owner.AddComponent<ObjectPoolManager>();
            try
            {
                foreach (var speed in new[] { 1, 2 })
                foreach (var faction in new[] { TowerFaction.Alley, TowerFaction.Sniper, TowerFaction.Witch })
                {
                    Time.timeScale = speed;
                    var a = pool.GetTowerView(owner.transform, "ResponseOff", faction);
                    var b = pool.GetTowerView(owner.transform, "ResponseOn", faction);
                    var ta = new TowerInstance { Id = 1, Slot = 0, Faction = faction, View = a };
                    var tb = new TowerInstance { Id = 2, Slot = 1, Faction = faction, View = b };
                    Call(pool, "BindTowerPresentation", ta);
                    Call(pool, "BindTowerPresentation", tb);
                    var pa = a.GetComponent<FactionTowerPrefabView>();
                    var pb = b.GetComponent<FactionTowerPrefabView>();
                    var badgeScale = pb.TierLabel.transform.parent.localScale;
                    var origin = pb.MuzzleAnchor.position;
                    pool.ConfigureTowerAnimator(a, faction);
                    pool.ConfigureTowerAnimator(b, faction);
                    yield return null;
                    var frameA = -1;
                    var frameB = -1;
                    var hitA = 0;
                    var hitB = 0;
                    var target = new Vector2(0f, 2f);
                    pool.PlayTowerAttack(faction, Vector2.zero, target, 0f, a,
                        () => { frameA = Time.frameCount; hitA++; });
                    pool.PlayTowerAttack(faction, Vector2.zero, target, 0f, b,
                        () => { frameB = Time.frameCount; hitB++; });
                    tb.Tier++;
                    Call(pool, "BindTowerPresentation", tb);
                    var display = b.GetComponent<TowerUpgradePresentation>();
                    Call(display, "Request", tb);
                    // Refresh while the animation event is pending must not cancel or restart it.
                    pool.ConfigureTowerAnimator(b, faction);
                    yield return new WaitForSecondsRealtime(0.1f);
                    Assert.That(pb.MuzzleAnchor.position, Is.EqualTo(origin), faction + " at " + speed);
                    yield return new WaitForSecondsRealtime(0.5f);
                    Assert.That(hitA, Is.EqualTo(1));
                    Assert.That(hitB, Is.EqualTo(hitA));
                    Assert.That(frameB, Is.EqualTo(frameA), faction + " hit timing at " + speed);
                    Assert.That(pb.TierLabel.transform.parent.localScale, Is.EqualTo(badgeScale));
                    var starts = display.GetType().GetProperty("StartCount", Private).GetValue(display, null);
                    Call(display, "Request", tb);
                    yield return null;
                    Assert.That(display.GetType().GetProperty("StartCount", Private).GetValue(display, null), Is.EqualTo(starts));
                    tb.Tier++;
                    Call(pool, "BindTowerPresentation", tb);
                    Call(display, "Request", tb);
                    yield return new WaitForSecondsRealtime(0.06f);
                    Call(display, "OnApplicationPause", true);
                    Assert.That(pb.TierLabel.transform.parent.localScale, Is.EqualTo(badgeScale));
                    var beforeResume = display.GetType().GetProperty("StartCount", Private).GetValue(display, null);
                    Call(display, "OnApplicationPause", false);
                    Call(display, "Request", tb);
                    yield return null;
                    Assert.That(display.GetType().GetProperty("StartCount", Private).GetValue(display, null), Is.EqualTo(beforeResume));
                    tb.Tier++;
                    Call(pool, "BindTowerPresentation", tb);
                    Call(display, "Request", tb);
                    yield return new WaitForSecondsRealtime(0.06f);
                    b.SetActive(false);
                    Assert.That(pb.TierLabel.transform.parent.localScale, Is.EqualTo(badgeScale));
                    pool.ReleaseView(a);
                    pool.ReleaseView(b);
                    yield return null;
                }
            }
            finally
            {
                Time.timeScale = originalScale;
                Object.Destroy(owner);
            }
        }
    }
}
