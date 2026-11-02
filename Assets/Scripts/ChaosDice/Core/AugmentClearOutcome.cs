using System;
using System.Numerics;
using UnityEngine;
namespace ChaosDice
{
    public readonly struct AugmentClearOutcome
    {
        public readonly BigInteger BaseReward,ClearPaid,ExtraPaid,InterestPaid,Total;
        public readonly int LeakDamage;
        public readonly bool HasAsset,HasCompound,HasFlawless;
        public AugmentClearOutcome(BigInteger baseline,BigInteger clear,BigInteger extra,BigInteger interest,BigInteger total,int leaks,bool asset=false,bool compound=false,bool flawless=false)
        {BaseReward=baseline;ClearPaid=clear;ExtraPaid=extra;InterestPaid=interest;Total=total;LeakDamage=leaks;HasAsset=asset;HasCompound=compound;HasFlawless=flawless;}
        public static event Action<AugmentClearOutcome> Confirmed;
        internal static void Publish(AugmentClearOutcome outcome)=>Confirmed?.Invoke(outcome);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()=>Confirmed=null;
    }
}
