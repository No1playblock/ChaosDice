#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using BigInteger = System.Numerics.BigInteger;
using Object = UnityEngine.Object;

namespace ChaosDice.Tests
{
    // STAGED ONLY: copy into the existing ChaosDice.Tests EditMode assembly after review.
    // This fixture reads the production CSV. It never changes rule definitions or PlayerPrefs.
    public abstract class Legacy31Fixture
    {
        protected const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        protected GameObject owner;
        protected RuleDraftSystem rules;
        protected BoardSystem board;
        protected WaveSystem wave;
        protected TowerCombat combat;
        protected EconomySystem economy;
        protected BaseHPSystem hp;
        protected TowerDefinition definition;
        protected TowerInstance tower;
        protected List<EnemyRuntime> enemies;
        protected float now;
        private UnityEngine.Random.State random;

        [SetUp] public void SetupLegacy31()
        {
            random = UnityEngine.Random.state;
            owner = new GameObject("Legacy31SemanticFixture");
            owner.SetActive(false);
            rules = owner.AddComponent<RuleDraftSystem>();
            var defaults = RuleDraftSystem.CreateDefaultRules();
            var parser = typeof(RuleDraftSystem).Assembly.GetType("ChaosDice.RuleDatabaseCsv")
                .GetMethod("ParseOrDefault", BindingFlags.Static | BindingFlags.NonPublic);
            var data = (RuleDefinition[])parser.Invoke(null, new object[] {
                File.ReadAllText("Assets/StreamingAssets/Balance/rule_database.csv"), defaults });
            Assert.That(data, Is.Not.SameAs(defaults), "A CSV parse fallback must not silently validate different data.");
            Set(rules, "allRules", data);
            economy = owner.AddComponent<EconomySystem>();
            economy.Configure(rules); economy.ResetRun();
            board = owner.AddComponent<BoardSystem>();
            definition = new TowerDefinition { Faction = TowerFaction.Sniper, Damage = 100,
                FireInterval = 2, Range = 3, CritChance = 0, CritMult = 2,
                AttackType = TowerAttackType.PierceLine, BasePierceCount = 2 };
            board.Configure(new[] { definition }, null, rules, economy);
            wave = owner.AddComponent<WaveSystem>();
            Set(wave, "running", true);
            var status = owner.AddComponent<EnemyStatusSystem>(); Set(wave, "status", status);
            enemies = (List<EnemyRuntime>)typeof(WaveSystem).GetField("enemies", Private).GetValue(wave);
            combat = owner.AddComponent<TowerCombat>(); combat.Configure(board, wave, null, rules, economy, null);
            combat.Clock = () => now;
            hp = owner.AddComponent<BaseHPSystem>(); hp.ResetRun();
            tower = new TowerInstance { Id = 7, Slot = 0, Faction = TowerFaction.Sniper };
        }

        [TearDown] public void TeardownLegacy31()
        {
            Object.DestroyImmediate(owner);
            UnityEngine.Random.state = random;
        }
        protected static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, Private).SetValue(target, value);
        protected static object Call(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, Private).Invoke(target, args);
        protected void Grant(params int[] ids)
        {
            Assert.That(ids.Length, Is.LessThanOrEqualTo(4), "Use legal representative combinations.");
            foreach (var id in ids) Assert.That(rules.DebugGrantRuleById(id), Is.True, "Grant " + id);
        }
        protected EnemyRuntime Enemy(int id, int health = 10000, int maximum = 10000)
        {
            var enemy = new EnemyRuntime { Id = id, Hp = health,
                Definition = new EnemyDefinition { MaxHp = maximum }, Position = Vector2.zero };
            enemies.Add(enemy); return enemy;
        }
        protected BigDyadic Calculate(EnemyRuntime enemy, int count = 1, bool dot = false, TowerInstance source = null)
        {
            var args = new object[] { source ?? tower, definition, enemy, 0, count, true, dot, 0f, 0f, 0, -1f };
            return (BigDyadic)Call(combat, "CalculateDamage", args);
        }
        protected void Apply(EnemyRuntime enemy, BigDyadic damage, float ember = 0, float duration = 0)
        {
            var type = typeof(TowerCombat).GetNestedType("AttackHit", BindingFlags.NonPublic);
            var hit = Activator.CreateInstance(type);
            type.GetField("Enemy").SetValue(hit, enemy);
            type.GetField("Damage").SetValue(hit, damage);
            type.GetField("SourceTowerId").SetValue(hit, tower.Id);
            type.GetField("EmberDamageRatio").SetValue(hit, ember);
            type.GetField("EmberDuration").SetValue(hit, duration);
            type.GetField("EmberRuleId").SetValue(hit, ember > 0 ? 15 : 0);
            Assert.That(Call(combat, "ApplyDamageNow", hit), Is.EqualTo(true));
        }
        protected void HitAndAssert(EnemyRuntime enemy, float expected, int count = 1, bool dot = false)
        {
            var before = enemy.Hp;
            var damage = Calculate(enemy, count, dot);
            Assert.That(damage.ToSingle(), Is.EqualTo(expected).Within(.002f));
            Apply(enemy, damage);
            Assert.That((before - enemy.Hp).ToSingle(), Is.EqualTo(expected).Within(.002f));
        }
        protected RuleMods TowerMods(int id, float time)
        {
            var mods = RuleMods.Identity(); rules.ContributeTowerRuntimeMods(id, time, ref mods); return mods;
        }
        protected RuleDotState Dot(int target, float damage = 10, float seconds = 3) => new RuleDotState {
            RuleId = 15, SourceTowerId = tower.Id, TargetId = target, TickDamage = damage,
            RemainingDuration = seconds, TickInterval = 1, TimeUntilTick = 1 };
        protected static GambleResult Result(int rank, int stake = 1000, int balance = 2000, int waveIndex = 1, int[] dice = null)
        {
            // Independent, unchanged rank table. Do not derive the expected payout from production output.
            var basePayout = new[] { 0, 100, 200, 400, 1100, 1500, 2200, 4000 };
            return new GambleResult { Rank = (YahtzeeRank)rank, Stake = stake, BalanceBeforeStake = balance,
                Payout = new BigInteger(decimal.Round((decimal)basePayout[rank] * stake / 1000m, 0, MidpointRounding.ToEven)),
                Multiplier = basePayout[rank] / 1000f,
                Dice = dice ?? new[] { 2, 2, 2, 3, 3 }, RuleWaveIndex = waveIndex, RuleBossBounty = 600 };
        }
        protected void CreditAndAssert(GambleResult result, int expectedPayout, int expectedExtra = 0)
        {
            Assert.That(result.Payout, Is.EqualTo(new BigInteger(expectedPayout)));
            Assert.That(result.RuleGoldReward, Is.EqualTo(new BigInteger(expectedExtra)));
            var loop = owner.GetComponent<GameLoopManager>() ?? owner.AddComponent<GameLoopManager>();
            Set(loop, "economy", economy); Set(loop, "rules", rules);
            var before = economy.Gold;
            Call(loop, "ApplyResolvedGambleRewards", result);
            Assert.That((BigInteger)economy.Gold - before, Is.EqualTo(new BigInteger(expectedPayout + expectedExtra)),
                "Actual production credit must match the independent expectation.");
            Assert.That(result.ConfirmedReturnAmount, Is.EqualTo(new BigInteger(expectedPayout + expectedExtra)));
        }
    }
}
#endif
