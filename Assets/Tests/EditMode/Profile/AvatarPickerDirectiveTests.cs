using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class AvatarPickerDirectiveTests
    {
        private const string AvatarKey = "ChaosDice.Save.AvatarId";
        private bool hadAvatar;
        private string originalAvatar;

        [SetUp]
        public void SetUp()
        {
            hadAvatar = PlayerPrefs.HasKey(AvatarKey);
            originalAvatar = PlayerPrefs.GetString(AvatarKey, string.Empty);
            PlayerPrefs.DeleteKey(AvatarKey);
        }

        [TearDown]
        public void TearDown()
        {
            if (hadAvatar)
            {
                PlayerPrefs.SetString(AvatarKey, originalAvatar);
            }
            else
            {
                PlayerPrefs.DeleteKey(AvatarKey);
            }

            PlayerPrefs.Save();
        }

[Test]
        public void test_catalog_ids_are_unique_and_stable()
        {
            var expected = new[]
            {
                "cat_captain", "cmd_daebak", "cmd_ottugi", "cmd_lucky", "cmd_jango", "cmd_nojang", "cmd_beongae",
                "tower_alley", "tower_sniper", "tower_witch", "enemy_pigeon", "enemy_squirrel", "enemy_raccoon", "enemy_coyote"
            };
            var actual = AvatarCatalog.Entries.Select(entry => entry.Id).ToArray();

            Assert.That(actual, Is.EqualTo(expected));
            Assert.That(actual.Distinct().Count(), Is.EqualTo(14));
            Assert.That(AvatarCatalog.DefaultAvatarId, Is.EqualTo("cmd_daebak"));
            Assert.That(AvatarCatalog.IsSelectable("cat_captain"), Is.False);
            Assert.That(AvatarCatalog.Entries.Count(entry => AvatarCatalog.IsSelectable(entry.Id)), Is.EqualTo(13));
        }

        [Test]
        public void test_load_avatar_id_returns_default_when_unset()
        {
            Assert.That(SaveManager.LoadAvatarId(), Is.EqualTo(AvatarCatalog.DefaultAvatarId));
        }

[Test]
        public void test_save_avatar_id_rejects_unknown_id()
        {
            SaveManager.SaveAvatarId("cmd_beongae");
            SaveManager.SaveAvatarId("retired_avatar");
            SaveManager.SaveAvatarId("cat_captain");

            Assert.That(SaveManager.LoadAvatarId(), Is.EqualTo("cmd_beongae"));
        }

[Test]
        public void test_load_avatar_id_falls_back_when_stored_id_is_stale()
        {
            PlayerPrefs.SetString(AvatarKey, "retired_avatar");
            Assert.That(SaveManager.LoadAvatarId(), Is.EqualTo(AvatarCatalog.DefaultAvatarId));

            PlayerPrefs.SetString(AvatarKey, "cat_captain");
            Assert.That(SaveManager.LoadAvatarId(), Is.EqualTo(AvatarCatalog.DefaultAvatarId));
        }

        [Test]
        public void test_uicommand_avatar_values_are_at_enum_tail()
        {
            var upgradeTail = (int)UiCommand.UpgradeSellConfirm;

            Assert.That((int)UiCommand.OpenAvatarPicker, Is.EqualTo(upgradeTail + 1));
            Assert.That((int)UiCommand.AvatarSelect, Is.EqualTo(upgradeTail + 2));
            Assert.That((int)UiCommand.AvatarApply, Is.EqualTo(upgradeTail + 3));
            Assert.That((int)UiCommand.CloseAvatarPicker, Is.EqualTo(upgradeTail + 4));
            Assert.That((int)UiCommand.CloseAvatarPicker, Is.EqualTo(System.Enum.GetValues(typeof(UiCommand)).Cast<UiCommand>().Max(command => (int)command)));
        }

        [Test]
        public void test_leaderboard_self_portrait_does_not_use_commander_index_magic_number()
        {
            var source = TestSourceReader.Ui("Leaderboard");

            Assert.That(TestSourceReader.AllUi(), Does.Not.Contain("commanderIndex == 5"));
            Assert.That(source, Does.Contain("bool isSelf = false"));
        }
    

[Test]
        public void test_avatar_picker_is_authored_in_scene_without_runtime_creation_calls()
        {
            var allUi = TestSourceReader.AllUi();
            var scenePath = Path.Combine(Application.dataPath, "Scenes/SampleScene.unity");
            var scene = File.ReadAllText(scenePath);

            Assert.That(allUi, Does.Not.Contain("avatarPickerPanel = CreateAvatarPickerSheet"));
            Assert.That(allUi, Does.Not.Contain("EnsureAvatarTapTarget();"));
            // 파일 범위가 의도다. 정의는 AvatarPicker.cs의 EnsureAvatarTapTarget()에 죽은 채 남아 있고
            // (호출부 0개), 이 단언은 "MockupScreens가 그 런타임 생성을 복제하지 않았다"를 검사한다.
            // AllUi()로 넓히면 죽은 정의 자체를 위반으로 잡아 실패한다.
            Assert.That(TestSourceReader.Ui("MockupScreens"), Does.Not.Contain("var avatarTap = AddPixelPanel"));
            Assert.That(scene, Does.Contain("m_Name: AvatarPickerOverlay"));
            Assert.That(scene, Does.Contain("m_Name: AVATAR TAP"));
            Assert.That(scene, Does.Contain("m_Name: AvatarCell_1"));
            Assert.That(scene, Does.Contain("m_Name: AvatarCell_6"));
        }


[Test]
        public void test_avatar_picker_art_assets_are_imported_and_scene_bound()
        {
            var assetNames = new[]
            {
                "button_apply_disabled_blank.png", "button_close_x.png", "icon_avatar_selected_check.png",
                "panel_apply_navbar.png", "panel_avatar_cell.png", "panel_avatar_cell_selected.png",
                "panel_avatar_picker_sheet.png"
            };
            var artRoot = Path.Combine(Application.dataPath, "Art/UIAssets/AvatarPicker");
            foreach (var assetName in assetNames)
            {
                Assert.That(File.Exists(Path.Combine(artRoot, assetName)), Is.True, assetName);
            }

            var pickerSource = TestSourceReader.Ui("AvatarPicker");
            var scenePath = Path.Combine(Application.dataPath, "Scenes/SampleScene.unity");
            var scene = File.ReadAllText(scenePath);

            Assert.That(pickerSource, Does.Contain("SetVisible(FindChild(cell.transform, \"SelectedFrame\"), selected);"));
            Assert.That(scene, Does.Contain("m_Name: ApplyNavbar"));
            Assert.That(scene.Split(new[] { "m_Name: SelectedFrame" }, System.StringSplitOptions.None).Length - 1, Is.EqualTo(6));
        }
}
}
