using System.Text;

namespace Api.Services;

// One CSV record (row) and the line number it starts on (the header is line 1)
public sealed record CsvRecord(int LineNumber, List<string> Fields);

// Minimal CSV reading and writing (RFC 4180): commas, quoted values, "" inside quotes,
// and line breaks inside quoted values
public static class CsvFile
{
    private static readonly char[] CharactersNeedingQuotes = [',', '"', '\r', '\n'];

    public static string WriteLine(IEnumerable<string?> fields) => string.Join(',', fields.Select(Escape));

    public static List<CsvRecord> Parse(string text)
    {
        var records = new List<CsvRecord>();
        var position = 0;
        var line = 1;

        while (position < text.Length)
        {
            var startLine = line;
            var fields = ReadRecord(text, ref position, ref line);

            // Skip blank lines
            if (fields.Count > 1 || fields[0].Length > 0)
            {
                records.Add(new CsvRecord(startLine, fields));
            }
        }

        return records;
    }

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.IndexOfAny(CharactersNeedingQuotes) >= 0
            ? $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\""
            : value;
    }

    private static List<string> ReadRecord(string text, ref int position, ref int line)
    {
        var fields = new List<string>();

        while (true)
        {
            fields.Add(ReadField(text, ref position, ref line));
            if (position >= text.Length)
            {
                return fields;
            }

            var separator = text[position++];
            if (separator == ',')
            {
                continue;
            }

            // End of the record: \n, \r\n or \r
            if (separator == '\r' && position < text.Length && text[position] == '\n')
            {
                position++;
            }

            line++;
            return fields;
        }
    }

    private static string ReadField(string text, ref int position, ref int line)
    {
        if (position < text.Length && text[position] == '"')
        {
            var quoted = ReadQuotedField(text, ref position, ref line);
            SkipToSeparator(text, ref position);   // ignore anything stray after the closing quote
            return quoted;
        }

        var start = position;
        SkipToSeparator(text, ref position);
        return text[start..position];
    }

    private static string ReadQuotedField(string text, ref int position, ref int line)
    {
        var value = new StringBuilder();
        position++; // opening quote

        while (true)
        {
            if (position >= text.Length)
            {
                throw new FormatException("A quoted value is not closed.");
            }

            var character = text[position++];
            if (character == '"')
            {
                // "" inside quotes is one quote character
                if (position < text.Length && text[position] == '"')
                {
                    value.Append('"');
                    position++;
                    continue;
                }

                return value.ToString();
            }

            if (character == '\n')
            {
                line++;
            }

            value.Append(character);
        }
    }

    private static void SkipToSeparator(string text, ref int position)
    {
        while (position < text.Length && text[position] is not (',' or '\r' or '\n'))
        {
            position++;
        }
    }
}