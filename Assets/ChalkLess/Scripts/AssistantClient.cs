using System;
using System.Collections;
using System.Text;
using ChalkLess.Core.Assistant;
using UnityEngine;
using UnityEngine.Networking;

namespace ChalkLess
{
    /// <summary>
    /// Talks to the owner's assistant proxy. The proxy address and app token come from
    /// <c>Resources/ChalkLessAssistant.json</c>, which is not committed. The app token only lets the app use the
    /// proxy's two narrow, rate-limited routes; no AI provider key is ever in the app.
    /// </summary>
    public sealed class AssistantClient
    {
        public const string ConfigResource = "ChalkLessAssistant";
        private const int TimeoutSeconds = 25;

        private readonly string baseUrl;
        private readonly string token;

        private AssistantClient(string baseUrl, string token)
        {
            this.baseUrl = baseUrl.TrimEnd('/');
            this.token = token;
        }

        /// <summary>Returns null when the app was built without an assistant config.</summary>
        public static AssistantClient Load()
        {
            var asset = Resources.Load<TextAsset>(ConfigResource);
            if (asset == null || !MiniJson.TryParse(asset.text, out object parsed) ||
                !(parsed is System.Collections.Generic.Dictionary<string, object> config) ||
                !(config.TryGetValue("url", out object url) && url is string address && address.StartsWith("https://")) ||
                !(config.TryGetValue("token", out object value) && value is string secret && secret.Length >= 16))
                return null;
            return new AssistantClient(address, secret);
        }

        /// <summary>POSTs JSON to a proxy route; calls <paramref name="done"/> with (ok, body or error text).</summary>
        public IEnumerator Post(string route, string json, Action<bool, string> done)
        {
            using var request = new UnityWebRequest(baseUrl + route, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = TimeoutSeconds
            };
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("x-chalkless-token", token);
            yield return request.SendWebRequest();

            string body = request.downloadHandler?.text ?? string.Empty;
            if (request.result == UnityWebRequest.Result.Success)
            {
                done(true, body);
                yield break;
            }
            string message = request.responseCode switch
            {
                0 => "No connection to the assistant. Try again, or carry on without it.",
                401 => "The assistant refused this app. Check the assistant setup.",
                429 => "The assistant is busy. Try again in a minute.",
                _ => AssistantMessages.ParseError(body) is string error ? $"Assistant: {error}." : "The assistant is unavailable right now."
            };
            Debug.LogWarning($"ChalkLess assistant {route} failed: {request.responseCode} {request.error}");
            done(false, message);
        }
    }
}
