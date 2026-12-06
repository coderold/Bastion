using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Bastion.Samples
{
    /// <summary>
    /// Drop this on a GameObject in the demo scene. It signs in as a guest,
    /// submits a leaderboard score, reads the top 10 and the player's rank,
    /// then round-trips a small cloud save. Watch the console for results.
    ///
    /// BastionConfig is located automatically — if the setup wizard already
    /// saved a config asset to your project, no manual wiring is needed.
    /// You can still drag a specific config into the slot to override.
    /// </summary>
    public class DemoRunner : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Leave empty to use the config saved by the setup wizard.")]
        private BastionConfig _config;

        private BastionClient _client = null!;

        private void Start() => StartCoroutine(Run());

        private IEnumerator Run()
        {
            // Auto-locate the config if none was assigned in the Inspector.
            if (_config == null)
                _config = FindConfig();

            if (_config == null)
            {
                Debug.LogError(
                    "[Bastion] No BastionConfig found. " +
                    "Run the setup wizard (Window > Bastion > Setup) first, " +
                    "or drag a BastionConfig asset into the DemoRunner component.");
                yield break;
            }

            _client = new BastionClient(_config);
            Debug.Log($"[Bastion] Connecting to {_config.ServerUrl} ...");

            yield return Await(async () =>
            {
                var healthy = await _client.IsServerHealthyAsync();
                if (!healthy) throw new Exception("Server is not healthy. Is it running?");
                Debug.Log("[Bastion] Server healthy.");
            });

            // 1. Guest sign-in — reuses the same account on every run on this device.
            yield return Await(async () =>
            {
                var auth = await _client.GuestAsync(BastionAuth.GetDeviceId());
                Debug.Log($"[Bastion] Signed in as guest {auth.UserId}.");
            });

            // 2. Leaderboard: submit, top 10, rank.
            yield return Await(async () =>
            {
                const string board = "main";
                var score = UnityEngine.Random.Range(100, 2000);

                var submit = await _client.SubmitAsync(board, score);
                Debug.Log($"[Bastion] Submitted {score}. Improved: {submit.Improved}, best: {submit.BestScore}.");

                var top = await _client.GetTopAsync(board, 10);
                Debug.Log($"[Bastion] Top {top.Count} on '{board}':");
                for (var i = 0; i < top.Count; i++)
                    Debug.Log($"[Bastion]   {i + 1}. {top[i].DisplayName} — {top[i].Score}");

                var rank = await _client.GetRankAsync(board);
                Debug.Log($"[Bastion] Your rank: {rank.Rank} (score {rank.Score}).");
            });

            // 3. Cloud save round-trip.
            yield return Await(async () =>
            {
                var save = new PlayerSave { level = 7, coins = 250, lastSavedUtc = DateTime.UtcNow };
                await _client.PutAsync(save);

                var loaded = await _client.GetAsync<PlayerSave>();
                Debug.Log(loaded is null
                    ? "[Bastion] No save came back (unexpected)."
                    : $"[Bastion] Save loaded: level {loaded.level}, {loaded.coins} coins.");
            });

            Debug.Log("[Bastion] Demo complete.");
        }

        /// <summary>
        /// Finds a BastionConfig asset in the project. Checks Assets/BastionConfig.asset
        /// first (the wizard's default path), then falls back to any config in the project.
        /// Editor-only; at runtime the Inspector field must be assigned.
        /// </summary>
        private static BastionConfig FindConfig()
        {
#if UNITY_EDITOR
            const string defaultPath = "Assets/BastionConfig.asset";
            var config = AssetDatabase.LoadAssetAtPath<BastionConfig>(defaultPath);
            if (config != null) return config;

            var guids = AssetDatabase.FindAssets("t:BastionConfig");
            if (guids.Length > 0)
                return AssetDatabase.LoadAssetAtPath<BastionConfig>(
                    AssetDatabase.GUIDToAssetPath(guids[0]));
#endif
            return null;
        }

        /// <summary>Runs a Task to completion on the main thread while keeping frames alive.</summary>
        private static IEnumerator Await(Func<Task> work)
        {
            var task = work();
            while (!task.IsCompleted)
                yield return null;
            if (task.IsFaulted)
                Debug.LogException(task.Exception!.GetBaseException());
        }

        [Serializable]
        private class PlayerSave
        {
            public int level;
            public int coins;
            public DateTime lastSavedUtc;
        }
    }
}
