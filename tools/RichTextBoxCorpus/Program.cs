using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Coldwire.Rtf2Html;

namespace RichTextBoxCorpus;

internal static class Program
{
    /// <summary>
    /// Usage : RichTextBoxCorpus [--out dossier] [--filter texte] [--runs n] [--stress]
    /// --stress ajoute un document de 6 Mio, au-delà de la limite de jetons actuelle.
    /// Code de sortie 1 si au moins un texte est perdu ou altéré.
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        string? outDir = null, filter = null;
        var stress = false;
        var runs = 20;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--out": outDir = args[++i]; break;
                case "--filter": filter = args[++i]; break;
                case "--runs": runs = int.Parse(args[++i]); break;
                case "--stress": stress = true; break;
            }
        }

        Console.OutputEncoding = Encoding.UTF8;
        if (outDir != null) Directory.CreateDirectory(outDir);

        var failures = 0;
        var histogram = new Dictionary<string, int>();
        var casesWithDiagnostics = new HashSet<string>();
        var total = 0;
        var diagnosticsTotal = 0;     // occurrences, regroupements dépliés : comparable avant/après
        var listedTotal = 0;          // diagnostics réellement listés
        var casesWithSignal = new HashSet<string>(); // au moins un Warning ou Error
        var severityCounts = new SortedDictionary<string, int>();
        foreach (var testCase in Cases.All())
        {
            if (filter != null && !testCase.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)) continue;
            if (!stress && testCase.Name.EndsWith("-xxl", StringComparison.Ordinal)) continue;

            total++;
            var rtf = testCase.Source is { } source ? source() : Cases.RenderWithControl(testCase);
            var safeName = Regex.Replace(testCase.Name, @"[^\w\-]", "_");
            if (outDir != null)
            {
                // Écrit avant la conversion : l'entrée fautive reste disponible si elle lève une exception.
                // UTF-8 : le fichier contient exactement la chaîne convertie, caractères littéraux compris.
                File.WriteAllText(Path.Combine(outDir, safeName + ".rtf"), rtf, new UTF8Encoding(false));
            }

            var sw = Stopwatch.StartNew();
            RtfConversionResult result;
            try
            {
                result = RtfConverter.ToHtml(rtf);
            }
            catch (RtfConversionException exception)
            {
                failures++;
                Console.WriteLine($"{"EXCEPTION",-17} {testCase.Name,-28} rtf={rtf.Length,7} {exception.GetType().Name}: {exception.Message}");
                continue;
            }

            sw.Stop();

            var actual = Normalize(HtmlToText(result.Html));
            var expected = Normalize(testCase.Expected) + "\n"; // un \par termine toujours le dernier paragraphe
            var strict = actual == expected;
            var loose = Squash(actual) == Squash(expected);
            var status = strict ? "OK" : loose ? "BLANCS" : "PERTE/ALTERATION";
            if (!loose) failures++;
            diagnosticsTotal += result.Diagnostics.Sum(Occurrences);
            listedTotal += result.Diagnostics.Count;

            Console.WriteLine($"{status,-17} {testCase.Name,-28} rtf={rtf.Length,7} html={result.Html.Length,7} diag={result.Diagnostics.Count,2} {sw.Elapsed.TotalMilliseconds,8:F2} ms");
            if (!strict && !testCase.Name.StartsWith("long", StringComparison.Ordinal))
            {
                Console.WriteLine($"    attendu : {Show(expected)}");
                Console.WriteLine($"    obtenu  : {Show(actual)}");
            }

            // Diagnostics regroupés par message : le bruit se lit d'un coup d'œil.
            foreach (var d in result.Diagnostics)
            {
                histogram[d.Message] = histogram.GetValueOrDefault(d.Message) + Occurrences(d);
                casesWithDiagnostics.Add(testCase.Name);
                var severity = d.Severity.ToString();
                severityCounts[severity] = severityCounts.GetValueOrDefault(severity) + Occurrences(d);
                if (severity is "Warning" or "Error") casesWithSignal.Add(testCase.Name);
            }

            foreach (var group in result.Diagnostics.GroupBy(d => $"{d.Severity}/{d.Code}/{d.Construction} {d.Message}"))
            {
                Console.WriteLine($"    diag x{group.Sum(Occurrences)} {group.Key}");
            }

            if (outDir != null)
            {
                File.WriteAllText(Path.Combine(outDir, safeName + ".html"), result.Html, new UTF8Encoding(false));
            }

            if (testCase.Name.StartsWith("long", StringComparison.Ordinal)) Measure(rtf, runs);
        }

        Console.WriteLine($"\nDocuments avec au moins un diagnostic : {casesWithDiagnostics.Count} sur {total}");
        Console.WriteLine($"Documents avec au moins un Warning ou Error : {casesWithSignal.Count} sur {total}");
        Console.WriteLine($"Diagnostics listés : {listedTotal} ; occurrences : {diagnosticsTotal} ; par sévérité : {string.Join(", ", severityCounts.Select(pair => $"{pair.Key}={pair.Value}"))}");
        foreach (var (message, count) in histogram.OrderByDescending(pair => pair.Value).Take(15))
        {
            Console.WriteLine($"  {count,6}  {message}");
        }

        Console.WriteLine($"\nPertes ou altérations : {failures} ; diagnostics au total : {diagnosticsTotal}");
        return failures == 0 ? 0 : 1;
    }

    private static void Measure(string rtf, int runs)
    {
        RtfConverter.ToHtml(rtf); // échauffement
        var times = new List<double>();
        for (var i = 0; i < runs; i++)
        {
            var sw = Stopwatch.StartNew();
            RtfConverter.ToHtml(rtf);
            times.Add(sw.Elapsed.TotalMilliseconds);
        }

        times.Sort();
        Console.WriteLine($"    perf : {rtf.Length / 1024} Kio de RTF, {runs} passes, médiane {times[times.Count / 2]:F1} ms, min {times[0]:F1} ms, max {times[^1]:F1} ms");
    }

    /// <summary>Règle des tests de la bibliothèque (HtmlText.Extract), un paragraphe vide valant une seule ligne.</summary>
    private static string HtmlToText(string html) =>
        WebUtility.HtmlDecode(Regex.Replace(html.Replace("<p><br /></p>", "\n").Replace("<br />", "\n").Replace("</p>", "\n"), "<[^>]*>", string.Empty))
            .Replace('\u00A0', ' ');

    /// <summary>Tabulation en quatre espaces, fins de ligne en \n, un seul saut final.</summary>
    /// <summary>Nombre d'occurrences d'un diagnostic ; 1 pour le paquet publié 0.1.0-preview.1.</summary>
    private static int Occurrences(RtfDiagnostic diagnostic) =>
#if HAS_OCCURRENCES
        diagnostic.Occurrences;
#else
        1;
#endif

    private static string Normalize(string text) =>
        text.Replace('\u00A0', ' ').Replace("\r\n", "\n").Replace('\r', '\n').Replace("\t", "    ");

    private static string Squash(string text) => Regex.Replace(text, @"\s+", string.Empty);

    private static string Show(string text) => "\"" + text.Replace("\n", "⏎").Replace(" ", "·") + "\"";
}
