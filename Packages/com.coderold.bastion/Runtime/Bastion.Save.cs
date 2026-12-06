using System.Threading.Tasks;
using Newtonsoft.Json;

namespace Bastion
{
    /// <summary>Cloud save: one JSON slot per player. Last write wins (v1 limitation).</summary>
    public static class BastionSave
    {
        private sealed class SavedAck
        {
            public bool Saved { get; }
            public SavedAck(bool saved) { Saved = saved; }
        }

        /// <summary>Uploads a serializable object as the player's save. Max 1MB after serialization.</summary>
        public static Task PutAsync<T>(this BastionClient client, T data)
        {
            var json = JsonConvert.SerializeObject(data);
            return PutJsonAsync(client, json);
        }

        /// <summary>Uploads a raw JSON string as the player's save.</summary>
        public static Task PutJsonAsync(this BastionClient client, string json)
        {
            return client.SendForJsonAsync<SavedAck>("PUT", "/api/save", json, requiresAuth: true);
        }

        /// <summary>Downloads the player's save and deserializes it. Returns default when no save exists yet.</summary>
        public static async Task<T> GetAsync<T>(this BastionClient client)
        {
            var json = await GetJsonAsync(client);
            return json == null ? default(T) : JsonConvert.DeserializeObject<T>(json);
        }

        /// <summary>Downloads the raw save JSON. Returns null when no save exists yet.</summary>
        public static async Task<string> GetJsonAsync(this BastionClient client)
        {
            var response = await client.SendAsync("GET", "/api/save", null, requiresAuth: true);
            if (response.StatusCode == 404)
                return null;
            if (!response.IsSuccess)
                throw new BastionException(BastionException.FromHttpStatus(response.StatusCode),
                    response.StatusCode, response.Body);

            return response.Body;
        }
    }
}
