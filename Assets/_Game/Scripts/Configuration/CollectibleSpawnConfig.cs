using UnityEngine;

namespace HillRacing.Configuration
{
    [CreateAssetMenu(fileName = "CollectibleSpawn_Default", menuName = "Hill Racing/Gameplay/Collectible Spawn Config")]
    public sealed class CollectibleSpawnConfig : ScriptableObject
    {
        [Header("Prefabs")]
        [SerializeField] private GameObject coinPrefab;
        [SerializeField] private GameObject fuelPrefab;

        [Header("Coin Pattern Spawning")]
        [SerializeField] [Range(0f, 1f)] private float coinPatternSpawnChance = 0.85f;
        [SerializeField] [Range(3, 12)] private int minCoinsPerPattern = 4;
        [SerializeField] [Range(4, 15)] private int maxCoinsPerPattern = 8;
        [SerializeField] [Min(0.8f)] private float coinSpacingWorldUnits = 1.65f;
        [SerializeField] [Min(0.4f)] private float coinHeightAboveTerrain = 0.95f;
        [SerializeField] [Min(0.5f)] private float jumpArcExtraHeight = 1.85f;
        [SerializeField] [Min(4f)] private float firstCoinSafeStartX = 10f;
        [SerializeField] private int[] coinValueTiers = new int[] { 5, 10, 15, 50, 100 };

        [Header("Coin Tier Visual Sprites (5 / 10 / 15 / 50 / 100)")]
        [SerializeField] private Sprite[] coinTierSprites;

        [Header("Fuel Pickup Placement")]
        [SerializeField] [Min(20f)] private float minFuelSpacingMeters = 65f;
        [SerializeField] [Min(30f)] private float maxFuelSpacingMeters = 105f;
        [SerializeField] [Min(10f)] private float firstFuelDistanceMeters = 75f;
        [SerializeField] [Min(0.4f)] private float fuelHeightAboveTerrain = 1.05f;
        [SerializeField] [Range(10f, 100f)] private float fuelRefillAmount = 100f;
        [SerializeField] [Range(10f, 45f)] private float maxFuelPlacementSlopeDegrees = 30f;

        [Header("Pooling")]
        [SerializeField] [Range(16, 256)] private int coinPoolPrewarm = 48;
        [SerializeField] [Range(24, 512)] private int maxPooledCoins = 128;
        [SerializeField] [Range(2, 24)] private int fuelPoolPrewarm = 6;
        [SerializeField] [Range(4, 32)] private int maxPooledFuel = 16;

        public GameObject CoinPrefab => coinPrefab;
        public GameObject FuelPrefab => fuelPrefab;
        public float CoinPatternSpawnChance => coinPatternSpawnChance;
        public int MinCoinsPerPattern => minCoinsPerPattern;
        public int MaxCoinsPerPattern => maxCoinsPerPattern;
        public float CoinSpacingWorldUnits => coinSpacingWorldUnits;
        public float CoinHeightAboveTerrain => coinHeightAboveTerrain;
        public float JumpArcExtraHeight => jumpArcExtraHeight;
        public float FirstCoinSafeStartX => firstCoinSafeStartX;
        public int[] CoinValueTiers => coinValueTiers;
        public Sprite[] CoinTierSprites => coinTierSprites;
        public float MinFuelSpacingMeters => minFuelSpacingMeters;
        public float MaxFuelSpacingMeters => maxFuelSpacingMeters;
        public float FirstFuelDistanceMeters => firstFuelDistanceMeters;
        public float FuelHeightAboveTerrain => fuelHeightAboveTerrain;
        public float FuelRefillAmount => fuelRefillAmount;
        public float MaxFuelPlacementSlopeDegrees => maxFuelPlacementSlopeDegrees;
        public int CoinPoolPrewarm => coinPoolPrewarm;
        public int MaxPooledCoins => maxPooledCoins;
        public int FuelPoolPrewarm => fuelPoolPrewarm;
        public int MaxPooledFuel => maxPooledFuel;

        public int GetCoinTierIndexForDistance(float distanceMeters)
        {
            if (coinValueTiers == null || coinValueTiers.Length == 0)
            {
                return 0;
            }

            int maxIndex = coinValueTiers.Length - 1;
            if (distanceMeters >= 420f && maxIndex >= 4)
            {
                return 4;
            }

            if (distanceMeters >= 240f && maxIndex >= 3)
            {
                return 3;
            }

            if (distanceMeters >= 110f && maxIndex >= 2)
            {
                return 2;
            }

            if (distanceMeters >= 45f && maxIndex >= 1)
            {
                return 1;
            }

            return 0;
        }

