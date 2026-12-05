using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using NitoAseo.Core.Diagnostics;

namespace NitoAseo.Features.Updates;

public enum UpdateStatus
{
    UpToDate,
    Available,
    /// <summary>El repositorio es privado o no existe para quien pregunta (GitHub responde 404).</summary>
    NotReachable,
    Failed,
}

public sealed record UpdateCheckResult(UpdateStatus Status, AppVersion? Latest = null, string? PageUrl = null, string? Detail = null);

/// <summary>
/// Pregunta a GitHub Releases si hay una versión más nueva. UNA petición, solo cuando se pide
/// (o al arrancar, como mucho una vez al día, si el ajuste está activado). No descarga nada solo.
/// </summary>
public sealed class UpdateChecker
{
    // Repositorio donde se publican las versiones (GitHub → Releases).
    public const string Owner = "Nito-soft";
    public const string Repository = "Nito-Aseo";

    public static string ReleasesPage => $"https://github.com/{Owner}/{Repository}/releases";

    private static string ApiUrl => $"https://api.github.com/repos/{Owner}/{Repository}/releases?per_page=10";

    public async Task<UpdateCheckResult> CheckAsync(AppVersion current, CancellationToken cancellationToken = default)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd($"Nito-Aseo/{current}");
            http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");

            using var response = await http.GetAsync(ApiUrl, cancellationToken).ConfigureAwait(false);
            if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Unauthorized)
                return new UpdateCheckResult(UpdateStatus.NotReachable, PageUrl: ReleasesPage);
            if (!response.IsSuccessStatusCode)
                return new UpdateCheckResult(UpdateStatus.Failed, Detail: $"GitHub respondió {(int)response.StatusCode}.");

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);

            AppVersion? best = null;
            string? bestUrl = null;
            foreach (var release in doc.RootElement.EnumerateArray())
            {
                if (release.TryGetProperty("draft", out var draft) && draft.ValueKind == JsonValueKind.True)
                    continue;
                if (!release.TryGetProperty("tag_name", out var tag) || !AppVersion.TryParse(tag.GetString(), out var version))
                    continue;

                if (best is null || version.CompareTo(best) > 0)
                {
                    best = version;
                    bestUrl = release.TryGetProperty("html_url", out var url) ? url.GetString() : null;
                }
            }

            if (best is not null && best.CompareTo(current) > 0)
                return new UpdateCheckResult(UpdateStatus.Available, best, bestUrl ?? ReleasesPage);

            return new UpdateCheckResult(UpdateStatus.UpToDate, best);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
        {
            return new UpdateCheckResult(UpdateStatus.Failed, Detail: ex is TaskCanceledException ? "Sin respuesta en 10 s." : ex.Message);
        }
    }
}
