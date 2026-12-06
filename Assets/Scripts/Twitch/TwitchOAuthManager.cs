using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class TwitchOAuthManager : MonoBehaviour
{
    [Header("Twitch OAuth")]
    [SerializeField] private string clientId = "";

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs = true;

    private const string DeviceEndpoint =
        "https://id.twitch.tv/oauth2/device";

    private const string TokenEndpoint =
        "https://id.twitch.tv/oauth2/token";

    private const string ValidateEndpoint =
        "https://id.twitch.tv/oauth2/validate";

    private const string UsersEndpoint =
        "https://api.twitch.tv/helix/users";

    private const string RequiredScope =
        "user:read:chat";

    private const string TokenFileName =
        "twitch_oauth.json";

    public bool IsAuthenticated { get; private set; }

    public string AccessToken { get; private set; }

    public string RefreshToken { get; private set; }

    public string UserId { get; private set; }

    public string ClientId => clientId;
    public string Username { get; private set; }

    public event Action OnAuthenticationStarted;
    public event Action OnAuthenticated;
    public event Action<string> OnAuthenticationError;

    [Serializable]
    private class DeviceResponse
    {
        public string device_code;
        public int expires_in;
        public int interval;
        public string user_code;
        public string verification_uri;
    }

    [Serializable]
    private class TokenResponse
    {
        public string access_token;
        public int expires_in;
        public string refresh_token;
        public string token_type;

        public string[] scope;
    }

    [Serializable]
    private class UserResponse
    {
        public UserData[] data;
    }

    [Serializable]
    private class UserData
    {
        public string id;
        public string login;
        public string display_name;
    }

    [Serializable]
    private class StoredToken
    {
        public string accessToken;
        public string refreshToken;
        public long expiresAtUtc;
    }

    private string TokenFilePath =>
        Path.Combine(Application.persistentDataPath, TokenFileName);

    public void Initialize()
    {
        if (string.IsNullOrWhiteSpace(clientId))
        {
            LogError("Client ID is missing.");
            return;
        }

        StartCoroutine(InitializeOAuth());
    }

    public void StartAuthentication()
    {
        if (string.IsNullOrWhiteSpace(clientId))
        {
            LogError("Cannot authenticate: Client ID is missing.");
            return;
        }

        StartCoroutine(DeviceAuthenticationFlow());
    }

    private IEnumerator InitializeOAuth()
    {
        Log("Initializing Twitch OAuth...");

        StoredToken storedToken = LoadStoredToken();

        if (storedToken != null &&
            !string.IsNullOrWhiteSpace(storedToken.refreshToken))
        {
            AccessToken = storedToken.accessToken;
            RefreshToken = storedToken.refreshToken;

            if (IsAccessTokenStillValid(storedToken.expiresAtUtc))
            {
                Log("Stored access token found.");

                yield return StartCoroutine(
                    ValidateAndLoadUser()
                );

                if (IsAuthenticated)
                    yield break;
            }

            Log("Access token expired. Trying refresh...");

            bool refreshSuccess = false;

            yield return StartCoroutine(
                RefreshAccessToken(
                    success => refreshSuccess = success
                )
            );

            if (refreshSuccess)
            {
                yield return StartCoroutine(
                    ValidateAndLoadUser()
                );

                if (IsAuthenticated)
                    yield break;
            }
        }

        Log("No valid Twitch authentication found.");

        yield return StartCoroutine(
            DeviceAuthenticationFlow()
        );
    }

    private IEnumerator DeviceAuthenticationFlow()
    {
        OnAuthenticationStarted?.Invoke();

        Log("Requesting Twitch device code...");

        WWWForm form = new WWWForm();

        form.AddField("client_id", clientId);
        form.AddField("scopes", RequiredScope);

        using (UnityWebRequest request =
               UnityWebRequest.Post(DeviceEndpoint, form))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                AuthenticationFailed(
                    "Device code request failed: " +
                    request.error
                );

                yield break;
            }

            DeviceResponse response =
                JsonUtility.FromJson<DeviceResponse>(
                    request.downloadHandler.text
                );

            if (response == null ||
                string.IsNullOrWhiteSpace(response.device_code))
            {
                AuthenticationFailed(
                    "Invalid device code response."
                );

                yield break;
            }

            Log(
                $"Twitch authorization required.\n" +
                $"Open: {response.verification_uri}\n" +
                $"Code: {response.user_code}"
            );

            Application.OpenURL(response.verification_uri);

            yield return StartCoroutine(
                PollForDeviceToken(
                    response.device_code,
                    response.interval,
                    response.expires_in
                )
            );
        }
    }

    private IEnumerator PollForDeviceToken(
        string deviceCode,
        int intervalSeconds,
        int expiresInSeconds)
    {
        float elapsed = 0f;

        if (intervalSeconds < 1)
            intervalSeconds = 5;

        while (elapsed < expiresInSeconds)
        {
            yield return new WaitForSeconds(
                intervalSeconds
            );

            elapsed += intervalSeconds;

            WWWForm form = new WWWForm();

            form.AddField("client_id", clientId);
            form.AddField("device_code", deviceCode);
            form.AddField(
                "grant_type",
                "urn:ietf:params:oauth:grant-type:device_code"
            );

            using (UnityWebRequest request =
                   UnityWebRequest.Post(TokenEndpoint, form))
            {
                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    TokenResponse token =
                        JsonUtility.FromJson<TokenResponse>(
                            request.downloadHandler.text
                        );

                    if (token != null &&
                        !string.IsNullOrWhiteSpace(
                            token.access_token))
                    {
                        AccessToken = token.access_token;
                        RefreshToken = token.refresh_token;

                        SaveToken(
                            AccessToken,
                            RefreshToken,
                            token.expires_in
                        );

                        Log("Twitch authentication successful.");

                        yield return StartCoroutine(
                            ValidateAndLoadUser()
                        );

                        yield break;
                    }
                }

                string error =
                    request.downloadHandler != null
                        ? request.downloadHandler.text
                        : "";

                if (error.Contains("authorization_pending"))
                {
                    Log("Waiting for Twitch authorization...");
                    continue;
                }

                if (error.Contains("slow_down"))
                {
                    intervalSeconds += 5;

                    Log(
                        $"Twitch requested slower polling. " +
                        $"New interval: {intervalSeconds}s"
                    );

                    continue;
                }

                if (error.Contains("expired_token"))
                {
                    AuthenticationFailed(
                        "The Twitch device code expired."
                    );

                    yield break;
                }

                if (error.Contains("access_denied"))
                {
                    AuthenticationFailed(
                        "Twitch authorization was denied."
                    );

                    yield break;
                }

                if (!string.IsNullOrWhiteSpace(error))
                {
                    AuthenticationFailed(
                        "Twitch token request failed: " +
                        error
                    );

                    yield break;
                }
            }
        }

        AuthenticationFailed(
            "Twitch device authorization timed out."
        );
    }

    private IEnumerator RefreshAccessToken(
        Action<bool> callback)
    {
        if (string.IsNullOrWhiteSpace(RefreshToken))
        {
            callback(false);
            yield break;
        }

        Log("Refreshing Twitch access token...");

        WWWForm form = new WWWForm();

        form.AddField("client_id", clientId);
        form.AddField("refresh_token", RefreshToken);
        form.AddField(
            "grant_type",
            "refresh_token"
        );

        using (UnityWebRequest request =
               UnityWebRequest.Post(TokenEndpoint, form))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Log(
                    "Twitch refresh failed: " +
                    request.downloadHandler.text
                );

                callback(false);
                yield break;
            }

            TokenResponse token =
                JsonUtility.FromJson<TokenResponse>(
                    request.downloadHandler.text
                );

            if (token == null ||
                string.IsNullOrWhiteSpace(
                    token.access_token))
            {
                callback(false);
                yield break;
            }

            AccessToken = token.access_token;

            if (!string.IsNullOrWhiteSpace(
                token.refresh_token))
            {
                RefreshToken = token.refresh_token;
            }

            SaveToken(
                AccessToken,
                RefreshToken,
                token.expires_in
            );

            Log("Twitch token refreshed.");

            callback(true);
        }
    }

    private IEnumerator ValidateAndLoadUser()
    {
        if (string.IsNullOrWhiteSpace(AccessToken))
        {
            IsAuthenticated = false;
            yield break;
        }

        using (UnityWebRequest request =
               UnityWebRequest.Get(ValidateEndpoint))
        {
            request.SetRequestHeader(
                "Authorization",
                "OAuth " + AccessToken
            );

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Log(
                    "Twitch token validation failed: " +
                    request.error
                );

                IsAuthenticated = false;
                yield break;
            }
        }

        using (UnityWebRequest request =
               UnityWebRequest.Get(UsersEndpoint))
        {
            request.SetRequestHeader(
                "Authorization",
                "Bearer " + AccessToken
            );

            request.SetRequestHeader(
                "Client-Id",
                clientId
            );

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Log(
                    "Could not retrieve Twitch user: " +
                    request.error
                );

                IsAuthenticated = false;
                yield break;
            }

            UserResponse response =
                JsonUtility.FromJson<UserResponse>(
                    request.downloadHandler.text
                );

            if (response == null ||
                response.data == null ||
                response.data.Length == 0)
            {
                LogError(
                    "Twitch returned no user information."
                );

                IsAuthenticated = false;
                yield break;
            }

            UserId = response.data[0].id;
            Username = response.data[0].login;

            IsAuthenticated = true;

            Log(
                $"Twitch authenticated as @{Username} " +
                $"(ID: {UserId})"
            );

            OnAuthenticated?.Invoke();
        }
    }

    private StoredToken LoadStoredToken()
    {
        try
        {
            if (!File.Exists(TokenFilePath))
                return null;

            string json =
                File.ReadAllText(TokenFilePath);

            return JsonUtility.FromJson<StoredToken>(
                json
            );
        }
        catch (Exception ex)
        {
            LogError(
                "Could not load Twitch token: " +
                ex.Message
            );

            return null;
        }
    }

    private void SaveToken(
        string accessToken,
        string refreshToken,
        int expiresIn)
    {
        try
        {
            StoredToken token = new StoredToken
            {
                accessToken = accessToken,
                refreshToken = refreshToken,
                expiresAtUtc =
                    DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                    + expiresIn
            };

            string json =
                JsonUtility.ToJson(token, true);

            File.WriteAllText(
                TokenFilePath,
                json
            );
        }
        catch (Exception ex)
        {
            LogError(
                "Could not save Twitch token: " +
                ex.Message
            );
        }
    }

    private bool IsAccessTokenStillValid(
        long expiresAtUtc)
    {
        long now =
            DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // Consider the token expired 60 seconds early.
        return now < expiresAtUtc - 60;
    }

    private void AuthenticationFailed(
        string message)
    {
        IsAuthenticated = false;

        LogError(message);

        OnAuthenticationError?.Invoke(message);
    }

    private void Log(string message)
    {
        if (!enableDebugLogs)
            return;

        Debug.Log(
            "[TwitchOAuthManager] " +
            message
        );
    }

    private void LogError(string message)
    {
        Debug.LogError(
            "[TwitchOAuthManager] " +
            message
        );
    }
}