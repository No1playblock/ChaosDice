using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class DamageNumberCritHitFlashDirectiveTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

        [TestCase(0, 2.5f, 1f)]
        [TestCase(1, 4f, 1.6f)]
        [TestCase(2, 6f, 2.4f)]
        [TestCase(3, 6f, 2.4f)]
        public void DamageNumber_UsesRequiredCritTierVisuals(int critStacks, float expectedOutline,
            float expectedScale)
        {
            var owner = new GameObject("DamageNumberCritTest");
            try
            {
                var manager = owner.AddComponent<ObjectPoolManager>();
                var root = new GameObject("ActiveUiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(owner.transform, false);
                typeof(ObjectPoolManager).GetMethod("SetUiRootForTest", PrivateInstance)
                    ?.Invoke(manager, new object[] { root });

                manager.ShowDamageNumber(Vector2.zero, 1234567f, 0f, critStacks);

                var labels = root.GetComponentsInChildren<TextMeshProUGUI>(true);
                Assert.That(labels.Length, Is.EqualTo(1));
                var label = labels[0];
                var outline = label.GetComponent<Outline>();
                var baseFontSize = (float)typeof(ObjectPoolManager)
                    .GetField("damageNumberBaseFontSize", PrivateInstance).GetValue(manager);
                var expectedFontSize = baseFontSize * expectedScale;
                Assert.That(label.fontSize, Is.EqualTo(expectedFontSize).Within(0.01f));
                Assert.That(label.overflowMode, Is.EqualTo(TextOverflowModes.Overflow));
                Assert.That(label.textWrappingMode, Is.EqualTo(TextWrappingModes.NoWrap));
                Assert.That(outline, Is.Not.Null);
                Assert.That(outline.effectDistance.x, Is.EqualTo(expectedOutline).Within(0.01f));
                Assert.That(outline.effectDistance.y, Is.EqualTo(-expectedOutline).Within(0.01f));
                var expectedColor = critStacks > 0
                    ? (Color)new Color32(0xD8, 0x20, 0x00, 0xFF)
                    : new Color(1f, 0.95f, 0.72f, 1f);
                Assert.That(ColorDistance(label.color, expectedColor), Is.LessThan(0.001f));

                var rect = label.rectTransform;
                Assert.That(rect.sizeDelta.x, Is.EqualTo(132f * expectedFontSize / 34f).Within(0.02f));
                Assert.That(rect.sizeDelta.y, Is.EqualTo(64f * expectedFontSize / 34f).Within(0.02f));

                var scaleMethod = typeof(ObjectPoolManager).GetMethod("GetCritVisualScale", PrivateStatic);
                Assert.That(scaleMethod, Is.Not.Null);
                Assert.That((float)scaleMethod.Invoke(null, new object[] { critStacks }),
                    Is.EqualTo(expectedScale).Within(0.0001f));

                var critParticles = (ParticleSystem)typeof(ObjectPoolManager)
                    .GetField("critParticles", PrivateInstance)?.GetValue(manager);
                if (critStacks == 0)
                {
                    Assert.That(critParticles, Is.Null);
                }
                else
                {
                    Assert.That(critParticles, Is.Not.Null);
                    Assert.That(critParticles.GetComponent<ParticleSystemRenderer>().sortingOrder,
                        Is.EqualTo(24));
                }
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void DamageEnemy_FlashesOnlySurvivingEnemiesThatTakePositiveDamage()
        {
            var owner = new GameObject("HitFlashTest");
            try
            {
                var wave = owner.AddComponent<WaveSystem>();
                var pool = owner.AddComponent<ObjectPoolManager>();
                var uiRoot = new GameObject("UiRoot", typeof(RectTransform)).GetComponent<RectTransform>();
                uiRoot.SetParent(owner.transform, false);
                typeof(ObjectPoolManager).GetMethod("SetUiRootForTest", PrivateInstance).Invoke(pool, new object[] { uiRoot });
                wave.Configure(pool);
                var view = pool.GetEnemyView(owner.transform, "EnemyView");
                var baseColor = new Color(0.2f, 0.4f, 0.6f, 1f);
                var enemy = new EnemyRuntime
                {
                    Id = 10,
                    Definition = new EnemyDefinition
                    {
                        Archetype = EnemyArchetype.Grunt,
                        Color = baseColor,
                        MaxHp = 100f
                    },
                    Hp = 100f,
                    View = view
                };
                var enemies = (IList)typeof(WaveSystem).GetField("enemies", PrivateInstance)?.GetValue(wave);
                Assert.That(enemies, Is.Not.Null);
                enemies.Add(enemy);

                Assert.That(wave.DamageEnemy(enemy, 10f), Is.True);
                Assert.That(enemy.Hp, Is.EqualTo(90f));
                Assert.That(enemy.HitFlashRemaining, Is.EqualTo(0.12f).Within(0.0001f));

                var flashed = view.GetComponent<Image>().color;
                var target = new Color32(0xD8, 0x20, 0x00, 0xFF);
                var full = Color.Lerp(baseColor, target, 0.85f);
                var reduced = Color.Lerp(baseColor, target, 0.425f);

                
                
                
                
                var matchesFull = ColorDistance(flashed, full) < 0.001f;
                var matchesReduced = ColorDistance(flashed, reduced) < 0.001f;
                Assert.That(matchesFull || matchesReduced, Is.True,
                    "Hit flash must use the configured strength, halved only by reduced-motion mode.");

                enemy.HitFlashRemaining = 0f;
                Assert.That(wave.DamageEnemy(enemy, 0f), Is.True);
                Assert.That(enemy.HitFlashRemaining, Is.Zero);

                var lethal = new EnemyRuntime
                {
                    Id = 11,
                    Definition = enemy.Definition,
                    Hp = 5f,
                    View = pool.GetEnemyView(owner.transform, "LethalEnemyView")
                };
                enemies.Add(lethal);
                Assert.That(wave.DamageEnemy(lethal, 5f), Is.True);
                Assert.That(lethal.HitFlashRemaining, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void Source_WiresCritStacksWithoutPollutingDotOrSpreadAndDecaysFlash()
        {
            var root = Directory.GetCurrentDirectory();
            var combat = File.ReadAllText(Path.Combine(root, "Assets/Scripts/ChaosDice/Core/WaveAndCombat.cs"));
            var pool = File.ReadAllText(Path.Combine(root, "Assets/Scripts/ChaosDice/Core/ObjectPoolManager.cs"));

            StringAssert.Contains("out int critStacks", combat);
            StringAssert.Contains("CritStacks = endpoint.CritStacks", combat);
            StringAssert.Contains("CritStacks = source.CritStacks", combat);
            StringAssert.Contains("GameCueBus.Emit(CueKind.TowerCrit", combat);
            StringAssert.Contains("ShowDamageNumber(hit.HitPosition, hit.Damage, hit.VisualDelay, hit.CritStacks)", combat);
            Assert.That(System.Text.RegularExpressions.Regex.Matches(combat, @"CritStacks\s*=\s*0").Count,
                Is.GreaterThanOrEqualTo(3));
            StringAssert.Contains("enemy.HitFlashRemaining = Mathf.Max(0f, enemy.HitFlashRemaining - Time.deltaTime)", combat);
            StringAssert.Contains("CombatDamageTextPrefabResourcePath = \"Combat/CombatDamageText\"", pool);
            StringAssert.DoesNotContain("text.overflowMode =", pool);
            StringAssert.Contains("CritImpactParticlesPrefabResourcePath = \"Combat/CritImpactParticles\"", pool);
            StringAssert.Contains("critStacks > 0 ? CRIT_NUM_COLOR : DAMAGE_NUM_COLOR", pool);
            
            

            Assert.That((int)CueKind.TowerCrit, Is.GreaterThan((int)CueKind.UiTap));
            Assert.That((int)CueKind.TowerCrit, Is.EqualTo(System.Enum.GetValues(typeof(CueKind)).Length - 1));
        }

        private static float ColorDistance(Color left, Color right)
        {
            return Mathf.Abs(left.r - right.r)
                + Mathf.Abs(left.g - right.g)
                + Mathf.Abs(left.b - right.b)
                + Mathf.Abs(left.a - right.a);
        }
    }
}
