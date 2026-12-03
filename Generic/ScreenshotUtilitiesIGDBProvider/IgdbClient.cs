using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ScreenshotUtilitiesIGDBProvider
{
    /// <summary>
    /// Twitch rejected the Client ID or Client Secret. FirstReport is true only for the first
    /// rejection of these credentials in this session, so the caller logs it once.
    /// </summary>
    internal sealed class IgdbCredentialsRejectedException(bool firstReport, HttpStatusCode? status)
        : Exception(status == null
            ? "Twitch rejected these IGDB credentials earlier in this session."
            : $"Twitch rejected the IGDB credentials with status {(int)status} ({status}).")
    {
        public bool FirstReport { get; } = firstReport;
    }

    /// <summary>
    /// Sends Apicalypse queries to the IGDB games endpoint with a cached Twitch app access token.
    /// Throws on every failure and never logs.
    /// </summary>
    internal sealed class IgdbClient : IDisposable
    {
        private static readonly Uri GamesUri = new Uri("https://api.igdb.com/v4/games");
        private static readonly TimeSpan MaxTokenLifetime = TimeSpan.FromDays(365);
        private static readonly TimeSpan MinRequestInterval = TimeSpan.FromMilliseconds(250);
        private static readonly TimeSpan TokenExpiryMargin = TimeSpan.FromSeconds(60);
        private const string TokenUrl = "https://id.twitch.tv/oauth2/token";

        private readonly Func<string> _clientId;
        private readonly Func<string> _clientSecret;
        private readonly HttpClient _http;
        private readonly SemaphoreSlim _requestGate = new SemaphoreSlim(1, 1);
        private readonly HashSet<(string, string)> _rejectedKeys = new HashSet<(string, string)>();
        private readonly Stopwatch _sinceLastRequest = new Stopwatch();
        private readonly SemaphoreSlim _tokenLock = new SemaphoreSlim(1, 1);
        private readonly Func<DateTime> _utcNow;
        private string _token;
        private DateTime _tokenExpiry;
        private (string, string) _tokenKey;

        public IgdbClient(Func<string> clientId, Func<string> clientSecret, HttpMessageHandler handler = null, Func<DateTime> utcNow = null)
        {
            _clientId = clientId;
            _clientSecret = clientSecret;
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
            _http = handler == null ? new HttpClient() : new HttpClient(handler);
            _http.Timeout = TimeSpan.FromSeconds(30);
        }

        /// <summary>
        /// Request timeout; set only before the first query (tests shorten it).
        /// </summary>
        internal TimeSpan Timeout
        {
            get => _http.Timeout;
            set => _http.Timeout = value;
        }

        public void Dispose() => _http.Dispose();

        public async Task<List<IgdbGame>> QueryGamesAsync(string apicalypseBody, CancellationToken cancellationToken)
        {
            var clientId = _clientId()?.Trim() ?? string.Empty;
            var clientSecret = _clientSecret()?.Trim() ?? string.Empty;

            var token = await GetTokenAsync(clientId, clientSecret, null, cancellationToken);
            var response = await SendGamesRequestAsync(clientId, token, apicalypseBody, cancellationToken);

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                response.Dispose();
                token = await GetTokenAsync(clientId, clientSecret, token, cancellationToken);
                response = await SendGamesRequestAsync(clientId, token, apicalypseBody, cancellationToken);
            }

            using (response)
            {
                if (!response.IsSuccessStatusCode)
                {
                    throw new HttpRequestException($"IGDB games request failed with status {(int)response.StatusCode} ({response.StatusCode}).");
                }

                var json = await response.Content.ReadAsStringAsync();

                return JsonConvert.DeserializeObject<List<IgdbGame>>(json) ?? throw new HttpRequestException("IGDB games request returned no list.");
            }
        }

        // Single-flight: concurrent callers share one token request, and a renewal after a 401
        // only happens if the cached token is still the rejected one.
        private async Task<string> GetTokenAsync(string clientId, string clientSecret, string rejectedToken, CancellationToken cancellationToken)
        {
            var key = (clientId, clientSecret);

            await _tokenLock.WaitAsync(cancellationToken);
            try
            {
                if (_rejectedKeys.Contains(key))
                {
                    throw new IgdbCredentialsRejectedException(false, null);
                }

                if (_token != null && _token != rejectedToken && _tokenKey == key && _utcNow() < _tokenExpiry)
                {
                    return _token;
                }

                var url = $"{TokenUrl}?client_id={Uri.EscapeDataString(clientId)}&client_secret={Uri.EscapeDataString(clientSecret)}&grant_type=client_credentials";

                using (var request = new HttpRequestMessage(HttpMethod.Post, url))
                using (var response = await _http.SendAsync(request, cancellationToken))
                {
                    var status = response.StatusCode;

                    if (status == HttpStatusCode.BadRequest || status == HttpStatusCode.Unauthorized || status == HttpStatusCode.Forbidden)
                    {
                        _rejectedKeys.Add(key);
                        throw new IgdbCredentialsRejectedException(true, status);
                    }

                    if (!response.IsSuccessStatusCode)
                    {
                        throw new HttpRequestException($"Twitch token request failed with status {(int)status} ({status}).");
                    }

                    var token = JsonConvert.DeserializeObject<IgdbToken>(await response.Content.ReadAsStringAsync());

                    if (string.IsNullOrEmpty(token?.AccessToken))
                    {
                        throw new HttpRequestException("Twitch token response has no access_token.");
                    }

                    _token = token.AccessToken;
                    _tokenKey = key;
                    // No known expiry keeps the token until a 401 renews it; a huge one is capped.
                    _tokenExpiry = token.ExpiresIn > 0
                        ? _utcNow() + TimeSpan.FromSeconds(Math.Min(token.ExpiresIn, MaxTokenLifetime.TotalSeconds)) - TokenExpiryMargin
                        : DateTime.MaxValue;

                    return _token;
                }
            }
            finally
            {
                _tokenLock.Release();
            }
        }

        // One IGDB request at a time, starting at least 250 ms after the previous one.
        private async Task<HttpResponseMessage> SendGamesRequestAsync(string clientId, string token, string body, CancellationToken cancellationToken)
        {
            await _requestGate.WaitAsync(cancellationToken);
            try
            {
                TimeSpan wait;
                while (_sinceLastRequest.IsRunning && (wait = MinRequestInterval - _sinceLastRequest.Elapsed) > TimeSpan.Zero)
                {
                    await Task.Delay(wait, cancellationToken);
                }

                _sinceLastRequest.Restart();

                using (var request = new HttpRequestMessage(HttpMethod.Post, GamesUri))
                {
                    request.Content = new StringContent(body, Encoding.UTF8, "text/plain");
                    request.Headers.Add("Client-ID", clientId);
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                    return await _http.SendAsync(request, cancellationToken);
                }
            }
            finally
            {
                _requestGate.Release();
            }
        }
    }
}
