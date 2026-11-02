using System;
using System.Collections.Generic;
using PlayFab;
using PlayFab.ClientModels;
using PlayFab.AuthenticationModels;
using PlayFab.ProfilesModels;
using UnityEngine;

namespace ChaosDice
{
    public sealed class PlayFabInitialNicknameBackend : IInitialNicknameBackend
    {
        public void ReadInitialNickname(Action<InitialNicknameResult> completed)
        {
            PlayFabClientAPI.GetUserReadOnlyData(new GetUserDataRequest
            { Keys = new List<string> { "NicknameSetupComplete", "InitialNickname" } }, result =>
            {
                UserDataRecord marker;
                bool done = result.Data != null && result.Data.TryGetValue("NicknameSetupComplete", out marker)
                    && string.Equals(marker.Value, "true", StringComparison.OrdinalIgnoreCase);
                if (!done) { completed(new InitialNicknameResult()); return; }
                UserDataRecord name;
                if (result.Data.TryGetValue("InitialNickname", out name) && InitialNicknameFlow.IsValid(name.Value))
                {
                    SyncLeaderboardDisplayName(name.Value);
                    completed(new InitialNicknameResult { NicknameSetupComplete = true, Nickname = name.Value });
                    return;
                }
                PlayFabClientAPI.GetAccountInfo(new GetAccountInfoRequest(), account => completed(
                    new InitialNicknameResult { NicknameSetupComplete = true,
                        Nickname = account.AccountInfo?.TitleInfo?.DisplayName }),
                    error => completed(ConnectionFailure()));
            }, error => completed(ConnectionFailure()));
        }

        public void SetInitialNickname(string nickname, Action<InitialNicknameResult> completed)
        {
            // This function must enforce first-write on the server. No client UpdateUserData/DisplayName calls.
            PlayFabClientAPI.ExecuteCloudScript(new ExecuteCloudScriptRequest
            {
                FunctionName = "SetInitialNickname",
                FunctionParameter = new Dictionary<string, object> { { "Nickname", nickname } },
                GeneratePlayStreamEvent = false
            }, result =>
            {
                if (result.Error != null || result.FunctionResult == null)
                { completed(ConnectionFailure()); return; }
                try
                {
                    var json = PlayFab.PluginManager.GetPlugin<PlayFab.ISerializerPlugin>(PlayFab.PluginContract.PlayFab_Serializer);
                    var reply = json.DeserializeObject<NicknameReply>(json.SerializeObject(result.FunctionResult));
                    if ((reply.Status == "Success" || reply.Status == "AlreadySet") &&
                        reply.NicknameSetupComplete && InitialNicknameFlow.IsValid(reply.Nickname))
                        SyncLeaderboardDisplayName(reply.Nickname);
                    completed(new InitialNicknameResult
                    {
                        NicknameSetupComplete = reply.NicknameSetupComplete,
                        Nickname = reply.Nickname,
                        Failure = reply.Status == "Rejected" ? NicknameFailure.Rejected :
                            reply.Status == "Success" || reply.Status == "AlreadySet" ? NicknameFailure.None : NicknameFailure.Connection
                    });
                }
                catch { completed(ConnectionFailure()); }
            }, error => completed(ConnectionFailure()));
        }

        private static InitialNicknameResult ConnectionFailure() => new InitialNicknameResult { Failure = NicknameFailure.Connection };

        // Leaderboards v2 reads the title_player_account entity profile name.
        // The server's read-only nickname remains authoritative if this profile update fails.
        private static void SyncLeaderboardDisplayName(string nickname)
        {
            var ticket = PlayFabSettings.staticPlayer.ClientSessionTicket;
            if (string.IsNullOrEmpty(ticket)) return;
            var session = new PlayFabAuthenticationContext { ClientSessionTicket = ticket };
            PlayFabAuthenticationAPI.GetEntityToken(new GetEntityTokenRequest { AuthenticationContext = session }, token =>
            {
                if (ticket != PlayFabSettings.staticPlayer.ClientSessionTicket ||
                    token?.Entity?.Type != "title_player_account" || string.IsNullOrEmpty(token.EntityToken)) return;
                var entityContext = new PlayFabAuthenticationContext
                {
                    EntityToken = token.EntityToken, EntityId = token.Entity.Id, EntityType = token.Entity.Type
                };
                PlayFabProfilesAPI.SetDisplayName(new SetDisplayNameRequest
                {
                    AuthenticationContext = entityContext,
                    DisplayName = nickname,
                    Entity = new PlayFab.ProfilesModels.EntityKey { Id = token.Entity.Id, Type = token.Entity.Type }
                }, _ => { }, error => Debug.LogWarning("[NicknameSetup] leaderboard display name sync failed code=" + error.Error));
            }, error => Debug.LogWarning("[NicknameSetup] entity token request failed code=" + error.Error));
        }
        [Serializable] private sealed class NicknameReply
        {
            public string Status;
            public bool NicknameSetupComplete;
            public string Nickname;
        }
    }
}
