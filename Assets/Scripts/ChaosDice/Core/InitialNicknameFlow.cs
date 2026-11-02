using System;

namespace ChaosDice
{
    public enum NicknameFailure { None, Rejected, Connection }
    public enum NicknameSetupState { Guest, Checking, Required, Saving, ReadFailed, SaveFailed, Rejected, Complete }

    public sealed class InitialNicknameResult
    {
        public bool NicknameSetupComplete;
        public string Nickname;
        public NicknameFailure Failure;
    }

    // UI depends on this contract; only the integration adapter uses the SDK.
    public interface IInitialNicknameBackend
    {
        void ReadInitialNickname(Action<InitialNicknameResult> completed);
        void SetInitialNickname(string nickname, Action<InitialNicknameResult> completed);
    }

    public static class AccountSessionEvents
    {
        public static event Action Authenticated;
        public static event Action Ready;
        public static bool IsAuthenticated { get; private set; }
        public static string Nickname { get; private set; }
        public static bool IsRankEligible => IsAuthenticated && InitialNicknameFlow.IsValid(Nickname);
        public static void NotifyAuthenticated()
        {
            IsAuthenticated = true;
            Nickname = null;
            Authenticated?.Invoke();
        }
        public static void NotifyNicknameReady(string nickname)
        {
            if (!IsAuthenticated || !InitialNicknameFlow.IsValid(nickname)) return;
            Nickname = nickname.Trim();
            Ready?.Invoke();
        }
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { IsAuthenticated = false; Nickname = null; Authenticated = null; Ready = null; }
    }

    public sealed class InitialNicknameFlow
    {
        private readonly IInitialNicknameBackend backend;
        private readonly Action<string> saveCache;
        private int requestVersion;
        private float pendingSeconds;
        public event Action Changed;
        public NicknameSetupState State { get; private set; } = NicknameSetupState.Guest;
        public string Input { get; private set; } = string.Empty;
        public bool BlocksAccountEntry => State != NicknameSetupState.Guest && State != NicknameSetupState.Complete;
        public bool Busy => State == NicknameSetupState.Checking || State == NicknameSetupState.Saving;
        public bool CanSubmit => !Busy && BlocksAccountEntry && IsValid(Input) && State != NicknameSetupState.ReadFailed;

        public InitialNicknameFlow(IInitialNicknameBackend backend, Action<string> saveCache)
        {
            this.backend = backend ?? throw new ArgumentNullException(nameof(backend));
            this.saveCache = saveCache ?? throw new ArgumentNullException(nameof(saveCache));
        }

        public static bool IsValid(string input)
        {
            if (input == null) return false;
            // Check controls before trim so a pasted newline is never silently accepted.
            foreach (var c in input) if (char.IsControl(c)) return false;
            var name = input.Trim();
            return name.Length >= 2 && name.Length <= 12;
        }

        public void Begin(bool authenticated)
        {
            requestVersion++;
            Input = string.Empty;
            if (!authenticated) { SetState(NicknameSetupState.Guest); return; }
            State = NicknameSetupState.Required;
            Read();
        }

        public void Edit(string value)
        {
            if (Busy) return;
            Input = value ?? string.Empty;
            if (State == NicknameSetupState.Rejected || State == NicknameSetupState.SaveFailed)
                State = NicknameSetupState.Required;
            Changed?.Invoke();
        }

        public void Read()
        {
            if (Busy) return;
            var version = ++requestVersion;
            SetState(NicknameSetupState.Checking);
            try { backend.ReadInitialNickname(result => Accept(version, result, false)); }
            catch { Accept(version, null, false); }
        }

        public void Submit()
        {
            if (!CanSubmit) return;
            var version = ++requestVersion;
            SetState(NicknameSetupState.Saving);
            try { backend.SetInitialNickname(Input.Trim(), result => Accept(version, result, true)); }
            catch { Accept(version, null, true); }
        }

        public void Tick(float unscaledSeconds)
        {
            if (!Busy) return;
            pendingSeconds += unscaledSeconds;
            if (pendingSeconds < 15f) return;
            bool saving = State == NicknameSetupState.Saving;
            requestVersion++; // Late callbacks cannot complete a timed-out request.
            SetState(saving ? NicknameSetupState.SaveFailed : NicknameSetupState.ReadFailed);
        }

        private void Accept(int version, InitialNicknameResult result, bool saving)
        {
            if (version != requestVersion || !Busy) return;
            if (result == null || result.Failure != NicknameFailure.None)
            {
                SetState(saving && result?.Failure == NicknameFailure.Rejected
                    ? NicknameSetupState.Rejected : saving ? NicknameSetupState.SaveFailed : NicknameSetupState.ReadFailed);
                return;
            }
            if (result.NicknameSetupComplete && IsValid(result.Nickname))
            {
                saveCache(result.Nickname.Trim());
                SetState(NicknameSetupState.Complete);
                return;
            }
            // Never treat an incomplete/malformed write response as success.
            SetState(saving || result.NicknameSetupComplete
                ? saving ? NicknameSetupState.SaveFailed : NicknameSetupState.ReadFailed
                : NicknameSetupState.Required);
        }

        private void SetState(NicknameSetupState state)
        {
            State = state;
            pendingSeconds = 0;
            Changed?.Invoke();
        }
    }
}
