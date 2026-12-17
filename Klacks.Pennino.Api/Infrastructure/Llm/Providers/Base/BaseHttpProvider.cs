// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.Net;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Klacks.Pennino.Api.Application.Services;
using Klacks.Pennino.Api.Domain.Enums;
using Klacks.Pennino.Api.Domain.Services.Assistant.Providers;

namespace Klacks.Pennino.Api.Infrastructure.Llm.Providers.Base;

/// <summary>
/// Abstract HTTP base class for LLM providers: configuration (base address, bearer key), the JSON POST with its error handling, and
/// the mapping of a failure to a fixed <see cref="LlmFailureKind"/>. The provider's error body is never logged or passed on, only
/// its length and the status code.
/// </summary>
public abstract class BaseHttpProvider : ILLMProvider
{
    private const string BearerScheme = "Bearer";
    private const string UnknownModelId = "unknown";
    private const char PathSeparator = '/';

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    protected readonly HttpClient _httpClient;
    protected readonly ILogger _logger;
    protected string _apiKey = string.Empty;
    protected bool _requiresApiKey = true;
    protected Domain.Models.Assistant.LLMProvider? _providerConfig;

    protected BaseHttpProvider(HttpClient httpClient, ILogger logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public abstract string ProviderId { get; }

    public abstract string ProviderName { get; }

    public bool IsEnabled => _providerConfig!.IsEnabled;

    protected bool IsRequiredApiKeyMissing => _requiresApiKey && string.IsNullOrWhiteSpace(_apiKey);

    /// <summary>
    /// Sets key and base address. The base address always ends with a slash, so a relative endpoint such as
    /// <c>chat/completions</c> keeps a path like <c>/v1</c> of the configured URL.
    /// </summary>
    /// <param name="providerConfig">Key, base URL and switches of the provider</param>
    public virtual void Configure(Domain.Models.Assistant.LLMProvider providerConfig)
    {
        _providerConfig = providerConfig;
        _apiKey = providerConfig.ApiKey ?? string.Empty;
        _requiresApiKey = providerConfig.RequiresApiKey;

        if (!string.IsNullOrEmpty(providerConfig.BaseUrl))
        {
            _httpClient.BaseAddress = new Uri(WithTrailingSlash(providerConfig.BaseUrl));
        }

        ConfigureHttpClient();
    }

    public abstract Task<LLMProviderResponse> ProcessAsync(LLMProviderRequest request, CancellationToken cancellationToken = default);

    internal static string WithTrailingSlash(string url) => url.EndsWith(PathSeparator) ? url : url + PathSeparator;

    protected virtual void ConfigureHttpClient()
    {
        if (!string.IsNullOrEmpty(_apiKey))
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BearerScheme, _apiKey);
        }
    }

    protected async Task<TResponse?> PostJsonAsync<TRequest, TResponse>(
        string endpoint,
        TRequest request,
        string? modelId = null,
        CancellationToken cancellationToken = default)
    {
        var loggedModelId = string.IsNullOrWhiteSpace(modelId) ? UnknownModelId : SafeText.ForLog(modelId);
        var json = JsonSerializer.Serialize(request, SerializerOptions);
        using var content = new StringContent(json, Encoding.UTF8, MediaTypeNames.Application.Json);

        using var response = await _httpClient.PostAsync(endpoint, content, cancellationToken);
        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var isTransient = IsTransientStatusCode(response.StatusCode);
            _logger.LogWarning(
                "{Provider} API error for model {Model}: {StatusCode} ({ResponseLength} chars)",
                ProviderName, loggedModelId, response.StatusCode, responseJson.Length);
            throw new LLMProviderHttpException(
                $"{ProviderName} API error for model {loggedModelId}: {(int)response.StatusCode}",
                response.StatusCode,
                isTransient);
        }

        return JsonSerializer.Deserialize<TResponse>(responseJson, SerializerOptions);
    }

    protected static LLMProviderResponse CreateErrorResponse(LlmFailureKind failure) =>
        new() { Success = false, Failure = failure };

    /// <summary>The fixed failure kind of an HTTP status.</summary>
    /// <param name="statusCode">The status the provider answered</param>
    protected static LlmFailureKind FailureOf(HttpStatusCode statusCode) => statusCode switch
    {
        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.PaymentRequired => LlmFailureKind.Unauthorized,
        HttpStatusCode.NotFound => LlmFailureKind.NotFound,
        HttpStatusCode.TooManyRequests => LlmFailureKind.RateLimited,
        HttpStatusCode.RequestTimeout or HttpStatusCode.GatewayTimeout => LlmFailureKind.Timeout,
        _ => LlmFailureKind.ProviderError,
    };

    private static bool IsTransientStatusCode(HttpStatusCode statusCode) =>
        (int)statusCode >= (int)HttpStatusCode.InternalServerError || statusCode == HttpStatusCode.TooManyRequests;
}
