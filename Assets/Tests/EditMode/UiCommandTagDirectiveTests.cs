using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ChaosDice;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDiceTests
{
    public sealed class UiCommandTagDirectiveTests
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        [Test]
        public void SampleScene_AllButtonsHaveCommandTags_WithExpectedIndexedCommands()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var buttons = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Button>(true))
                .ToArray();

            Assert.That(buttons.Length, Is.EqualTo(109));
            Assert.That(buttons.Count(button => button.GetComponent<UiCommandTag>() == null), Is.Zero);

            AssertCommandParams(buttons, UiCommand.BranchUpgrade, 0, 1, 2);
            AssertCommandParams(buttons, UiCommand.StakePreset, 0, 1, 2);
            AssertCommandParams(buttons, UiCommand.StakeAdjust, -10, 10);
            AssertCommandParams(buttons, UiCommand.FriendAccept, -1, 0, 1, 2);
            AssertCommandParams(buttons, UiCommand.FriendReject, -1, 0, 1, 2);
            AssertCommandParams(buttons, UiCommand.CommanderCard, 0, 1, 2, 3, 4, 5);

            Assert.That(buttons.Count(button => button.GetComponent<UiCommandTag>().Command == UiCommand.HudSpeedToggle), Is.EqualTo(1));
            Assert.That(buttons.Count(button => button.GetComponent<UiCommandTag>().Command == UiCommand.Retry), Is.EqualTo(2));
            Assert.That(buttons.Count(button => button.GetComponent<UiCommandTag>().Command == UiCommand.CloseOverlay), Is.EqualTo(10));
            Assert.That(scene.isDirty, Is.False);
        }

        [Test]
        public void RuntimeUi_UsesEnumDispatcher_AndListBackedCommandCache()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var runtimeType = typeof(ChaosDiceRuntimeUI);

            Assert.That(runtimeType.GetMethod("TryBindMockupButton", flags), Is.Null);
            Assert.That(runtimeType.GetMethod("FindCommanderIndexByCardName", flags), Is.Null);
            Assert.That(runtimeType.GetMethod("IsCommanderUpgradeCardObject", flags), Is.Null);
            Assert.That(runtimeType.GetMethod("BindCommand", flags), Is.Not.Null);
            Assert.That(runtimeType.GetMethod("SetButtonInteractable", flags, null, new[] { typeof(string), typeof(bool) }, null), Is.Null);
            Assert.That(runtimeType.GetMethod("SetButtonInteractable", flags, null, new[] { typeof(UiCommand), typeof(bool) }, null), Is.Not.Null);

            var cache = runtimeType.GetField("buttonsByCommand", flags);
            Assert.That(cache, Is.Not.Null);
            Assert.That(cache.FieldType, Is.EqualTo(typeof(List<Button>[])));
            Assert.That(Attribute.IsDefined(typeof(UiCommandTag), typeof(DisallowMultipleComponent)), Is.True);
        }

        private static void AssertCommandParams(IEnumerable<Button> buttons, UiCommand command, params int[] expected)
        {
            var actual = buttons
                .Select(button => button.GetComponent<UiCommandTag>())
                .Where(tag => tag.Command == command)
                .Select(tag => tag.Param)
                .OrderBy(value => value)
                .ToArray();
            Assert.That(actual, Is.EqualTo(expected.OrderBy(value => value).ToArray()), command.ToString());
        }
    }
}
