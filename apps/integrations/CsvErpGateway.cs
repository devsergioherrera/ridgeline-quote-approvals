using System.Globalization;
using System.Text.Json;
using Microsoft.VisualBasic.FileIO;
using Ridgeline.Application.Ports;
using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Users;

namespace Ridgeline.Integrations;

/// <summary>Reads the nightly SAP export as CSV files. To use another ERP, write another <see cref="IErpGateway"/>.</summary>
public sealed class CsvErpGateway(ErpOptions options) : IErpGateway
{
    public async Task<ErpSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken)
    {
        await using FileStream stream = File.OpenRead(PathOf("export_metadata.json"));
        ExportMetadata metadata = await JsonSerializer.DeserializeAsync<ExportMetadata>(stream, IntegrationJson.Options, cancellationToken)
            ?? throw new InvalidDataException("export_metadata.json is empty.");

        return new ErpSnapshot(
            metadata.ExportedAt,
            CsvTable.Read(PathOf("customers.csv"), row => new Customer(
                new CustomerId(row["customer_id"]), row["name"], ParseRegion(row["region"]), row["pricing_tier"])),
            CsvTable.Read(PathOf("products.csv"), row => new Product(
                new PartNumber(row["part_number"]), row["description"], row["unit"], ParseDecimal(row["list_price"]),
                row["status"] == "active", row["replaced_by"] is { Length: > 0 } part ? new PartNumber(part) : null)),
            CsvTable.Read(PathOf("contract_prices.csv"), row => new ContractPrice(
                new CustomerId(row["customer_id"]), new PartNumber(row["part_number"]), ParseDecimal(row["contract_price"]),
                ParseDate(row["valid_from"]), ParseDate(row["valid_to"]))),
            CsvTable.Read(PathOf("approvers.csv"), row => new User(
                new UserId(row["approver_id"]), row["name"], ParseRole(row["role"]), ParseRegion(row["region"]),
                row["backup_approver_id"] is { Length: > 0 } backup ? new UserId(backup) : null,
                ParseOptionalDate(row["out_of_office_from"]), ParseOptionalDate(row["out_of_office_to"]))));
    }

    private string PathOf(string file) => Path.Combine(options.ExportDirectory, file);

    private static Region ParseRegion(string value) => value switch
    {
        "West" => Region.West,
        "Central" => Region.Central,
        "East" => Region.East,
        "ALL" => Region.All,
        _ => throw new InvalidDataException($"Unknown region '{value}'."),
    };

    private static UserRole ParseRole(string value) => value switch
    {
        "quote_specialist" => UserRole.QuoteSpecialist,
        "regional_manager" => UserRole.RegionalManager,
        "sales_operations_director" => UserRole.SalesOperationsDirector,
        "vp_sales" => UserRole.VpSales,
        _ => throw new InvalidDataException($"Unknown role '{value}'."),
    };

    private static decimal ParseDecimal(string value) => decimal.Parse(value, NumberStyles.Number, CultureInfo.InvariantCulture);

    private static DateOnly ParseDate(string value) => DateOnly.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static DateOnly? ParseOptionalDate(string value) => value.Length == 0 ? null : ParseDate(value);
}

public static class CsvTable
{
    /// <summary>Reads rows by column name. Handles quoted values that contain commas.</summary>
    public static IReadOnlyList<T> Read<T>(string path, Func<IReadOnlyDictionary<string, string>, T> map)
    {
        using TextFieldParser parser = new(path) { TextFieldType = FieldType.Delimited, HasFieldsEnclosedInQuotes = true };
        parser.SetDelimiters(",");
        string[] headers = parser.ReadFields() ?? throw new InvalidDataException($"{path} is empty.");

        List<T> rows = [];
        while (parser.ReadFields() is string[] fields)
        {
            if (fields.Length != headers.Length)
            {
                throw new InvalidDataException($"{path}, row {rows.Count + 2}: expected {headers.Length} columns, found {fields.Length}.");
            }

            rows.Add(map(headers.Zip(fields).ToDictionary(pair => pair.First, pair => pair.Second)));
        }

        return rows;
    }
}

public sealed record ExportMetadata(DateTimeOffset ExportedAt);

public sealed class ErpOptions
{
    public required string ExportDirectory { get; init; }
}
