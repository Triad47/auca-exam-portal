using System.Globalization;
using System.Text;
using AucaExamPortal.Domain.QuestionBank;

namespace AucaExamPortal.Application.QuestionBank;

public sealed record QuestionImportOutcome(int Imported, IReadOnlyList<string> Problems);

// Reads questions from a spreadsheet saved as CSV, one question per row. Lists inside a cell (options, accepted
// answers, rubric criteria) are separated by |, which spreadsheets leave alone. Rows whose type starts with # are
// notes or examples and are skipped.
public static class QuestionImport
{
    public const int MaxQuestions = 500;
    public const int MaxFileBytes = 1024 * 1024;

    private static readonly string[] Columns =
    [
        "Type", "Question", "Topic", "Difficulty", "Marks", "Options", "Correct", "Accepted answers",
        "Numeric answer", "Tolerance", "Marking guidance", "Rubric",
    ];

    private static readonly Dictionary<string, QuestionType> TypeNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Multiple choice"] = QuestionType.MultipleChoice, ["MultipleChoice"] = QuestionType.MultipleChoice,
        ["Multiple response"] = QuestionType.MultipleResponse, ["MultipleResponse"] = QuestionType.MultipleResponse,
        ["True or false"] = QuestionType.TrueFalse, ["TrueFalse"] = QuestionType.TrueFalse, ["True false"] = QuestionType.TrueFalse,
        ["Fill in the blank"] = QuestionType.FillInTheBlank, ["FillInTheBlank"] = QuestionType.FillInTheBlank,
        ["Numeric"] = QuestionType.Numeric,
        ["Short answer"] = QuestionType.ShortAnswer, ["ShortAnswer"] = QuestionType.ShortAnswer,
        ["Essay"] = QuestionType.Essay,
    };

    public static string Template()
    {
        string[][] rows =
        [
            [.. Columns],
            ["# How to use this file: one question per row. Rows starting with # are ignored, so the examples below do nothing until you remove the #. Save as CSV UTF-8."],
            ["# Type is one of: Multiple choice, Multiple response, True or false, Fill in the blank, Numeric, Short answer, Essay. Difficulty is Easy, Medium or Hard."],
            ["# Separate several options, answers or rubric criteria with |. Correct is the option number (1 is the first option), several numbers with |, or True or False."],
            ["# Multiple choice", "Which SQL keyword removes duplicate rows from a result?", "SQL", "Easy", "2", "DISTINCT | UNIQUE | GROUP BY | ORDER BY", "1"],
            ["# Multiple response", "Which of these are relational database products?", "Databases", "Medium", "3", "SQL Server | PostgreSQL | Excel | Word", "1 | 2"],
            ["# True or false", "A primary key can contain NULL values.", "Keys", "Easy", "1", "", "False"],
            ["# Fill in the blank", "The SQL command that adds rows to a table is ____.", "SQL", "Easy", "1", "", "", "INSERT | INSERT INTO"],
            ["# Numeric", "A table has 120 rows and 15% are deleted. How many rows remain?", "Arithmetic", "Medium", "2", "", "", "", "102", "0"],
            ["# Short answer", "Name the normal form that removes repeating groups.", "Normalisation", "Medium", "2", "", "", "First normal form | 1NF"],
            ["# Essay", "Explain why normalisation reduces update anomalies. Give an example.", "Normalisation", "Hard", "10", "", "", "", "", "",
                "Look for the three anomaly types and a worked example.",
                "Names insert, update and delete anomalies = 4 | Gives a correct example = 3 | Links anomalies to redundancy = 3"],
        ];
        var csv = new StringBuilder();
        foreach (var row in rows)
        {
            csv.AppendJoin(',', row.Select(Quote)).Append("\r\n");
        }

        return csv.ToString();
    }

    public static (IReadOnlyList<(int Row, SaveQuestionRequest Question)> Questions, IReadOnlyList<string> Problems) Parse(int courseId, string text)
    {
        var problems = new List<string>();
        var questions = new List<(int, SaveQuestionRequest)>();
        var records = ReadRecords(text.TrimStart('﻿'), out var parseProblem);
        if (parseProblem is not null) { return (questions, [parseProblem]); }
        if (records.Count == 0) { return (questions, ["The file is empty. Download the template, add your questions and upload it again."]); }

        var header = records[0].Fields.Select(f => f.Trim()).ToList();
        var index = Columns.ToDictionary(c => c, c => header.FindIndex(h => string.Equals(h, c, StringComparison.OrdinalIgnoreCase)));
        var missing = index.Where(c => c.Value < 0 && c.Key is "Type" or "Question" or "Topic" or "Difficulty" or "Marks").Select(c => c.Key).ToList();
        if (missing.Count > 0)
        {
            return (questions, [$"The first row must be the heading row from the template. Missing: {string.Join(", ", missing)}."]);
        }

        foreach (var record in records.Skip(1))
        {
            string Cell(string column) => index[column] is var i && i >= 0 && i < record.Fields.Count ? record.Fields[i].Trim() : string.Empty;
            var typeText = Cell("Type");
            if (record.Fields.All(string.IsNullOrWhiteSpace) || typeText.StartsWith('#')) { continue; }
            if (questions.Count >= MaxQuestions)
            {
                problems.Add($"Import at most {MaxQuestions} questions at a time. Split the file and upload the rest separately.");
                break;
            }

            var row = record.Line;
            if (!TypeNames.TryGetValue(typeText, out var type))
            {
                problems.Add($"Row {row}: the type \"{typeText}\" is not one of Multiple choice, Multiple response, True or false, Fill in the blank, Numeric, Short answer or Essay.");
                continue;
            }

            if (!Enum.TryParse<QuestionDifficulty>(Cell("Difficulty"), ignoreCase: true, out var difficulty) || !Enum.IsDefined(difficulty))
            {
                problems.Add($"Row {row}: the difficulty must be Easy, Medium or Hard.");
                continue;
            }

            if (Number(Cell("Marks")) is not { } marks)
            {
                problems.Add($"Row {row}: enter the marks as a number, for example 2 or 1.5.");
                continue;
            }

            var rowProblem = (string?)null;
            var options = new List<QuestionOptionRequest>();
            if (type is QuestionType.MultipleChoice or QuestionType.MultipleResponse)
            {
                var texts = List(Cell("Options"));
                var correct = new HashSet<int>();
                foreach (var part in List(Cell("Correct").Replace(',', '|')))
                {
                    if (int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) && number >= 1 && number <= texts.Count) { correct.Add(number); }
                    else { rowProblem = $"Row {row}: Correct must be option numbers from 1 to {texts.Count}, for example 2 or 1 | 3."; }
                }

                options = texts.Select((t, i) => new QuestionOptionRequest(t, correct.Contains(i + 1))).ToList();
            }

            bool? trueFalse = null;
            if (type == QuestionType.TrueFalse)
            {
                trueFalse = Cell("Correct").ToUpperInvariant() switch { "TRUE" or "T" or "VRAI" => true, "FALSE" or "F" or "FAUX" => false, _ => null };
                if (trueFalse is null) { rowProblem = $"Row {row}: Correct must be True or False."; }
            }

            decimal? numericAnswer = null, tolerance = null;
            if (type == QuestionType.Numeric)
            {
                numericAnswer = Number(Cell("Numeric answer"));
                tolerance = string.IsNullOrEmpty(Cell("Tolerance")) ? 0 : Number(Cell("Tolerance"));
                if (numericAnswer is null || tolerance is null) { rowProblem = $"Row {row}: enter the numeric answer and the tolerance as numbers, for example 102 and 0."; }
            }

            var rubric = new List<RubricCriterionRequest>();
            if (type == QuestionType.Essay)
            {
                foreach (var part in List(Cell("Rubric")))
                {
                    var split = part.LastIndexOf('=');
                    if (split > 0 && Number(part[(split + 1)..]) is { } criterionMarks) { rubric.Add(new(part[..split].Trim(), criterionMarks)); }
                    else { rowProblem = $"Row {row}: write each rubric criterion as description = marks, for example Gives an example = 3."; }
                }
            }

            if (rowProblem is not null)
            {
                problems.Add(rowProblem);
                continue;
            }

            var accepted = type is QuestionType.FillInTheBlank or QuestionType.ShortAnswer ? List(Cell("Accepted answers")) : [];
            var guidance = string.IsNullOrWhiteSpace(Cell("Marking guidance")) ? null : Cell("Marking guidance");
            questions.Add((row, new SaveQuestionRequest(courseId, Cell("Question"), type, Cell("Topic"), difficulty, marks,
                options, accepted, numericAnswer, tolerance, trueFalse, guidance, rubric)));
        }

        return (questions, problems);
    }

    // Spreadsheets in French save 1,5 and separate cells with ;, so both are accepted.
    private static decimal? Number(string text)
    {
        var normalized = text.Trim().Contains('.') ? text.Trim() : text.Trim().Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    private static List<string> List(string cell) =>
        cell.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    private static string Quote(string field) =>
        field.IndexOfAny([',', '"', '\n', '\r', ';']) >= 0 ? $"\"{field.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : field;

    private sealed record CsvRecord(int Line, List<string> Fields);

    // Standard CSV: fields in double quotes may hold commas, line breaks and doubled quotes.
    private static List<CsvRecord> ReadRecords(string text, out string? problem)
    {
        problem = null;
        var firstLine = text.Split('\n', 2)[0];
        var separator = firstLine.Count(c => c == ';') > firstLine.Count(c => c == ',') ? ';' : ',';
        var records = new List<CsvRecord>();
        var fields = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        var line = 1;
        var recordStart = 1;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                else if (c == '"') { quoted = false; }
                else
                {
                    if (c == '\n') { line++; }
                    field.Append(c);
                }
            }
            else if (c == '"' && field.Length == 0) { quoted = true; }
            else if (c == separator) { fields.Add(field.ToString()); field.Clear(); }
            else if (c is '\n' or '\r')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') { i++; }
                fields.Add(field.ToString());
                field.Clear();
                records.Add(new CsvRecord(recordStart, fields));
                fields = [];
                line++;
                recordStart = line;
            }
            else { field.Append(c); }
        }

        if (quoted)
        {
            problem = $"Row {recordStart}: a cell starts with \" but never ends. Check the quotation marks in that row.";
            return records;
        }

        if (field.Length > 0 || fields.Count > 0)
        {
            fields.Add(field.ToString());
            records.Add(new CsvRecord(recordStart, fields));
        }

        return records;
    }
}
