using System;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class StaticEventResetTests
    {
        private const BindingFlags StaticAny = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly Type[] EventOwnerTypes =
        {
            typeof(GameLoopRequestBus),
            typeof(GameLoopManager),
            typeof(WaveSystem),
            typeof(CommanderAbilitySystem),
            typeof(RuleDraftSystem),
            typeof(EconomySystem),
            typeof(BaseHPSystem),
            typeof(ScoreSystem),
            typeof(MetaProgressionManager),
            typeof(BoardSystem),
            typeof(EnemyStatusSystem),
            typeof(YahtzeeGambleSystem),
            typeof(PlayRecordSystem),
            typeof(TowerUpgradeSystem)
        };

        [Test]
        public void EventOwners_SubsystemRegistrationReset_ClearsEveryStaticEvent()
        {
            foreach (var type in EventOwnerTypes)
            {
                var events = type.GetEvents(StaticAny);
                Assert.That(events, Is.Not.Empty, $"{type.FullName} must declare static events.");

                var reset = FindResetMethod(type);
                foreach (var eventInfo in events)
                {
                    eventInfo.AddEventHandler(null, CreateEmptyHandler(eventInfo.EventHandlerType));
                    var backingField = type.GetField(eventInfo.Name, BindingFlags.Static | BindingFlags.NonPublic);
                    Assert.That(backingField, Is.Not.Null, $"Missing backing field for {type.FullName}.{eventInfo.Name}.");
                    Assert.That(backingField.GetValue(null), Is.Not.Null, $"Dummy subscription failed for {type.FullName}.{eventInfo.Name}.");
                }

                reset.Invoke(null, null);

                foreach (var eventInfo in events)
                {
                    var backingField = type.GetField(eventInfo.Name, BindingFlags.Static | BindingFlags.NonPublic);
                    Assert.That(backingField.GetValue(null), Is.Null, $"{type.FullName}.{eventInfo.Name} was not reset.");
                }
            }
        }

        [Test]
        public void MutableStaticState_SubsystemRegistrationReset_RestoresDefaults()
        {
            var origin = typeof(SlotLayout).GetField("origin", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(origin, Is.Not.Null);
            origin.SetValue(null, new Vector2(10f, 20f));
            ChuruWallet.UtcNowProvider = () => 123L;

            FindResetMethod(typeof(SlotLayout)).Invoke(null, null);
            FindResetMethod(typeof(ChuruWallet)).Invoke(null, null);
            FindResetMethod(typeof(ChaosVisuals)).Invoke(null, null);

            Assert.That((Vector2)origin.GetValue(null), Is.EqualTo(new Vector2(0f, -3.2f)));
            Assert.That(ChuruWallet.UtcNowProvider, Is.Null);

            foreach (var fieldName in new[] { "squareSprite", "enemySprite", "circleSprite", "dangerVignetteSprite" })
            {
                var field = typeof(ChaosVisuals).GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic);
                Assert.That(field, Is.Not.Null);
                Assert.That(field.GetValue(null), Is.Null, $"ChaosVisuals.{fieldName} was not reset.");
            }
        }

        private static MethodInfo FindResetMethod(Type type)
        {
            var methods = type.GetMethods(BindingFlags.Static | BindingFlags.NonPublic)
                .Where(method => method.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>() != null)
                .ToArray();

            Assert.That(methods, Has.Length.EqualTo(1), $"{type.FullName} must have exactly one runtime reset method.");
            var reset = methods[0];
            Assert.That(reset.Name, Is.EqualTo("ResetStaticEvents"));
            Assert.That(reset.IsPrivate, Is.True);
            Assert.That(reset.IsStatic, Is.True);
            Assert.That(reset.ReturnType, Is.EqualTo(typeof(void)));
            Assert.That(reset.GetParameters(), Is.Empty);
            return reset;
        }

        private static Delegate CreateEmptyHandler(Type delegateType)
        {
            var invoke = delegateType.GetMethod("Invoke");
            Assert.That(invoke, Is.Not.Null);
            var parameters = invoke.GetParameters()
                .Select(parameter => Expression.Parameter(parameter.ParameterType, parameter.Name))
                .ToArray();
            return Expression.Lambda(delegateType, Expression.Empty(), parameters).Compile();
        }
    }
}
