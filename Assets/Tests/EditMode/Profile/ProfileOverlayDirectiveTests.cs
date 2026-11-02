using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class ProfileOverlayDirectiveTests
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private PlayRecord originalRecord;
        private GameObject recordSystemObject;

        [SetUp]
        public void SetUp()
        {
            originalRecord = SaveManager.LoadPlayRecord();
            SaveManager.SavePlayRecord(new PlayRecord
            {
                TotalRuns = 40,
                TotalKills = 100
            }, true);
        }

        [TearDown]
        public void TearDown()
        {
            if (recordSystemObject != null)
            {
                Object.DestroyImmediate(recordSystemObject);
            }

            SaveManager.SavePlayRecord(originalRecord, true);
        }

        [Test]
        public void pt1_clone_preserves_total_runs_and_total_kills()
        {
            var clone = new PlayRecord { TotalRuns = 12, TotalKills = 3456 }.Clone();

            Assert.That(clone.TotalRuns, Is.EqualTo(12));
            Assert.That(clone.TotalKills, Is.EqualTo((System.Numerics.BigInteger)(3456)));
        }

        [Test]
        public void pt2_save_and_load_round_trip_preserves_totals()
        {
            SaveManager.SavePlayRecord(new PlayRecord { TotalRuns = 23, TotalKills = 4567 }, true);

            var loaded = SaveManager.LoadPlayRecord();

            Assert.That(loaded.TotalRuns, Is.EqualTo(23));
            Assert.That(loaded.TotalKills, Is.EqualTo((System.Numerics.BigInteger)(4567)));
        }

        [Test]
        public void pt3_end_run_called_twice_adds_kills_once()
        {
            var system = CreateRecordSystem();

            system.BeginRun();
            system.EndRun(7);
            system.EndRun(7);

            Assert.That(system.GetPlayRecord().TotalKills, Is.EqualTo((System.Numerics.BigInteger)(107)));
        }

        [Test]
        public void pt4_negative_run_kills_do_not_decrease_total()
        {
            var system = CreateRecordSystem();

            system.BeginRun();
            system.EndRun(-5);

            Assert.That(system.GetPlayRecord().TotalKills, Is.EqualTo((System.Numerics.BigInteger)(100)));
        }

        [Test]
        public void pt5_begin_run_increments_total_runs_once()
        {
            var system = CreateRecordSystem();

            system.BeginRun();

            Assert.That(system.GetPlayRecord().TotalRuns, Is.EqualTo(41));
        }

        [Test]
        public void pt6_scene_mailbox_does_not_open_friend_requests()
        {
            var profile = OpenProfileOverlay();
            var mailbox = profile.transform.Find("ProfileCard/MenuSection/MAILBOX");

            Assert.That(mailbox, Is.Not.Null);
            var tag = mailbox.GetComponent<UiCommandTag>();
            Assert.That(tag, Is.Not.Null);
            Assert.That(tag.Command, Is.Not.EqualTo(UiCommand.OpenFriendRequests));
        }

        [Test]
        public void pt7_profile_root_has_dim_close_button_and_command()
        {
            var profile = OpenProfileOverlay();

            Assert.That(profile.GetComponent<Button>(), Is.Not.Null);
            var tag = profile.GetComponent<UiCommandTag>();
            Assert.That(tag, Is.Not.Null);
            Assert.That(tag.Command, Is.EqualTo(UiCommand.CloseOverlay));
        }

        [Test]
        public void pt8_post_mvp_actions_are_non_interactable()
        {
            var profile = OpenProfileOverlay();
            var paths = new[]
            {
                "ProfileCard/IdentitySection/EDIT NAME",
                "ProfileCard/FriendCodeSection/COPY",
                "ProfileCard/FriendCodeSection/SHARE",
                "ProfileCard/MenuSection/MAILBOX"
            };

            foreach (var path in paths)
            {
                var target = profile.transform.Find(path);
                Assert.That(target, Is.Not.Null, path);
                var button = target.GetComponent<Button>();
                Assert.That(button, Is.Not.Null, path);
                Assert.That(button.interactable, Is.False, path);
            }
        }

        [Test]
        public void pt9_profile_subtree_contains_no_mock_literals()
        {
            var profile = OpenProfileOverlay();
            var forbidden = new[] { "137", "24,910", "42\uD68C", "K7P9-X2MQ" };

            foreach (var text in profile.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                foreach (var literal in forbidden)
                {
                    Assert.That(text.text, Does.Not.Contain(literal), text.transform.GetHierarchyPath());
                }
            }
        }

        [Test]
        public void pt10_profile_stat_rows_include_all_four_rows()
        {
            var field = typeof(ChaosDiceRuntimeUI).GetField(
                "ProfileStatRowNames",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);

            var names = new HashSet<string>((string[])field.GetValue(null));
            CollectionAssert.IsSubsetOf(
                new[] { "BestWaveRow", "TotalPlayRow", "CumulativeKillsRow", "YachuCountRow" },
                names);
        }

        private PlayRecordSystem CreateRecordSystem()
        {
            recordSystemObject = new GameObject("ProfileOverlayDirectivePlayRecordSystem");
            return recordSystemObject.AddComponent<PlayRecordSystem>();
        }

        private static GameObject OpenProfileOverlay()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                var profile = FindDescendant(root.transform, "ProfileOverlay");
                if (profile != null)
                {
                    return profile.gameObject;
                }
            }

            Assert.Fail("ProfileOverlay was not found in " + ScenePath);
            return null;
        }

        private static Transform FindDescendant(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            for (var i = 0; i < root.childCount; i++)
            {
                var found = FindDescendant(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }


        [Test]
        public void pt11_in_game_hand_bars_use_sliced_96x32_sprite()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            Transform overlay = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                overlay = FindDescendant(root.transform, "InGameProfileOverlay");
                if (overlay != null)
                {
                    break;
                }
            }

            Assert.That(overlay, Is.Not.Null);
            var expected = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Art/UIAssets/InGameProfileOverlay/HandHistory/9-sliced/chart_bar_fill_tintable_9slice_96x32.png");
            Assert.That(expected, Is.Not.Null);
            Assert.That(expected.border.x, Is.EqualTo(16f));
            Assert.That(expected.border.z, Is.EqualTo(16f));

            var barCount = 0;
            foreach (var image in overlay.GetComponentsInChildren<Image>(true))
            {
                if (image.gameObject.name != "BarFill")
                {
                    continue;
                }

                barCount++;
                Assert.That(image.sprite, Is.SameAs(expected), image.transform.GetHierarchyPath());
                Assert.That(image.type, Is.EqualTo(Image.Type.Sliced), image.transform.GetHierarchyPath());
            }

            Assert.That(barCount, Is.EqualTo(8));
        }


        private static void AssertInGameProfileTabState(GameObject overlay, int selectedIndex)
        {
            var names = new[] { "RUN INFO AUGMENT", "RUN INFO COMMANDER", "RUN INFO HANDS" };
            var selectedPath = "Assets/Art/UIAssets/InGameProfileOverlay/RunInfo/tab_selected.png";
            var inactivePath = "Assets/Art/UIAssets/InGameProfileOverlay/RunInfo/9-sliced/tab_normal_9slice_292x105.png";

            for (var i = 0; i < names.Length; i++)
            {
                var tab = overlay.transform.Find("RunInfoSheet/" + names[i]);
                Assert.That(tab, Is.Not.Null, names[i]);
                var selected = i == selectedIndex;
                var rect = tab.GetComponent<RectTransform>();
                var image = tab.GetComponent<Image>();
                Assert.That(rect.sizeDelta.y, Is.EqualTo(selected ? 124f : 105.1361f).Within(0.01f), names[i]);
                Assert.That(rect.anchoredPosition.y, Is.EqualTo(selected ? 480f : 489.4319f).Within(0.01f), names[i]);
                Assert.That(
                    UnityEditor.AssetDatabase.GetAssetPath(image.sprite),
                    Is.EqualTo(selected ? selectedPath : inactivePath),
                    names[i]);
            }
        }

        private static GameObject OpenInGameProfileOverlay()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                var overlay = FindDescendant(root.transform, "InGameProfileOverlay");
                if (overlay != null)
                {
                    return overlay.gameObject;
                }
            }

            Assert.Fail("InGameProfileOverlay was not found in " + ScenePath);
            return null;
        }


        [Test]
        public void pt12_in_game_profile_contains_no_meta_or_dashed_outlines()
        {
            var overlay = OpenInGameProfileOverlay();
            var removedNames = new HashSet<string>
            {
                "Meta",
                "DashedOutlineTop",
                "DashedOutlineBottom",
                "DashedOutlineLeft",
                "DashedOutlineRight"
            };

            foreach (var child in overlay.GetComponentsInChildren<Transform>(true))
            {
                Assert.That(removedNames.Contains(child.name), Is.False, child.GetHierarchyPath());
            }
        }

        [Test]
        public void pt13_in_game_profile_tabs_switch_selected_sprite_and_geometry()
        {
            var overlay = OpenInGameProfileOverlay();
            var runtime = overlay.scene.GetRootGameObjects()[0].GetComponentInChildren<ChaosDiceRuntimeUI>(true);
            if (runtime == null)
            {
                foreach (var root in overlay.scene.GetRootGameObjects())
                {
                    runtime = root.GetComponentInChildren<ChaosDiceRuntimeUI>(true);
                    if (runtime != null)
                    {
                        break;
                    }
                }
            }

            Assert.That(runtime, Is.Not.Null);
            var panelField = typeof(ChaosDiceRuntimeUI).GetField(
                "inGameProfileOverlayPanel",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var setTab = typeof(ChaosDiceRuntimeUI).GetMethod(
                "SetInGameProfileTab",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(panelField, Is.Not.Null);
            Assert.That(setTab, Is.Not.Null);
            panelField.SetValue(runtime, overlay);

            for (var selectedIndex = 0; selectedIndex < 3; selectedIndex++)
            {
                setTab.Invoke(runtime, new object[] { selectedIndex });
                AssertInGameProfileTabState(overlay, selectedIndex);
            }

            setTab.Invoke(runtime, new object[] { 0 });
        }
}

    internal static class ProfileOverlayTestTransformExtensions
    {
        internal static string GetHierarchyPath(this Transform transform)
        {
            var path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }

            return path;
        }
    }
}
