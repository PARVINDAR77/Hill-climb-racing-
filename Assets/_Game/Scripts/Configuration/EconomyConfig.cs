using UnityEngine;

namespace HillRacing.Configuration
{
    [CreateAssetMenu(fileName = "EconomyConfig_Default", menuName = "Hill Racing/Progression/Economy Config")]
    public sealed class EconomyConfig : ScriptableObject
    {
        [Header("Wallet Limits")]
        [SerializeField] [Min(0)] private long startingCoins = 0;
        [SerializeField] [Min(1000)] private long maxCoinBalance = 999999999L;

        [Header("Stunt & Milestone Rewards")]
        [SerializeField] [Min(0)] private int frontFlipBonusCoins = 1000;
        [SerializeField] [Min(0)] private int backFlipBonusCoins = 1000;
        [SerializeField] [Min(0)] private int airtimeBaseBonusCoins = 250;
        [SerializeField] [Min(0)] private int airtimeBonusPerExtraSecond = 250;
        [SerializeField] [Min(0)] private int newRecordBonusCoins = 500;
        [SerializeField] [Min(0)] private int coinsPerHundredMetersBonus = 100;

        public long StartingCoins => startingCoins;
        public long MaxCoinBalance => maxCoinBalance;
        public int FrontFlipBonusCoins => frontFlipBonusCoins;
        public int BackFlipBonusCoins => backFlipBonusCoins;
        public int AirtimeBaseBonusCoins => airtimeBaseBonusCoins;
        public int AirtimeBonusPerExtraSecond => airtimeBonusPerExtraSecond;
        public int NewRecordBonusCoins => newRecordBonusCoins;
        public int CoinsPerHundredMetersBonus => coinsPerHundredMetersBonus;

        public bool Validate(out string errorMessage)
        {
            if (startingCoins < 0 || maxCoinBalance < 1000 || startingCoins > maxCoinBalance)
            {
                errorMessage = "Wallet limits must satisfy 0 <= StartingCoins <= MaxCoinBalance and MaxCoinBalance >= 1000.";
                return false;
            }

            if (frontFlipBonusCoins < 0 || backFlipBonusCoins < 0 || airtimeBaseBonusCoins < 0 ||
                airtimeBonusPerExtraSecond < 0 || newRecordBonusCoins < 0 || coinsPerHundredMetersBonus < 0)
            {
                errorMessage = "Reward values must be non-negative.";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        public static EconomyConfig CreateRuntimeInstance(
            long startCoins = 0,
            long maxBalance = 999999999L,
            int flipBonus = 1000,
            int airtimeBase = 250,
            int recordBonus = 500)
        {
            EconomyConfig cfg = CreateInstance<EconomyConfig>();
            cfg.startingCoins = startCoins;
            cfg.maxCoinBalance = maxBalance;
            cfg.frontFlipBonusCoins = flipBonus;
            cfg.backFlipBonusCoins = flipBonus;
            cfg.airtimeBaseBonusCoins = airtimeBase;
            cfg.newRecordBonusCoins = recordBonus;
            return cfg;
        }
    }
}
