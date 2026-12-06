using System.Collections.Generic;
using System.Threading.Tasks;

namespace Bastion
{
    /// <summary>Leaderboard submissions and queries. Requires a signed-in player.</summary>
    public static class BastionLeaderboard
    {
        public sealed class SubmitResult
        {
            public bool Improved { get; }
            public long BestScore { get; }
            public SubmitResult(bool improved, long bestScore) { Improved = improved; BestScore = bestScore; }
        }

        public sealed class LeaderboardRow
        {
            public string DisplayName { get; }
            public long Score { get; }
            public LeaderboardRow(string displayName, long score) { DisplayName = displayName; Score = score; }
        }

        public sealed class RankResult
        {
            public int Rank { get; }
            public long Score { get; }
            public RankResult(int rank, long score) { Rank = rank; Score = score; }
        }

        private sealed class SubmitScoreRequest
        {
            public long Score { get; }
            public SubmitScoreRequest(long score) { Score = score; }
        }

        /// <summary>Submits a score. The server only overwrites the stored score if it is higher.</summary>
        public static Task<SubmitResult> SubmitAsync(this BastionClient client,
            string boardId, long score)
        {
            ValidateBoardId(boardId);
            return client.SendForJsonAsync<SubmitResult>(
                "POST", $"/api/leaderboard/{boardId}/submit", new SubmitScoreRequest(score), requiresAuth: true);
        }

        public static Task<List<LeaderboardRow>> GetTopAsync(this BastionClient client,
            string boardId, int count = 10)
        {
            ValidateBoardId(boardId);
            count = System.Math.Clamp(count, 1, 100);
            return client.SendForJsonAsync<List<LeaderboardRow>>(
                "GET", $"/api/leaderboard/{boardId}/top?count={count}", null, requiresAuth: true);
        }

        /// <summary>The calling player's rank. Throws BastionException (NotFound) if they never submitted.</summary>
        public static Task<RankResult> GetRankAsync(this BastionClient client, string boardId)
        {
            ValidateBoardId(boardId);
            return client.SendForJsonAsync<RankResult>(
                "GET", $"/api/leaderboard/{boardId}/rank", null, requiresAuth: true);
        }

        private static void ValidateBoardId(string boardId)
        {
            if (string.IsNullOrWhiteSpace(boardId)
                || boardId.Length > 64
                || System.Text.RegularExpressions.Regex.IsMatch(boardId, @"[^a-zA-Z0-9_-]"))
                throw new System.ArgumentException(
                    "boardId must be 1-64 chars of [a-zA-Z0-9_-].", nameof(boardId));
        }
    }
}
