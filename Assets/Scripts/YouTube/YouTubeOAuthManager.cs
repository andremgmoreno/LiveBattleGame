using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class YouTubeOAuthManager : MonoBehaviour
{
    private const string AuthorizationEndpoint =
        "https://accounts.google.com/o/oauth2/v2/auth";

    private const string TokenEndpoint =
        "https://oauth2.googleapis.com/token";

    private const string Scope =
        "https://www.googleapis.com/auth/youtube.readonly";

    [Header("Google OAuth")]
    [SerializeField] private string clientId;

    [Header("Optional")]
    [SerializeField] private bool autoLogin = true;

    public bool IsAuthenticated { get; private set; }

    public string AccessToken { get; private set; }

    public event Action OnAuthenticated;
    public event Action<string> OnAuthenticationFailed;

    private string refreshToken;
    private string codeVerifier;

    private HttpListener httpListener;
    private string redirectUri;
    private int redirectPort;

    private const string RefreshTokenKey = "YOUTUBE_REFRESH_TOKEN";
    private readonly object callbackLock = new object();

    private string pendingAuthorizationCode;
    private string pendingAuthorizationError;
    private bool oauthCallbackReceived;

    [Header("Platform")]
    [SerializeField] private bool enableYouTube = true;

    private void Update()
    {
        string authorizationCode = null;
        string authorizationError = null;

        lock (callbackLock)
        {
            if (!oauthCallbackReceived)
                return;

            authorizationCode = pendingAuthorizationCode;
            authorizationError = pendingAuthorizationError;

            pendingAuthorizationCode = null;
            pendingAuthorizationError = null;
            oauthCallbackReceived = false;
        }

        if (!string.IsNullOrEmpty(authorizationError))
        {
            FailAuthentication(
                "Google OAuth error: " +
                authorizationError
            );

            return;
        }

        if (!string.IsNullOrEmpty(authorizationCode))
        {
            StartCoroutine(
                ExchangeAuthorizationCode(
                    authorizationCode
                )
            );
        }
    }
    private void Start()
    {
        if (!enableYouTube)
        {
            UnityEngine.Debug.Log("YouTubeOAuthManager: YouTube disabled for this instance.");
            return;
        }

        refreshToken = PlayerPrefs.GetString(
            RefreshTokenKey,
            string.Empty
        );

        if (autoLogin)
        {
            StartCoroutine(InitializeAuthentication());
        }
    }

    private IEnumerator InitializeAuthentication()
    {
        if (!string.IsNullOrEmpty(refreshToken))
        {
            yield return StartCoroutine(
                RefreshAccessToken()
            );

            yield break;
        }

        BeginOAuthLogin();
    }

    public void BeginOAuthLogin()
    {
        if (string.IsNullOrEmpty(clientId))
        {
            FailAuthentication(
                "YouTube OAuth Client ID is missing."
            );

            return;
        }

        redirectPort = UnityEngine.Random.Range(
            49152,
            65535
        );

        redirectUri =
            $"http://127.0.0.1:{redirectPort}/";

        codeVerifier = GenerateCodeVerifier();

        string codeChallenge =
            GenerateCodeChallenge(codeVerifier);

        StartLocalHttpServer();

        string authorizationUrl =
            AuthorizationEndpoint +
            "?client_id=" +
            Uri.EscapeDataString(clientId) +
            "&redirect_uri=" +
            Uri.EscapeDataString(redirectUri) +
            "&response_type=code" +
            "&scope=" +
            Uri.EscapeDataString(Scope) +
            "&access_type=offline" +
            "&prompt=consent" +
            "&code_challenge=" +
            Uri.EscapeDataString(codeChallenge) +
            "&code_challenge_method=S256";

        UnityEngine.Debug.Log(
            "Opening YouTube authorization..."
        );

        Application.OpenURL(authorizationUrl);
    }

    private void StartLocalHttpServer()
    {
        httpListener = new HttpListener();

        httpListener.Prefixes.Add(
            redirectUri
        );

        try
        {
            httpListener.Start();

            httpListener.BeginGetContext(
                HandleOAuthCallback,
                null
            );
        }
        catch (Exception ex)
        {
            FailAuthentication(
                "Could not start OAuth callback server: " +
                ex.Message
            );
        }
    }

    private void HandleOAuthCallback(
    IAsyncResult result)
    {
        try
        {
            HttpListenerContext context =
                httpListener.EndGetContext(result);

            string code =
                context.Request.QueryString["code"];

            string error =
                context.Request.QueryString["error"];

            string responseHtml;

            if (!string.IsNullOrEmpty(error))
            {
                responseHtml =
                    "<html><body>" +
                    "<h2>YouTube authorization failed.</h2>" +
                    "<p>You can close this window.</p>" +
                    "</body></html>";

                SendBrowserResponse(
                    context,
                    responseHtml
                );

                lock (callbackLock)
                {
                    pendingAuthorizationError = error;
                    oauthCallbackReceived = true;
                }

                return;
            }

            responseHtml =
                "<html><body>" +
                "<h2>YouTube connected.</h2>" +
                "<p>You can close this window and return to Unity.</p>" +
                "</body></html>";

            SendBrowserResponse(
                context,
                responseHtml
            );

            if (!string.IsNullOrEmpty(code))
            {
                lock (callbackLock)
                {
                    pendingAuthorizationCode = code;
                    oauthCallbackReceived = true;
                }
            }
        }
        catch (Exception ex)
        {
            lock (callbackLock)
            {
                pendingAuthorizationError =
                    "OAuth callback error: " +
                    ex.Message;

                oauthCallbackReceived = true;
            }
        }
        finally
        {
            StopHttpServer();
        }
    }

    private IEnumerator ExchangeAuthorizationCode(
        string authorizationCode)
    {
        WWWForm form = new WWWForm();

        form.AddField(
            "client_id",
            clientId
        );

        form.AddField(
            "code",
            authorizationCode
        );

        form.AddField(
            "code_verifier",
            codeVerifier
        );

        form.AddField(
            "redirect_uri",
            redirectUri
        );

        form.AddField(
            "grant_type",
            "authorization_code"
        );

        using (UnityWebRequest request =
            UnityWebRequest.Post(
                TokenEndpoint,
                form
            ))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                FailAuthentication(
                    "OAuth token exchange failed: " +
                    request.error +
                    "\n" +
                    request.downloadHandler.text
                );

                yield break;
            }

            OAuthTokenResponse response =
                JsonUtility.FromJson<OAuthTokenResponse>(
                    request.downloadHandler.text
                );

            AccessToken =
                response.access_token;

            refreshToken =
                response.refresh_token;

            if (!string.IsNullOrEmpty(refreshToken))
            {
                PlayerPrefs.SetString(
                    RefreshTokenKey,
                    refreshToken
                );

                PlayerPrefs.Save();
            }

            IsAuthenticated = true;

            UnityEngine.Debug.Log(
                "YouTube OAuth authenticated."
            );

            OnAuthenticated?.Invoke();
        }
    }

    private IEnumerator RefreshAccessToken()
    {
        WWWForm form = new WWWForm();

        form.AddField(
            "client_id",
            clientId
        );

        form.AddField(
            "refresh_token",
            refreshToken
        );

        form.AddField(
            "grant_type",
            "refresh_token"
        );

        using (UnityWebRequest request =
            UnityWebRequest.Post(
                TokenEndpoint,
                form
            ))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                PlayerPrefs.DeleteKey(
                    RefreshTokenKey
                );

                IsAuthenticated = false;

                FailAuthentication(
                    "Could not refresh YouTube token: " +
                    request.error
                );

                yield break;
            }

            OAuthTokenResponse response =
                JsonUtility.FromJson<OAuthTokenResponse>(
                    request.downloadHandler.text
                );

            AccessToken =
                response.access_token;

            IsAuthenticated = true;

            UnityEngine.Debug.Log(
                "YouTube OAuth token refreshed."
            );

            OnAuthenticated?.Invoke();
        }
    }

    public void Logout()
    {
        StopHttpServer();

        PlayerPrefs.DeleteKey(
            RefreshTokenKey
        );

        PlayerPrefs.Save();

        AccessToken = null;
        refreshToken = null;
        IsAuthenticated = false;
    }

    private void FailAuthentication(
        string message)
    {
        UnityEngine.Debug.LogError(
            message
        );

        IsAuthenticated = false;

        OnAuthenticationFailed?.Invoke(
            message
        );
    }

    private void SendBrowserResponse(
        HttpListenerContext context,
        string html)
    {
        byte[] bytes =
            Encoding.UTF8.GetBytes(html);

        context.Response.ContentType =
            "text/html";

        context.Response.ContentLength64 =
            bytes.Length;

        context.Response.OutputStream.Write(
            bytes,
            0,
            bytes.Length
        );

        context.Response.OutputStream.Close();
    }

    private void StopHttpServer()
    {
        try
        {
            if (httpListener != null)
            {
                if (httpListener.IsListening)
                    httpListener.Stop();

                httpListener.Close();
                httpListener = null;
            }
        }
        catch
        {
        }
    }

    private string GenerateCodeVerifier()
    {
        byte[] bytes = new byte[32];

        using (RandomNumberGenerator rng =
            RandomNumberGenerator.Create())
        {
            rng.GetBytes(bytes);
        }

        return Base64UrlEncode(bytes);
    }

    private string GenerateCodeChallenge(
        string verifier)
    {
        byte[] bytes =
            Encoding.ASCII.GetBytes(
                verifier
            );

        using (SHA256 sha =
            SHA256.Create())
        {
            return Base64UrlEncode(
                sha.ComputeHash(bytes)
            );
        }
    }

    private string Base64UrlEncode(
        byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .Replace("+", "-")
            .Replace("/", "_")
            .Replace("=", "");
    }

    private void OnDestroy()
    {
        StopHttpServer();
    }

    [Serializable]
    private class OAuthTokenResponse
    {
        public string access_token;
        public string refresh_token;
        public int expires_in;
        public string token_type;
        public string scope;
    }
}