        /// <summary>
        /// Selects varied, escalating coin denominations (e.g. 5 / 10 / 15 / 50 / 100) based on distance,
        /// deterministic pattern roll, and whether this coin sits on an elevated jump/hill apex.
        /// </summary>
        public int GetCoinTierIndexForSpawn(float distanceMeters, double patternRoll01, bool isApexCoin)
        {
            if (coinValueTiers == null || coinValueTiers.Length == 0)
            {
                return 0;
            }

            int maxIndex = coinValueTiers.Length - 1;
            int baseTier;

            if (distanceMeters < 85f)
            {
                // Early Easy: crisp mix of 5 and 10, with 15 on crests/jumps
                baseTier = patternRoll01 < 0.50 ? 0 : 1;
            }
            else if (distanceMeters < 200f)
            {
                // Late Easy -> Medium: mix of 10, 15, and 50 on highlights
                if (patternRoll01 < 0.25) baseTier = 0;
                else if (patternRoll01 < 0.62) baseTier = 1;
                else if (patternRoll01 < 0.90) baseTier = 2;
                else baseTier = 3;
            }
            else if (distanceMeters < 420f)
            {
                // Medium Zone: mix of 15, 50, and 100 on jump arcs
                if (patternRoll01 < 0.20) baseTier = 1;
                else if (patternRoll01 < 0.56) baseTier = 2;
                else if (patternRoll01 < 0.88) baseTier = 3;
                else baseTier = 4;
            }
            else
            {
                // Hard Zone: rich 50 and 100 payouts with occasional 15 lead-ins
                if (patternRoll01 < 0.16) baseTier = 2;
                else if (patternRoll01 < 0.58) baseTier = 3;
                else baseTier = 4;
            }

            if (isApexCoin && baseTier < maxIndex)
            {
                baseTier++;
            }

            return Mathf.Clamp(baseTier, 0, maxIndex);
        }

        public int GetCoinValueForTier(int tierIndex)
        {
            if (coinValueTiers == null || coinValueTiers.Length == 0)
            {
                return 5;
            }

            int clamped = Mathf.Clamp(tierIndex, 0, coinValueTiers.Length - 1);
            return Mathf.Max(1, coinValueTiers[clamped]);
        }

        public Sprite GetCoinSpriteForTier(int tierIndex)
        {
            if (coinTierSprites == null || coinTierSprites.Length == 0)
            {
                return null;
            }

            int clamped = Mathf.Clamp(tierIndex, 0, coinTierSprites.Length - 1);
            return coinTierSprites[clamped];
        }

        public bool Validate(out string errorMessage)
        {
            if (minCoinsPerPattern < 1 || maxCoinsPerPattern < minCoinsPerPattern)
            {
                errorMessage = "MaxCoinsPerPattern must be >= MinCoinsPerPattern >= 1.";
                return false;
            }

            if (coinSpacingWorldUnits <= 0.1f)
            {
                errorMessage = "CoinSpacingWorldUnits must be > 0.1.";
                return false;
            }

            if (minFuelSpacingMeters <= 10f || maxFuelSpacingMeters < minFuelSpacingMeters)
            {
                errorMessage = "MaxFuelSpacingMeters must be >= MinFuelSpacingMeters > 10.";
                return false;
            }

            if (fuelRefillAmount <= 0f)
            {
                errorMessage = "FuelRefillAmount must be positive.";
                return false;
            }

            if (coinValueTiers == null || coinValueTiers.Length == 0)
            {
                errorMessage = "CoinValueTiers must contain at least one value.";
                return false;
            }

            for (int i = 0; i < coinValueTiers.Length; i++)
            {
                if (coinValueTiers[i] <= 0)
                {
                    errorMessage = $"CoinValueTiers[{i}] must be positive.";
                    return false;
                }
            }

            errorMessage = string.Empty;
            return true;
        }

        public static CollectibleSpawnConfig CreateRuntimeInstance(
            float minFuelSpacing = 65f,
            float maxFuelSpacing = 105f,
            float firstFuelMeters = 75f,
            float fuelRefill = 100f)
        {
            CollectibleSpawnConfig cfg = CreateInstance<CollectibleSpawnConfig>();
            cfg.minFuelSpacingMeters = minFuelSpacing;
            cfg.maxFuelSpacingMeters = maxFuelSpacing;
            cfg.firstFuelDistanceMeters = firstFuelMeters;
            cfg.fuelRefillAmount = fuelRefill;
            return cfg;
        }

        private void OnValidate()
        {
            minCoinsPerPattern = Mathf.Clamp(minCoinsPerPattern, 1, 15);
            maxCoinsPerPattern = Mathf.Clamp(maxCoinsPerPattern, minCoinsPerPattern, 20);
            coinSpacingWorldUnits = Mathf.Max(0.5f, coinSpacingWorldUnits);
            minFuelSpacingMeters = Mathf.Max(20f, minFuelSpacingMeters);
            maxFuelSpacingMeters = Mathf.Max(minFuelSpacingMeters, maxFuelSpacingMeters);
            firstFuelDistanceMeters = Mathf.Max(10f, firstFuelDistanceMeters);
            fuelRefillAmount = Mathf.Clamp(fuelRefillAmount, 10f, 100f);
            maxPooledCoins = Mathf.Max(coinPoolPrewarm, maxPooledCoins);
            maxPooledFuel = Mathf.Max(fuelPoolPrewarm, maxPooledFuel);
        }
    }
}
