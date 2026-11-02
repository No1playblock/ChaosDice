using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using BigInteger = System.Numerics.BigInteger;
namespace ChaosDice.Tests
{
    public sealed class ThriftyMerchantDirectiveTests
    {
        [Test] public void FixedMerchantRateDoesNotRampOrUseTheOldRollCostCap()
        {
            var owner = new GameObject("FixedMerchantRate"); owner.SetActive(false);
            try
            {
                var rules=owner.AddComponent<RuleDraftSystem>();var board=owner.AddComponent<BoardSystem>();
                typeof(RuleDraftSystem).GetField("allRules",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(rules,RuleDraftSystem.CreateDefaultRules());
                board.Configure(new TowerDefinition[0],null,rules,null);var tower=new TowerInstance{TotalInvested=1000};
                Assert.That(board.GetSellRefund(tower),Is.EqualTo((BigInteger)500));rules.DebugGrantRuleById(23);
                rules.UpdateCurrentTowerRollCost(20);Assert.That(board.GetSellRefund(tower),Is.EqualTo((BigInteger)700));
                rules.NotifyTowerSold(Vector2.zero);rules.NotifyTowerSold(Vector2.zero);rules.EndWaveRuntime();
                Assert.That(board.GetSellRefund(tower),Is.EqualTo((BigInteger)700));Assert.That(rules.SellRefundRateAdd,Is.Zero);
                Assert.That(RuleBehaviorRegistry.IsImplemented("ThriftyMerchant"),Is.True);
            }
            finally { Object.DestroyImmediate(owner); }
        }
    }
}
