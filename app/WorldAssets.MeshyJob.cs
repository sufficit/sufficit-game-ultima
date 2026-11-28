using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace Ultima.Server;

sealed partial class WorldAssets
{
    sealed class MeshyJob(string id, string prompt, string by)
    {
        public string Id = id;
        public string Prompt = prompt;
        public string By = by;
        public volatile string Status = "running";
        public string? Error;
        public JsonObject? Asset;
    }
}
