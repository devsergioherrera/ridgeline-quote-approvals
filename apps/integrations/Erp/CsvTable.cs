using Microsoft.VisualBasic.FileIO;

namespace Ridgeline.Integrations.Erp;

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
