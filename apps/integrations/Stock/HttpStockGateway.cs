using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Polly.Timeout;
using Ridgeline.Application.Ports;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Integrations.Stock;

/// <summary>Retries and timeouts live in the HttpClient pipeline. A failure here means they are exhausted.</summary>
public sealed class HttpStockGateway(HttpClient client, StockApiOptions options, ILogger<HttpStockGateway> logger) : IStockGateway
{
    public async Task<IReadOnlyDictionary<PartNumber, StockReading>> ReadAsync(
        IReadOnlyCollection<PartNumber> partNumbers, CancellationToken cancellationToken)
    {
        Dictionary<PartNumber, StockReading> readings = [];
        foreach (PartNumber[] chunk in partNumbers.Chunk(options.MaxPartsPerRequest))
        {
            StockResponse? response = await RequestAsync(chunk, cancellationToken);
            foreach (PartNumber part in chunk)
            {
                readings[part] = response is null ? StockReading.Unavailable : Find(response, part);
            }
        }

        return readings;
    }

    private static StockReading Find(StockResponse response, PartNumber part)
    {
        StockItem? item = response.Items.FirstOrDefault(candidate => candidate.PartNumber == part.Value);
        return item is null ? StockReading.NotFound : StockReading.Found(item.Warehouses.Values.Sum(), item.AsOf);
    }

    private async Task<StockResponse?> RequestAsync(PartNumber[] parts, CancellationToken cancellationToken)
    {
        string query = string.Join(',', parts.Select(part => Uri.EscapeDataString(part.Value)));
        try
        {
            return await client.GetFromJsonAsync<StockResponse>(
                $"v1/stock?part_numbers={query}", IntegrationJson.Options, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TimeoutRejectedException or JsonException)
        {
            logger.LogWarning(exception, "Stock API unavailable after retries for {PartCount} parts", parts.Length);
            return null;
        }
    }
}
