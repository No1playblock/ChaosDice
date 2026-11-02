using System;
using System.Collections.Generic;

namespace ChaosDice
{
    public sealed class AvatarEntry
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly string AssetPath;

        public AvatarEntry(string id, string displayName, string assetPath)
        {
            Id = id;
            DisplayName = displayName;
            AssetPath = assetPath;
        }
    }

    public static class AvatarCatalog
    {
        public const string DefaultAvatarId = "cmd_daebak";
        public const string RetiredAvatarId = "cat_captain";

        public static IReadOnlyList<AvatarEntry> Entries { get; } = new[]
        {
            new AvatarEntry("cat_captain", "냥이대장", "Assets/Art/UIAssets/ProfileOverlay/avatar_cat_captain.png"),
            new AvatarEntry("cmd_daebak", "대박", "Assets/Art/Commanders/Portrait/commander_portrait_daebak_circle_alpha-soft.png"),
            new AvatarEntry("cmd_ottugi", "오뚝이", "Assets/Art/Commanders/Portrait/commander_portrait_ottugi_circle_alpha-soft.png"),
            new AvatarEntry("cmd_lucky", "럭키", "Assets/Art/Commanders/Portrait/commander_portrait_lucky_circle_facefix_alpha-soft.png"),
            new AvatarEntry("cmd_jango", "장고", "Assets/Art/Commanders/Portrait/commander_portrait_jango_circle_alpha-soft.png"),
            new AvatarEntry("cmd_nojang", "노장", "Assets/Art/Commanders/Portrait/commander_portrait_nojang_circle_alpha-soft.png"),
            new AvatarEntry("cmd_beongae", "번개", "Assets/Art/Commanders/Portrait/commander_portrait_beongae_circle_alpha-soft.png"),
            new AvatarEntry("tower_alley", "길냥이", "Assets/Art/UIAssets/ProfileOverlay/Avatars/avatar_tower_alley.png"),
            new AvatarEntry("tower_sniper", "카드 마술사 고양이", "Assets/Art/UIAssets/ProfileOverlay/Avatars/avatar_tower_sniper.png"),
            new AvatarEntry("tower_witch", "흑묘", "Assets/Art/UIAssets/ProfileOverlay/Avatars/avatar_tower_witch.png"),
            new AvatarEntry("enemy_pigeon", "비둘기", "Assets/Art/UIAssets/ProfileOverlay/Avatars/avatar_enemy_pigeon.png"),
            new AvatarEntry("enemy_squirrel", "다람쥐", "Assets/Art/UIAssets/ProfileOverlay/Avatars/avatar_enemy_squirrel.png"),
            new AvatarEntry("enemy_raccoon", "너구리", "Assets/Art/UIAssets/ProfileOverlay/Avatars/avatar_enemy_raccoon.png"),
            new AvatarEntry("enemy_coyote", "코요테", "Assets/Art/UIAssets/ProfileOverlay/Avatars/avatar_enemy_coyote.png"),
        };

        public static int IndexOf(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return -1;
            }

            for (var i = 0; i < Entries.Count; i++)
            {
                if (string.Equals(Entries[i].Id, id, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        public static AvatarEntry Get(string id)
        {
            var index = IndexOf(id);
            return Entries[index >= 0 ? index : IndexOf(DefaultAvatarId)];
        }

        public static bool IsSelectable(string id)
        {
            return IndexOf(id) >= 0 && !string.Equals(id, RetiredAvatarId, StringComparison.Ordinal);
        }
    }
}
