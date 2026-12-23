using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Text;
using System;

[RequireComponent(typeof(AudioSource))]
public class VoiceClient : MonoBehaviour
{
    public string apiUrl = "http://127.0.0.1:8000/tts";

    private AudioSource audioSource;
    private float baseVolume;
    private int requestId = 0;
    private bool isLoading = false;

    public bool IsSpeaking =>
        isLoading || audioSource.isPlaying;

    [Serializable]
    public class TTSRequest
    {
        public string text;
    }

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        baseVolume = audioSource.volume;
    }

    public void Speak(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        StopSpeaking();

        isLoading = true;

        StartCoroutine(
            RequestVoice(message, requestId)
        );
    }

    IEnumerator RequestVoice(string message, int id)
    {
        TTSRequest data = new TTSRequest();
        data.text = message;

        string json = JsonUtility.ToJson(data);

        using (UnityWebRequest request =
            new UnityWebRequest(apiUrl, "POST"))
        {
            request.uploadHandler =
                new UploadHandlerRaw(
                    Encoding.UTF8.GetBytes(json)
                );

            request.downloadHandler =
                new DownloadHandlerAudioClip(
                    apiUrl, AudioType.MPEG
                );

            request.SetRequestHeader(
                "Content-Type", "application/json"
            );

            request.timeout = 35;

            yield return request.SendWebRequest();

            if (id != requestId)
                yield break;

            isLoading = false;

            if (request.result ==
                UnityWebRequest.Result.Success)
            {
                AudioClip clip =
                    DownloadHandlerAudioClip.GetContent(
                        request
                    );

                if (clip != null)
                {
                    audioSource.clip = clip;
                    audioSource.volume = baseVolume * ForestSound.Voice;
                    audioSource.Play();
                }
            }
            else
            {
                Debug.LogWarning(
                    "Seslendirme hatasi: " + request.error
                );
            }
        }
    }

    public void StopSpeaking()
    {
        requestId++;
        isLoading = false;

        audioSource.Stop();

        if (audioSource.clip != null)
        {
            Destroy(audioSource.clip);
            audioSource.clip = null;
        }
    }

    [ContextMenu("Test Voice")]
    void TestVoice()
    {
        if (Application.isPlaying)
        {
            Speak("Yabancý... Bu ormana neden geldin?");
        }
    }
}