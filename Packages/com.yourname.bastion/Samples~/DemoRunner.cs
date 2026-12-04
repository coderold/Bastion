using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;

namespace Bastion.Samples
{
    /// <summary>
    /// Drop this on a GameObject in the demo scene. It signs in as a guest,
    /// submits a score, reads the top 10 and the player's rank, then
    /// round-trips a small cloud save. Watch the console.
    /// </summary>
    public class DemoRunner : MonoBehaviour
    {
        [SerializeField] private BastionConfig _config;

        private BastionClient _client = null!;

        private void Start() => StartCoroutine(Run());

        private IEnumerator Run()
        {
            if (_config is null)
            {
                Debug.LogError("[Bastion] No BastionConfig assigned. Create one via Window > Bastion > Server Setup.");
                yield break;
            }

            _client = new BastionClient(_config);
            Debug.Log($"[Bastion] Connecting to {_config.ServerUrl} ...");

            yield return RunAsCoroutine(async () =>
            {
                var healthy = await _client.IsServerHealthyAsync();
                if (!healthy) throw new Exception("Server is not healthy. Is it running?");
                Debug.Log("[Bastion] Server healthy.");
            });

            // 1. Guest sign-in (reuses the same account on every run of this device).
            yield return RunAsCoroutine(async () =>
            {
                var auth = await _client.GuestAsync(BastionAuth.GetDeviceId());
                Debug.Log($"[Bastion] Signed in as guest {auth.UserId}.");
            });

            // 2. Leaderboard: submit, then top, then rank.
            yield return RunAsCoroutine(async () =>
            {
                var board = "main";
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
            yield return RunAsCoroutine(async () =>
            {
                var save = new PlayerSave
                {
                    level = 7,
                    coins = 250,
                    lastSavedUtc = DateTime.UtcNow
                };
                await _client.PutAsync(save);

                var loaded = await _client.GetAsync<PlayerSave>();
                Debug.Log(loaded is null
                    ? "[Bastion] No save came back (unexpected)."
                    : $"[Bastion] Save loaded: level {loaded.level}, {loaded.coins} coins.");
            });

            Debug.Log("[Bastion] Demo complete.");
        }

        /// <summary>Runs a Task to completion while keeping the frame alive.</summary>
        private IEnumerator RunAsCoroutine(Func<Task> work)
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
