using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class CombatImpactPoolTests
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        GameObject owner;
        ObjectPoolManager pool;
        object Call(string method,params object[] args)=>typeof(ObjectPoolManager).GetMethod(method,Private).Invoke(pool,args);
        int Count=>(int)typeof(ObjectPoolManager).GetProperty("ActiveRuleImpactCount",Private).GetValue(pool);
        [SetUp] public void Setup()
        {
            owner=new GameObject("ImpactPoolFixture",typeof(RectTransform));owner.SetActive(false);pool=owner.AddComponent<ObjectPoolManager>();
            typeof(ObjectPoolManager).GetField("activeUiRoot",Private).SetValue(pool,owner.GetComponent<RectTransform>());
            typeof(ObjectPoolManager).GetField("augmentCombatArt",Private).SetValue(pool,AssetDatabase.LoadAssetAtPath<AugmentCombatArt>("Assets/Resources/Combat/AugmentCombatArt.asset"));
            pool.enabled=false;
            typeof(ObjectPoolManager).GetField("initialEnemyCapacity",Private).SetValue(pool,0);
            typeof(ObjectPoolManager).GetField("initialTowerCapacity",Private).SetValue(pool,0);
            owner.SetActive(true);
        }
        [TearDown] public void Teardown()=>Object.DestroyImmediate(owner);
        [Test] public void CapacityReuse_Priority_NoStaleEnemyReference_EndCleanup()
        {
            for(var i=0;i<100;i++)Call("HandleActualRuleVisual",new RuleCombatVisualSignal(11,Vector2.zero,1,i+1,7,i+1));
            Assert.That(Count,Is.EqualTo(24));var root=owner.transform.Find("AugmentActualImpacts");var childCount=root.childCount;
            Call("HandleActualRuleVisual",new RuleCombatVisualSignal(6,Vector2.zero,1,1,7,1));Assert.That(Count,Is.EqualTo(24));
            var signals=(RuleCombatVisualSignal[])typeof(ObjectPoolManager).GetField("ruleImpactSignals",Private).GetValue(pool);
            Assert.That(System.Array.Exists(signals,s=>s.EnemyLifeId==1&&s.RuleId==6),Is.True);
            Call("UpdateRuleImpactPool",1f);Assert.That(Count,Is.Zero);
            Call("HandleActualRuleVisual",new RuleCombatVisualSignal(68,Vector2.zero,1,101,0,101));Assert.That(Count,Is.EqualTo(1));
            Assert.That(root.childCount,Is.EqualTo(childCount));Call("ClearRuleImpactPool");Assert.That(Count,Is.Zero);
        }
        [Test] public void RippleSlidingLatch_After512NewAttacks_StillWorks_RecentDuplicateRejected()
        {
            for(long i=1;i<=1500;i++)Assert.That(Call("ConsumeRippleAttack",i),Is.True);
            Assert.That(Call("ConsumeRippleAttack",1500L),Is.False);
            Assert.That(Call("ConsumeRippleAttack",1499L),Is.False);
            Assert.That(Call("ConsumeRippleAttack",1501L),Is.True);
            Call("ClearRuleImpactPool");Assert.That(Call("ConsumeRippleAttack",1501L),Is.True);
        }
        [Test] public void Art_IsExplicitlyWired_TransparentSprites_AllPresent()
        {
            Assert.That(pool.CombatArt,Is.Not.Null);
            foreach(var sprite in new[]{pool.CombatArt.Execution,pool.CombatArt.Carry,pool.CombatArt.Thorns,pool.CombatArt.ThornHit,pool.CombatArt.Core})
            {
                Assert.That(sprite,Is.Not.Null);var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
                Assert.That(importer.mipmapEnabled,Is.False);Assert.That(importer.textureCompression,Is.EqualTo(TextureImporterCompression.Uncompressed));
            }
        }
    }
}
