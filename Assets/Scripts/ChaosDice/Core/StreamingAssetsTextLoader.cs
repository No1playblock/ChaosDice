using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace ChaosDice
{
    internal enum StreamingAssetLoadState
    {
        NotStarted,
        Loading,
        Loaded,
        Failed
    }

    internal readonly struct StreamingAssetsTextResult
    {
        public StreamingAssetsTextResult(bool succeeded, string uri, string text, string error)
        {
            Succeeded = succeeded;
            Uri = uri;
            Text = text;
            Error = error;
        }

        public bool Succeeded { get; }
        public string Uri { get; }
        public string Text { get; }
        public string Error { get; }
    }

    internal static class StreamingAssetsTextLoader
    {
        public static IEnumerator LoadText(string relativePath, Action<StreamingAssetsTextResult> completed)
        {
            var uri = BuildUri(relativePath);
            using (var request = UnityWebRequest.Get(uri))
            {
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    var reason = request.result + ", HTTP " + request.responseCode + ": " + request.error;
                    Debug.LogError("[StreamingAssetsTextLoader] Failed to read '" + relativePath + "' at " + uri + ": " + reason);
                    completed?.Invoke(new StreamingAssetsTextResult(false, uri, null, reason));
                    yield break;
                }

                completed?.Invoke(new StreamingAssetsTextResult(true, uri, request.downloadHandler.text, null));
            }
        }

        internal static string BuildUri(string relativePath)
        {
            var basePath = (Application.streamingAssetsPath ?? string.Empty).Replace('\\', '/').TrimEnd('/');
            var normalizedRelativePath = (relativePath ?? string.Empty).Replace('\\', '/').TrimStart('/');
            var combined = basePath + "/" + normalizedRelativePath;
            return combined.IndexOf("://", StringComparison.Ordinal) >= 0
                ? combined
                : new Uri(combined).AbsoluteUri;
        }
    }
}
