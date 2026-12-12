using System.Collections.Generic;
using UnityEngine;

namespace HillRacing.Collectibles
{
    public sealed class CollectiblePool : MonoBehaviour
    {
        [SerializeField] private GameObject coinPrefab;
        [SerializeField] private GameObject fuelPrefab;

        private readonly Stack<CoinCollectible> inactiveCoins = new Stack<CoinCollectible>(64);
        private readonly Stack<FuelCollectible> inactiveFuel = new Stack<FuelCollectible>(16);

        private int maxCoins = 128;
        private int maxFuel = 16;

        public int InactiveCoinCount => inactiveCoins.Count;
        public int InactiveFuelCount => inactiveFuel.Count;

        public void Configure(GameObject coinTemplate, GameObject fuelTemplate, int coinPrewarm, int maxCoinCount, int fuelPrewarm, int maxFuelCount)
        {
            if (coinTemplate != null)
            {
                coinPrefab = coinTemplate;
            }

            if (fuelTemplate != null)
            {
                fuelPrefab = fuelTemplate;
            }

            maxCoins = Mathf.Max(16, maxCoinCount);
            maxFuel = Mathf.Max(4, maxFuelCount);

            PrewarmCoins(coinPrewarm);
            PrewarmFuel(fuelPrewarm);
        }

        public CoinCollectible AcquireCoin()
        {
            while (inactiveCoins.Count > 0)
            {
                CoinCollectible coin = inactiveCoins.Pop();
                if (coin != null)
                {
                    return coin;
                }
            }

            return CreateCoinInstance();
        }

        public FuelCollectible AcquireFuel()
        {
            while (inactiveFuel.Count > 0)
            {
                FuelCollectible fuel = inactiveFuel.Pop();
                if (fuel != null)
                {
                    return fuel;
                }
            }

            return CreateFuelInstance();
        }

        public void ReleaseCoin(CoinCollectible coin)
        {
            if (coin == null)
            {
                return;
            }

            coin.ResetForPool();
            if (inactiveCoins.Count < maxCoins)
            {
                inactiveCoins.Push(coin);
            }
            else
            {
                Destroy(coin.gameObject);
            }
        }

        public void ReleaseFuel(FuelCollectible fuel)
        {
            if (fuel == null)
            {
                return;
            }

            fuel.ResetForPool();
            if (inactiveFuel.Count < maxFuel)
            {
                inactiveFuel.Push(fuel);
            }
            else
            {
                Destroy(fuel.gameObject);
            }
        }

        private void PrewarmCoins(int target)
        {
            int count = Mathf.Clamp(target, 0, maxCoins);
            while (inactiveCoins.Count < count)
            {
                CoinCollectible coin = CreateCoinInstance();
                coin.ResetForPool();
                inactiveCoins.Push(coin);
            }
        }

        private void PrewarmFuel(int target)
        {
            int count = Mathf.Clamp(target, 0, maxFuel);
            while (inactiveFuel.Count < count)
            {
                FuelCollectible fuel = CreateFuelInstance();
                fuel.ResetForPool();
                inactiveFuel.Push(fuel);
            }
        }

        private CoinCollectible CreateCoinInstance()
        {
            GameObject go;
            if (coinPrefab != null)
            {
                go = Instantiate(coinPrefab, transform);
            }
            else
            {
                go = CreateFallbackCollectibleObject("CoinCollectible", 0.36f);
                go.AddComponent<CoinCollectible>();
            }

            CoinCollectible component = go.GetComponent<CoinCollectible>();
            if (component == null)
            {
                component = go.AddComponent<CoinCollectible>();
            }

            go.layer = 10; // Collectibles layer
            return component;
        }

        private FuelCollectible CreateFuelInstance()
        {
            GameObject go;
            if (fuelPrefab != null)
            {
                go = Instantiate(fuelPrefab, transform);
            }
            else
            {
                go = CreateFallbackCollectibleObject("FuelCollectible", 0.48f);
                go.AddComponent<FuelCollectible>();
            }

            FuelCollectible component = go.GetComponent<FuelCollectible>();
            if (component == null)
            {
                component = go.AddComponent<FuelCollectible>();
            }

            go.layer = 10; // Collectibles layer
            return component;
        }

        private GameObject CreateFallbackCollectibleObject(string objName, float radius)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            go.layer = 10;
            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = radius;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "Collectibles";
            sr.sortingOrder = 0;
            return go;
        }
    }
}
