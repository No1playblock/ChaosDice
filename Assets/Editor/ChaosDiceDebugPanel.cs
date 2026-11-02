#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using ChaosDice;

public sealed class ChaosDiceDebugPanel : EditorWindow
{
    private const string MenuPath = "Tools/ChaosDice/Debug/Debug Panel";

    private int grantRuleId = 15;
    private int revokeRuleId = 15;
    private readonly int[] diceFaces = { 1, 2, 3, 4, 5 };
    private Vector2 scrollPosition;

    [MenuItem(MenuPath)]
    public static void Open()
    {
        GetWindow<ChaosDiceDebugPanel>("ChaosDice Debug");
    }

    private void OnInspectorUpdate()
    {
        Repaint();
    }

    private void OnGUI()
    {
        var loop = Object.FindFirstObjectByType<GameLoopManager>();
        var canExecute = Application.isPlaying && loop != null;

        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        EditorGUILayout.LabelField("ChaosDice 검증 패널", EditorStyles.boldLabel);
        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Play 모드에서만 동작합니다.", MessageType.Info);
        }
        else if (loop == null)
        {
            EditorGUILayout.HelpBox("GameLoopManager 인스턴스를 찾을 수 없습니다.", MessageType.Warning);
        }

        using (new EditorGUI.DisabledScope(!canExecute))
        {
            DrawRuleGrant(loop);
            DrawRuleRevoke(loop);
            DrawTowerPlacement(loop);
            DrawDiceAndWave(loop);
            DrawScenarioPresets(loop);
        }

        DrawActiveRules(loop);
        EditorGUILayout.EndScrollView();
    }

    private void DrawRuleGrant(GameLoopManager loop)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("증강 부여", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            grantRuleId = EditorGUILayout.IntField("ID", grantRuleId);
            if (GUILayout.Button("부여", GUILayout.Width(64f))) GrantRule(loop, grantRuleId);
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("15 불씨")) GrantRule(loop, 15);
            if (GUILayout.Button("20 저주")) GrantRule(loop, 20);
            if (GUILayout.Button("16 넓은반경")) GrantRule(loop, 16);
            if (GUILayout.Button("18 확산")) GrantRule(loop, 18);
        }
    }

    private void DrawRuleRevoke(GameLoopManager loop)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("증강 해제", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            revokeRuleId = EditorGUILayout.IntField("ID", revokeRuleId);
            if (GUILayout.Button("해제", GUILayout.Width(64f)) && !loop.DebugRevokeRule(revokeRuleId))
            {
                Debug.LogWarning($"[ChaosDiceDebugPanel] 해제할 증강을 찾지 못했습니다: {revokeRuleId}");
            }
            if (GUILayout.Button("전체 해제", GUILayout.Width(84f))) loop.DebugClearRules();
        }
    }

    private static void DrawActiveRules(GameLoopManager loop)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("보유 증강", EditorStyles.boldLabel);
        if (loop == null || loop.Rules == null || loop.Rules.ActiveRules.Count == 0)
        {
            EditorGUILayout.LabelField("없음");
            return;
        }

        var rules = loop.Rules.ActiveRules;
        for (var i = 0; i < rules.Count; i++)
        {
            var rule = rules[i];
            if (rule != null) EditorGUILayout.LabelField($"{rule.RuleId} · {rule.RuleName}");
        }
    }

    private void DrawTowerPlacement(GameLoopManager loop)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("타워 배치", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("길냥이")) PlaceTower(loop, TowerFaction.Alley);
            if (GUILayout.Button("카드 마술사 고양이")) PlaceTower(loop, TowerFaction.Sniper);
            if (GUILayout.Button("마녀냥")) PlaceTower(loop, TowerFaction.Witch);
        }
    }

    private void DrawDiceAndWave(GameLoopManager loop)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("주사위 · 웨이브", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            for (var i = 0; i < diceFaces.Length; i++)
            {
                diceFaces[i] = EditorGUILayout.IntField(diceFaces[i], GUILayout.Width(38f));
            }
            if (GUILayout.Button("강제", GUILayout.Width(64f)))
            {
                var forced = loop.DebugForceDiceFaces(
                    diceFaces[0], diceFaces[1], diceFaces[2], diceFaces[3], diceFaces[4]);
                if (!forced) Debug.LogWarning("[ChaosDiceDebugPanel] 주사위 눈은 각각 1~6이어야 합니다.");
            }
            if (GUILayout.Button("웨이브 진행", GUILayout.Width(92f)) && !loop.DebugAdvanceWave())
            {
                Debug.LogWarning("[ChaosDiceDebugPanel] 현재 상태에서는 웨이브를 진행할 수 없습니다.");
            }
        }
    }

    private void DrawScenarioPresets(GameLoopManager loop)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("마커 검증 시나리오", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("잔류 도트가 없는 빈 웨이브에서 케이스를 전환하세요.", MessageType.None);

        if (GUILayout.Button("AC15/16 도트+저주")) SetRules(loop, 15, 20);
        if (GUILayout.Button("AC16-b 저주 단독")) SetRules(loop, 20);
        if (GUILayout.Button("D-3a 넓은반경만"))
        {
            SetRules(loop, 16);
            PlaceTower(loop, TowerFaction.Sniper);
            PlaceTower(loop, TowerFaction.Alley);
        }
        if (GUILayout.Button("D-3b 넓은반경+마녀냥"))
        {
            SetRules(loop, 16);
            PlaceTower(loop, TowerFaction.Witch);
        }
        if (GUILayout.Button("D-3c′ 확산 단독(링 0)"))
        {
            SetRules(loop, 18);
            PlaceTower(loop, TowerFaction.Alley);
        }
        if (GUILayout.Button("AC17 마커 무관 증강")) SetRules(loop, 9);
    }

    private static void SetRules(GameLoopManager loop, params int[] ruleIds)
    {
        loop.DebugClearRules();
        for (var i = 0; i < ruleIds.Length; i++) GrantRule(loop, ruleIds[i]);
    }

    private static void GrantRule(GameLoopManager loop, int ruleId)
    {
        if (!loop.DebugGrantRule(ruleId))
        {
            Debug.LogWarning($"[ChaosDiceDebugPanel] 증강 부여에 실패했습니다: {ruleId}");
        }
    }

    private static void PlaceTower(GameLoopManager loop, TowerFaction faction)
    {
        if (!loop.DebugPlaceTower(faction))
        {
            Debug.LogWarning($"[ChaosDiceDebugPanel] {faction} 타워 배치에 실패했습니다. 보드가 만석인지 확인하세요.");
        }
    }
}
#endif
