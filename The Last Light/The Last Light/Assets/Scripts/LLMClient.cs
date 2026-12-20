
using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Text;
using System;

public class LLMClient : MonoBehaviour
{
    public string apiUrl = "http://127.0.0.1:8000/chat";
    private string sessionId = Guid.NewGuid().ToString();

    [Serializable]
    public class ChatRequest
    {
        public string message;
        public string session_id;
        public string mode;
    }

    [Serializable]
    public class ChatResponse
    {
        public string message;
        public string emotion;
        public string decision;
    }

    public IEnumerator SendChat(
        string message,
        Action<ChatResponse> onResponse,
        string mode = "introduction")
    {
        ChatRequest data = new ChatRequest();
        data.message = message;
        data.session_id = sessionId;
        data.mode = mode;

        string json = JsonUtility.ToJson(data);

        using (UnityWebRequest request =
            new UnityWebRequest(apiUrl, "POST"))
        {
            byte[] body = Encoding.UTF8.GetBytes(json);

            request.uploadHandler =
                new UploadHandlerRaw(body);

            request.downloadHandler =
                new DownloadHandlerBuffer();

            request.SetRequestHeader(
                "Content-Type", "application/json"
            );

            request.timeout = 30;

            yield return request.SendWebRequest();

            if (request.result ==
                UnityWebRequest.Result.Success)
            {
                ChatResponse response =
                    JsonUtility.FromJson<ChatResponse>(
                        request.downloadHandler.text
                    );

                onResponse(response);
            }
            else
            {
                Debug.LogError(request.error);
                onResponse(null);
            }
        }
    }
}
