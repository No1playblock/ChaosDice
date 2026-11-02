using System;

namespace ChaosDice
{
    public sealed partial class EconomySystem
    {
        private int notificationDepth;
        private bool notificationPending;
        // Coalesce external economy observers until investment/refund transaction commit.
        public IDisposable DeferNotifications()
        {
            notificationDepth++;
            return new NotificationScope(this);
        }
        private void NotifyBalanceChanged()
        {
            rules?.Preparation.UpdateGold(Gold); // #66 latches at every actual balance change.
            if (notificationDepth > 0) { notificationPending = true; return; }
            rules?.UpdateCurrentGold(Gold);
            Changed?.Invoke();
        }
        private sealed class NotificationScope : IDisposable
        {
            private EconomySystem owner;
            public NotificationScope(EconomySystem owner) { this.owner = owner; }
            public void Dispose()
            {
                if (owner == null) return;
                var model = owner; owner = null;
                if (--model.notificationDepth == 0 && model.notificationPending)
                {
                    model.notificationPending = false;
                    model.NotifyBalanceChanged();
                }
            }
        }
    }
}
