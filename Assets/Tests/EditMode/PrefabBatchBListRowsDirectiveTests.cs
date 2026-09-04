using System.IO;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class PrefabBatchBListRowsDirectiveTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void RowPrefabs_LoadWithRequiredAuthoredHierarchy()
        {
            var leaderboard = Resources.Load<GameObject>("UI/Rows/LeaderboardRankRow");
            Assert.That(leaderboard, Is.Not.Null);
            Assert.That(leaderboard.GetComponent<RectTransform>(), Is.Not.Null);
            Assert.That(leaderboard.GetComponent<Image>(), Is.Not.Null);
            Assert.That(leaderboard.transform.Find("RankBadge"), Is.Not.Null);
            Assert.That(leaderboard.transform.Find("Rank"), Is.Not.Null);
            Assert.That(leaderboard.transform.Find("PortraitFrame/PortraitImage"), Is.Not.Null);
            Assert.That(leaderboard.transform.Find("Name"), Is.Not.Null);
            Assert.That(leaderboard.transform.Find("Wave/WaveLabel"), Is.Not.Null);
            Assert.That(leaderboard.transform.Find("Wave/WaveCount"), Is.Not.Null);

            var request = Resources.Load<GameObject>("UI/Rows/FriendRequestRow");
            Assert.That(request, Is.Not.Null);
            Assert.That(request.GetComponent<RectTransform>(), Is.Not.Null);
            Assert.That(request.GetComponent<Image>(), Is.Not.Null);
            Assert.That(request.transform.Find("PortraitImage"), Is.Not.Null);
            Assert.That(request.transform.Find("ProfileImagePanel"), Is.Not.Null);
            Assert.That(request.transform.Find("Name"), Is.Not.Null);
            Assert.That(request.transform.Find("FriendCode/KeyIcon"), Is.Not.Null);
            Assert.That(request.transform.Find("FriendCode/CodeText"), Is.Not.Null);
            Assert.That(request.transform.Find("REJECT").GetComponent<Button>(), Is.Not.Null);
            Assert.That(request.transform.Find("ACCEPT").GetComponent<Button>(), Is.Not.Null);
            Assert.That(request.transform.Find("REJECT").GetComponent<UiCommandTag>().Command, Is.EqualTo(UiCommand.FriendReject));
            Assert.That(request.transform.Find("ACCEPT").GetComponent<UiCommandTag>().Command, Is.EqualTo(UiCommand.FriendAccept));
        }

        [Test]
        public void LeaderboardRows_UsePrefabOwnedVisualsAndSwitchRankPresentation()
        {
            var owner = new GameObject("PrefabBatchBLeaderboardOwner");
            owner.SetActive(false);
            try
            {
                var ui = owner.AddComponent<ChaosDiceRuntimeUI>();
                var content = new GameObject("Content", typeof(RectTransform)).transform;
                content.SetParent(owner.transform, false);
                var addRow = typeof(ChaosDiceRuntimeUI).GetMethod("AddLeaderboardRankRow", PrivateInstance);
                var prefab = Resources.Load<GameObject>("UI/Rows/LeaderboardRankRow");
                var prefabColor = prefab.GetComponent<Image>().color;
                var prefabX = prefab.GetComponent<RectTransform>().anchoredPosition.x;

                addRow.Invoke(ui, new object[] { content, 1, "nicknameA", 28, string.Empty, 0, 123f });
                addRow.Invoke(ui, new object[] { content, 4, "nicknameD", 22, "친구", 3, -123f });

                var rankOne = content.Find("Rank1");
                var rankFour = content.Find("Rank4");
                Assert.That(rankOne, Is.Not.Null);
                Assert.That(rankFour, Is.Not.Null);
                Assert.That(rankOne.GetComponent<Image>().color, Is.EqualTo(prefabColor));
                Assert.That(rankOne.GetComponent<RectTransform>().anchoredPosition, Is.EqualTo(new Vector2(prefabX, 123f)));
                Assert.That(rankOne.Find("RankBadge").gameObject.activeSelf, Is.True);
                Assert.That(rankOne.Find("Rank").gameObject.activeSelf, Is.False);
                Assert.That(rankFour.Find("RankBadge").gameObject.activeSelf, Is.False);
                Assert.That(rankFour.Find("Rank").gameObject.activeSelf, Is.True);
                Assert.That(rankFour.Find("Rank").GetComponentInChildren<TMP_Text>(true).text, Is.EqualTo("4"));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(3)]
        public void FriendRequestRows_CreateExactlyTheRequestedRealDataCount(int count)
        {
            var owner = new GameObject("PrefabBatchBFriendRequestOwner");
            owner.SetActive(false);
            try
            {
                var ui = owner.AddComponent<ChaosDiceRuntimeUI>();
                var content = new GameObject("Content", typeof(RectTransform)).transform;
                content.SetParent(owner.transform, false);
                var addRow = typeof(ChaosDiceRuntimeUI).GetMethod("AddFriendRequestInboxRow", PrivateInstance);
                var prefab = Resources.Load<GameObject>("UI/Rows/FriendRequestRow");
                var prefabColor = prefab.GetComponent<Image>().color;
                var prefabX = prefab.GetComponent<RectTransform>().anchoredPosition.x;

                for (var i = 0; i < count; i++)
                {
                    addRow.Invoke(ui, new object[] { content, "User" + i, "CODE-" + i, i, i, 210f - i * 210f });
                }

                Assert.That(content.childCount, Is.EqualTo(count));
                for (var i = 0; i < count; i++)
                {
                    var row = content.Find("FriendRequestRow_" + i);
                    Assert.That(row, Is.Not.Null);
                    Assert.That(row.GetComponent<Image>().color, Is.EqualTo(prefabColor));
                    Assert.That(row.GetComponent<RectTransform>().anchoredPosition, Is.EqualTo(new Vector2(prefabX, 210f - i * 210f)));
                    Assert.That(row.Find("Name").GetComponentInChildren<TMP_Text>(true).text, Is.EqualTo("User" + i));
                    Assert.That(row.Find("FriendCode/CodeText").GetComponentInChildren<TMP_Text>(true).text, Is.EqualTo("CODE-" + i));
                    Assert.That(row.Find("REJECT").GetComponent<UiCommandTag>().Param, Is.EqualTo(i));
                    Assert.That(row.Find("ACCEPT").GetComponent<UiCommandTag>().Param, Is.EqualTo(i));
                }
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void LeaderboardScopeSwitch_RebuildsFiveRowsAndRefreshesData()
        {
            var owner = new GameObject("PrefabBatchBScopeOwner");
            owner.SetActive(false);
            try
            {
                var ui = owner.AddComponent<ChaosDiceRuntimeUI>();
                var panel = new GameObject("Leaderboard", typeof(RectTransform));
                panel.transform.SetParent(owner.transform, false);
                var list = new GameObject("LeaderboardList", typeof(RectTransform), typeof(ScrollRect));
                list.transform.SetParent(panel.transform, false);
                var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image));
                viewport.transform.SetParent(list.transform, false);
                var content = new GameObject("Content", typeof(RectTransform), typeof(Image));
                content.transform.SetParent(viewport.transform, false);

                typeof(ChaosDiceRuntimeUI).GetField("leaderboardPanel", PrivateInstance).SetValue(ui, panel);
                var friendsField = typeof(ChaosDiceRuntimeUI).GetField("leaderboardShowingFriends", PrivateInstance);
                var refresh = typeof(ChaosDiceRuntimeUI).GetMethod("RefreshLeaderboardScope", PrivateInstance);

                friendsField.SetValue(ui, false);
                refresh.Invoke(ui, null);
                Assert.That(content.transform.childCount, Is.EqualTo(5));
                var allRankTwo = content.transform.Find("Rank2");
                Assert.That(allRankTwo.Find("Name").GetComponentInChildren<TMP_Text>(true).text, Is.EqualTo("nicknameB"));
                Assert.That(allRankTwo.Find("Wave/WaveCount").GetComponentInChildren<TMP_Text>(true).text, Is.EqualTo("26"));

                friendsField.SetValue(ui, true);
                refresh.Invoke(ui, null);
                Assert.That(content.transform.childCount, Is.EqualTo(5));
                var friendRankTwo = content.transform.Find("Rank2");
                Assert.That(friendRankTwo.Find("Name").GetComponentInChildren<TMP_Text>(true).text, Is.EqualTo("밤비냥"));
                Assert.That(friendRankTwo.Find("Wave/WaveCount").GetComponentInChildren<TMP_Text>(true).text, Is.EqualTo("20"));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void Source_HasNoSceneTemplateDependencyOrDeadMockupBuilders()
        {
            var leaderboardSource = TestSourceReader.Ui("Leaderboard");
            var friendSource = TestSourceReader.Ui("Friend");
            StringAssert.DoesNotContain("SynchronizeLeaderboardRowsFromTemplate", TestSourceReader.AllUi());
            StringAssert.DoesNotContain("FindLeaderboardRankRowTemplate", TestSourceReader.AllUi());
            StringAssert.DoesNotContain("EnsureFriendRequestRowTemplate", TestSourceReader.AllUi());
            StringAssert.DoesNotContain("FindFriendRequestRowTemplate", TestSourceReader.AllUi());
            StringAssert.DoesNotContain("RemoveLegacyFriendRequestRows", TestSourceReader.AllUi());
            StringAssert.DoesNotContain("templateRect", TestSourceReader.AllUi());
            StringAssert.DoesNotContain("FindChild(card, \"\\uBC24\\uBE44\\uB0E5\")", TestSourceReader.AllUi());
            StringAssert.Contains("LeaderboardRankRowPrefabResourcePath", leaderboardSource);
            StringAssert.Contains("FriendRequestRowPrefabResourcePath", friendSource);

            var removedMethods = new[]
            {
                "AddBottomNav(", "AddCodeRow(", "AddCommanderDetailSection(", "AddCommanderProgressPaws(",
                "AddInfoPill(", "AddInfoRow(", "AddLeaderboardBottomNav(", "AddPurpleBadge(",
                "AddRankRow(", "AddRequestRow(", "AddTabs(", "AddTopCurrencyBar(",
                "AddUpgradeSection(", "AddUpgradeCard("
            };
            foreach (var method in removedMethods)
            {
                StringAssert.DoesNotContain(method, TestSourceReader.AllUi(), method);
            }
        }
    }
}
