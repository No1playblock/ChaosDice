#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class Legacy31CombatSemanticTests : Legacy31Fixture
    {
        [Test] public void Rule01_Claw_CapsPerEnemy_ChangesActualHp_AndCleanupRemovesStack()
        {
            Grant(1); var a = Enemy(1); var b = Enemy(2);
            for (var i = 1; i <= 7; i++) HitAndAssert(a, 100 * (1 + .08f * Math.Min(5, i)));
            Assert.That(rules.RuntimeState.GetEnemyDamageTakenMultiplier(b.Id), Is.EqualTo(1));
            HitAndAssert(b, 108);
            rules.RemoveEnemyRuntime(a.Id);
            Assert.That(rules.RuntimeState.GetEnemyDamageTakenMultiplier(a.Id), Is.EqualTo(1));
            HitAndAssert(a, 108);
        }

        [Test] public void Rule02_Hunter_OnlyKillerGetsCritChance_ExpiresAndRefreshes()
        {
            Grant(2);
            Assert.That(TowerMods(7, 0).TowerCritChanceAdd, Is.Zero);
            rules.FireTrigger(RuleTrigger.OnEnemyKilled, new RuleTriggerArgs(sourceId: 7, targetId: 1, time: 1));
            Assert.That(TowerMods(7, 1.99f).TowerCritChanceAdd, Is.EqualTo(.30f));
            Assert.That(TowerMods(8, 2).TowerCritChanceAdd, Is.Zero);
            rules.FireTrigger(RuleTrigger.OnEnemyKilled, new RuleTriggerArgs(sourceId: 7, targetId: 2, time: 3));
            Assert.That(TowerMods(7, 5.99f).TowerCritChanceAdd, Is.EqualTo(.30f));
            Assert.That(TowerMods(7, 6).TowerCritChanceAdd, Is.Zero);
            rules.FireTrigger(RuleTrigger.OnEnemyKilled, new RuleTriggerArgs(sourceId: 0, time: 7));
            Assert.That(TowerMods(7, 7).TowerCritChanceAdd, Is.Zero);
        }

        [Test] public void Rule03_Combo_FrameCapsAtFifteen_SeparateTowers_IdleResets()
        {
            Grant(3);
            for (var i = 1; i <= 18; i++)
            {
                var f = new RuleAttackFrame();
                rules.FireTrigger(RuleTrigger.OnTowerAttack, new RuleTriggerArgs(sourceId: 7, attackFrame: f));
                Assert.That(f.DamageMultiplier, Is.EqualTo(1 + .02f * Math.Min(i, 15)).Within(.00001f));
            }
            Assert.That(TowerMods(8, 0).TowerDamageMultiplier, Is.EqualTo(1));
            rules.ResetTowerRuntime(7, RuleRuntimeReset.OnIdle);
            Assert.That(TowerMods(7, 0).TowerDamageMultiplier, Is.EqualTo(1));
            var next = new RuleAttackFrame();
            rules.FireTrigger(RuleTrigger.OnTowerAttack, new RuleTriggerArgs(sourceId: 7, attackFrame: next));
            Assert.That(next.DamageMultiplier, Is.EqualTo(1.02f).Within(.00001f));
        }

        [TestCase(1000,125f)] [TestCase(500,112.5f)]
        public void Rule04_CurrentHpBonus_UsesCurrentNotMaximum_AndAppliesHp(int current, float expected)
        { Grant(4); HitAndAssert(Enemy(1, current, 1000), expected); }

        [Test] public void Rule03_ActualHits_AreTwoPercentStepsRatherThanMultiplyingPreviousStepAgain()
        {
            Grant(3); var enemy = Enemy(1);
            HitAndAssert(enemy, 102);
            HitAndAssert(enemy, 104);
            HitAndAssert(enemy, 106);
            // Current CalculateDamage reads the previous runtime multiplier and then the new frame;
            // execution must determine whether the second application incorrectly yields 106.08.
        }

        [Test] public void Rule07_Frenzy_NonCritNoOp_CritStacksRefreshAndExpire()
        {
            Grant(7);
            rules.FireTrigger(RuleTrigger.OnTowerAttack, new RuleTriggerArgs(sourceId: 7, time: 1, isCrit: false, attackFrame: new RuleAttackFrame()));
            Assert.That(TowerMods(7, 1).TowerAttackSpeedMultiplier, Is.EqualTo(1));
            foreach (var t in new[] { 1f, 1.5f })
                rules.FireTrigger(RuleTrigger.OnTowerAttack, new RuleTriggerArgs(sourceId: 7, time: t, isCrit: true, attackFrame: new RuleAttackFrame()));
            Assert.That(TowerMods(7, 2.49f).TowerAttackSpeedMultiplier, Is.EqualTo(1.69f).Within(.00001f));
            Assert.That(TowerMods(8, 2).TowerAttackSpeedMultiplier, Is.EqualTo(1));
            Assert.That(TowerMods(7, 2.5f).TowerAttackSpeedMultiplier, Is.EqualTo(1));
        }

        [Test] public void Rule08_Scope_ExactRangeAndFarthestLegalTarget_RevocationRestoresSelection()
        {
            var y = board.GetBaseBoundaryY();
            var near = Enemy(1); near.Position = new Vector2(0, y + 2);
            var far = Enemy(2); far.Position = new Vector2(0, y + 3.3f);
            var outside = Enemy(3); outside.Position = new Vector2(0, y + 3.6f);
            Assert.That(Call(combat, "FindTarget", tower, definition, enemies), Is.SameAs(near));
            Grant(8);
            Assert.That((float)Call(combat, "GetTowerRange", tower, definition), Is.EqualTo(3.45f).Within(.00001f));
            Assert.That(Call(combat, "FindTarget", tower, definition, enemies), Is.SameAs(far));
            rules.DebugRevokeRuleById(8);
            Assert.That((float)Call(combat, "GetTowerRange", tower, definition), Is.EqualTo(3));
            Assert.That(Call(combat, "FindTarget", tower, definition, enemies), Is.SameAs(near));
        }

        [TestCase(9,120f,.9f)] [TestCase(14,180f,.7f)]
        public void Rule09_14_IndependentDamageAndRate_ApplyHp_RevocationRestores(int id, float damage, float rate)
        {
            Grant(id); HitAndAssert(Enemy(1), damage);
            Assert.That(rules.TowerAttackIntervalMultiplier, Is.EqualTo(1 / rate).Within(.00001f));
            rules.DebugRevokeRuleById(id); HitAndAssert(Enemy(2), 100);
            Assert.That(rules.TowerAttackIntervalMultiplier, Is.EqualTo(1));
        }

        [TestCase(9,2.2222222f)] [TestCase(14,2.857143f)]
        public void Rule09_14_RealCombatAssignsRateDividedCooldown(int id, float expected)
        {
            Grant(id); Assert.That(board.TryAddTower(TowerFaction.Sniper), Is.True);
            var source = board.Towers[0]; source.Cooldown = 0;
            var enemy = Enemy(1); enemy.Position = new Vector2(0, board.GetBaseBoundaryY() + 1);
            combat.AdvanceCombat(.01f);
            Assert.That(source.Cooldown, Is.EqualTo(expected).Within(.00001f));
        }

        [Test] public void Rule10_CritRamp_Caps_SeparateTower_NonCritResetIsProductionPath()
        {
            Grant(10);
            for (var i = 1; i <= 7; i++)
            {
                rules.FireTrigger(RuleTrigger.OnTowerAttack, new RuleTriggerArgs(sourceId: 7, isCrit: true, attackFrame: new RuleAttackFrame()));
                Assert.That(TowerMods(7, 0).TowerCritMultiplierAdd, Is.EqualTo(.2f * Math.Min(i, 5)).Within(.00001f));
            }
            Assert.That(TowerMods(8, 0).TowerCritMultiplierAdd, Is.Zero);
            // The real attack has CritChance=0, therefore CalculateDamage performs OnNonCrit reset.
            HitAndAssert(Enemy(1), 100);
            Assert.That(TowerMods(7, 0).TowerCritMultiplierAdd, Is.Zero);
        }

        [TestCase(0f,100f)] [TestCase(.5f,120f)] [TestCase(1f,140f)]
        public void Rule12_Snipe_FrameUsesFinalRangeRatio_ZeroIsNoOp(float ratio, float expected)
        {
            Grant(12); var f = new RuleAttackFrame();
            rules.FireTrigger(RuleTrigger.OnTowerAttack, new RuleTriggerArgs(sourceId: 7, normalizedDistance: ratio, attackFrame: f));
            Assert.That(100 * f.DamageMultiplier, Is.EqualTo(expected).Within(.00001f));
        }

        [Test] public void Rule15_Ember_RealHitRegistersTargetDot_TicksThreeTimesAndExpires()
        {
            Grant(15); var a = Enemy(1, 1000, 1000); var b = Enemy(2, 1000, 1000);
            var args = new object[] { tower, definition, a, 0, 1, true, false, 0f, 0f, 0, -1f };
            var damage = (BigDyadic)Call(combat, "CalculateDamage", args);
            Assert.That((float)args[7], Is.EqualTo(.05f)); Assert.That((float)args[8], Is.EqualTo(3));
            Apply(a, damage, (float)args[7], (float)args[8]);
            Assert.That(rules.HasRuleDot(a.Id), Is.True); Assert.That(rules.HasRuleDot(b.Id), Is.False);
            Assert.That(rules.RuntimeState.GetDotRemaining(a.Id), Is.EqualTo(3));
            rules.AdvanceRuleDots(.99f, combat); Assert.That(a.Hp.ToSingle(), Is.EqualTo(900));
            rules.AdvanceRuleDots(.01f, combat); Assert.That(a.Hp.ToSingle(), Is.EqualTo(895).Within(.001f));
            rules.AdvanceRuleDots(1, combat); rules.AdvanceRuleDots(1, combat);
            Assert.That(a.Hp.ToSingle(), Is.EqualTo(885).Within(.001f));
            Assert.That(rules.HasRuleDot(a.Id), Is.False);
            rules.AdvanceRuleDots(10, combat); Assert.That(a.Hp.ToSingle(), Is.EqualTo(885).Within(.001f));
            Assert.That(b.Hp.ToSingle(), Is.EqualTo(1000));
        }

        [TestCase(17,14f)] [TestCase(21,22f)]
        public void Rule17_21_RealDotTick_IndependentDamage_NoDirectDamageBonus(int id, float expectedDot)
        {
            Grant(id); var a = Enemy(1, 1000, 1000); var b = Enemy(2, 1000, 1000);
            Assert.That(combat.ProcessRuleDotTick(Dot(a.Id)), Is.True);
            Assert.That(a.Hp.ToSingle(), Is.EqualTo(1000 - expectedDot).Within(.001f));
            HitAndAssert(b, 100);
            Assert.That(combat.ProcessRuleDotTick(Dot(999)), Is.False);
        }

        [Test] public void Rule15_ExistingBurnBadge_ShowsRealRemainingDuration_ThenHides()
        {
            Grant(15); var a = Enemy(1, 1000, 1000);
            var args = new object[] { tower, definition, a, 0, 1, true, false, 0f, 0f, 0, -1f };
            var damage = (BigDyadic)Call(combat, "CalculateDamage", args);
            Apply(a, damage, (float)args[7], (float)args[8]);
            var go = new GameObject("BurnBadgeFixture", typeof(RectTransform)); go.transform.SetParent(owner.transform, false);
            var visual = go.AddComponent<EnemyStatusVisual>();
            visual.Render(rules.HasRuleDot(a.Id) ? StatusKind.Dot : StatusKind.None, false);
            visual.RenderDotDuration(rules.RuntimeState.GetDotRemaining(a.Id));
            var badge = go.transform.Find("EnemyStatusLayer/DotSquare");
            Assert.That(badge.gameObject.activeSelf, Is.True);
            Assert.That(badge.GetComponentInChildren<TMPro.TMP_Text>(true).text, Does.Contain("3.0s"));
            rules.AdvanceRuleDots(1, combat); rules.AdvanceRuleDots(1, combat); rules.AdvanceRuleDots(1, combat);
            visual.Render(rules.HasRuleDot(a.Id) ? StatusKind.Dot : StatusKind.None, false);
            Assert.That(badge.gameObject.activeSelf, Is.False);
            // Production renderer + real rule state; a live WaveSystem/pooled-view PlayMode check is still required.
        }

        [TestCase(1,100f)] [TestCase(2,105f)] [TestCase(4,115f)]
        public void Rule19_Multikill_CountsAdditionalTargets_ActualHp(int hitCount, float expected)
        { Grant(19); HitAndAssert(Enemy(1), expected, hitCount); }

        [Test] public void Rule20_Curse_OnlyDotAffectedTarget_DirectAndDotDamage_ExpiryRemovesBenefit()
        {
            Grant(20); var a = Enemy(1, 1000, 1000); var b = Enemy(2, 1000, 1000);
            HitAndAssert(b, 100);
            rules.ApplyOrRefreshRuleDot(Dot(a.Id));
            Assert.That(rules.HasRuleDot(a.Id), Is.True);
            HitAndAssert(a, 120);
            rules.AdvanceRuleDots(1, combat); Assert.That(a.Hp.ToSingle(), Is.EqualTo(868).Within(.001f));
            rules.AdvanceRuleDots(1, combat); rules.AdvanceRuleDots(1, combat);
            Assert.That(rules.HasRuleDot(a.Id), Is.False);
            HitAndAssert(a, 100);
        }

        [Test] public void Rule29_ThreeActualPaidCommits_StackOncePerTier_CancelAndRepeatNoOp()
        {
            Grant(29); economy.AddGold(10000);
            Assert.That(board.TryAddTower(TowerFaction.Sniper), Is.True);
            var target = board.Towers[0]; var upgrades = owner.AddComponent<TowerUpgradeSystem>();
            upgrades.PersistPending = false; upgrades.Configure(board, economy, rules);
            Assert.That(upgrades.BeginUpgrade(target.Slot), Is.True);
            Assert.That(upgrades.CancelQuote(), Is.True);
            Assert.That(rules.TowerDamageMultiplier, Is.EqualTo(1));
            for (var i = 1; i <= 3; i++)
            {
                Assert.That(upgrades.BeginUpgrade(target.Slot), Is.True);
                Assert.That(upgrades.ConfirmPayment(), Is.True);
                if (upgrades.Phase != UpgradePhase.Idle) Assert.That(upgrades.SelectOption(0), Is.True);
                Assert.That(target.Tier, Is.EqualTo(i));
                Assert.That(rules.TowerDamageMultiplier, Is.EqualTo(Mathf.Pow(1.013f, i)).Within(.00001f));
                Assert.That(upgrades.SelectOption(0), Is.False);
                Assert.That(rules.RuntimeState.Get(29).StackCount, Is.EqualTo(i));
            }
            rules.EndWaveRuntime();
            Assert.That(rules.TowerDamageMultiplier, Is.EqualTo(1.039509f).Within(.00001f));
        }

        [TestCase(100,100f)] [TestCase(51,100f)] [TestCase(50,130f)] [TestCase(49,130f)]
        public void Rule63_RealHpBoundary_ChangesActualDamage(int remaining, float expected)
        {
            Grant(63); hp.Repair(hp.MaxHp);
            if (remaining < hp.Hp) hp.Damage(hp.Hp - remaining);
            SynchronizeBaseHp();
            HitAndAssert(Enemy(1), expected);
            // Deliberately a red-test candidate: current ApplyRuleToModifiers appears unconditional.
            // Do not alter expected values or mutate rule data to hide that production gap.
        }

        [Test] public void Rule63_HealingLeavesCondition_ActualDamageReturnsToBase()
        {
            Grant(63); hp.Repair(hp.MaxHp); hp.Damage(51);
            SynchronizeBaseHp();
            HitAndAssert(Enemy(1), 130);
            hp.Repair(hp.MaxHp);
            SynchronizeBaseHp();
            HitAndAssert(Enemy(2), 100);
        }

        [Test] public void Rule63_Hysteresis_50Arms_51Retains_52Releases_DamageAndInfoAgree()
        {
            Grant(63); hp.Repair(hp.MaxHp); hp.Damage(50);
            SynchronizeBaseHp(); HitAndAssert(Enemy(1), 130); AssertCliffInfo(true);
            hp.Repair(1);
            SynchronizeBaseHp(); HitAndAssert(Enemy(2), 130); AssertCliffInfo(true);
            hp.Repair(1);
            SynchronizeBaseHp(); HitAndAssert(Enemy(3), 100); AssertCliffInfo(false);
        }

        private void SynchronizeBaseHp()
        {
            // Integration dependency: the proposed #63 fix exposes this production input API.
            // Do not set private modifier fields or simulate the expected multiplier in the fixture.
            var update = typeof(RuleDraftSystem).GetMethod("UpdateBaseHp", BindingFlags.Instance | BindingFlags.Public);
            Assert.That(update, Is.Not.Null, "Integrate the proposed real HP input path before running these tests.");
            update.Invoke(rules, new object[] { hp.Hp, hp.MaxHp });
            rules.RefreshActivationFeedback(economy.Gold, hp.Hp, hp.MaxHp, false);
        }
        private void AssertCliffInfo(bool active)
        {
            var text = RuleNumericFeedback.Read(rules.GetRuleById(63), rules, board, wave, economy.Gold, hp.Hp, hp.MaxHp);
            StringAssert.Contains(active ? "활성 1" : "활성 0", text);
        }
    }
}
#endif
