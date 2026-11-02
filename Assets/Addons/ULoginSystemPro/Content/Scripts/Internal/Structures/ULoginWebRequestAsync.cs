using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace MFPS.ULogin
{
    public class ULoginWebRequestAsync
    {
        public static async Task<UnityWebRequest> GetAsync(string url)
        {
            var request = UnityWebRequest.Get(url);
            return await SendAsync(request);
        }

        public static async Task<UnityWebRequest> PostAsync(string url, WWWForm body)
        {
            var request = UnityWebRequest.Post(url, body);
            return await SendAsync(request);
        }

        private static async Task<UnityWebRequest> SendAsync(UnityWebRequest request)
        {
            var operation = request.SendWebRequest();

            while (!operation.isDone)
            {
#if UNITY_EDITOR
                if (!UnityEditor.EditorApplication.isPlaying)
                {
                    // Manually advance the editor frame while waiting
                    await Task.Delay(100); // Small delay to prevent freezing
                    continue;
                }
#endif
                await Task.Yield(); // allows other tasks and editor to remain responsive
            }

            return request;
        }
    }
}