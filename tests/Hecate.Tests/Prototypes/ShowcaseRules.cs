// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Hecate.Tests.Prototypes;

/// <summary>What every showcase in <c>src/prototype</c> must follow, checked from its files.</summary>
internal static partial class ShowcaseRules {
  private const string PREFIX = "Prototype.";

  /// <summary>
  ///   End of the name of a tool that prepares files while its showcase is built. It has no page and no tests of its own,
  ///   because the ones of the showcase have it too.
  /// </summary>
  private const string TOOL = ".Builder";

  /// <summary>What the showcases share: their font, and the screen that they load behind.</summary>
  private readonly static string[] _shared = ["Fonts", "Loading"];

  private readonly static string[] _gameTerms =
    ["furniture", "inventory", "room", "social", "mobília", "inventário", "sala"];

  /// <summary>What <c>Hecate.Hosting</c> creates for a showcase.</summary>
  private readonly static string[] _hosted = ["SdlWindow", "GpuDevice", "SceneRenderer", "AudioOutput"];

  private readonly static string[] _textFiles =
    ["*.cs", "*.csproj", "*.md", "*.props", "*.py", "*.sh", "*.targets", "*.txt"];

  /// <summary>Returns one sentence per broken rule, or nothing when every showcase follows them.</summary>
  public static IReadOnlyList<string> Check(string root) {
    var problems = new List<string>();
    var solution = File.ReadAllText(Path.Combine(root, "Hecate.slnx"));
    foreach (var directory in Directory.GetDirectories(Path.Combine(root, "src", "prototype"))
               .Order(StringComparer.Ordinal)) {
      var name = Path.GetFileName(directory);
      if (_shared.Contains(name, StringComparer.Ordinal) ||
          !HasSource(directory)) { continue; }

      if (!name.StartsWith(PREFIX, StringComparison.Ordinal)) {
        problems.Add($"src/prototype/{name} is not named Prototype.<Feature>.");
        continue;
      }

      if (name.EndsWith(TOOL, StringComparison.Ordinal)) { CheckTool(root, name, solution, problems); }
      else { CheckShowcase(root, name, solution, problems); }
    }

    return problems;
  }

  private static void CheckShowcase(string root, string name, string solution, List<string> problems) {
    var feature = name[PREFIX.Length..];
    var source = Path.Combine(root, "src", "prototype", name);
    var tests = Path.Combine(root, "tests", $"{name}.Tests");
    var wiki = Path.Combine(root, "wiki", "prototypes", feature.ToLowerInvariant());
    var page = Path.Combine(wiki, "Home.md");

    var references = ReadReferences(source);
    var tool = name + TOOL;
    foreach (var (other, isCode) in references.Where(reference => !IsModule(reference.Name)))
      if (!string.Equals(other, tool, StringComparison.Ordinal)) {
        problems.Add($"{name} references {other}, which is not a module.");
      }
      else if (isCode) { problems.Add($"{name} uses the code of {other}, which should only run in the build."); }

    if (File.Exists(page)) {
      var listed = ReadModules(page);
      var used = references.Where(reference => IsModule(reference.Name))
        .Select(reference => reference.Name["Hecate.".Length..]).ToArray();
      foreach (var module in used.Except(listed, StringComparer.Ordinal))
        problems.Add($"{name} references {module}, which its page does not list.");

      foreach (var module in listed.Except(used, StringComparer.Ordinal))
        problems.Add($"The page of {name} lists {module}, which it does not reference.");
    }
    else { problems.Add($"{name} has no page at wiki/prototypes/{feature.ToLowerInvariant()}/Home.md."); }

    if (File.Exists(Path.Combine(tests, $"{name}.Tests.csproj"))) {
      string[] own = [name, tool];
      foreach (var (other, _) in ReadReferences(tests).Where(reference
                 => !IsModule(reference.Name) && !own.Contains(reference.Name, StringComparer.Ordinal)))
        problems.Add($"{name}.Tests references {other}, which is another prototype.");
    }
    else { problems.Add($"{name} has no tests at tests/{name}.Tests."); }

    CheckSolution(solution, problems, $"src/prototype/{name}/{name}.csproj", $"tests/{name}.Tests/{name}.Tests.csproj");
    CheckTerms(root, problems, source, tests, wiki);
    CheckHost(root, problems, source);
  }

  /// <summary>A showcase that creates its own window would be one more loop to keep.</summary>
  private static void CheckHost(string root, List<string> problems, string source) {
    foreach (var file in ListTextFiles(source).Where(file => file.EndsWith(".cs", StringComparison.Ordinal))) {
      var text = File.ReadAllText(file);
      foreach (var type in _hosted.Where(type => text.Contains(type, StringComparison.Ordinal)))
        problems.Add(
          $"{Path.GetRelativePath(root, file).Replace('\\', '/')} uses {type}, which Hecate.Hosting does for it.");
    }
  }

  /// <summary>A tool can only use modules, so nothing goes around in circles.</summary>
  private static void CheckTool(string root, string name, string solution, List<string> problems) {
    var source = Path.Combine(root, "src", "prototype", name);
    var showcase = name[..^TOOL.Length];
    if (!File.Exists(Path.Combine(root, "src", "prototype", showcase, $"{showcase}.csproj"))) {
      problems.Add($"{name} is the tool of {showcase}, which does not exist.");
    }

    foreach (var (other, _) in ReadReferences(source).Where(reference => !IsModule(reference.Name)))
      problems.Add($"{name} references {other}, which is not a module.");

    CheckSolution(solution, problems, $"src/prototype/{name}/{name}.csproj");
    CheckTerms(root, problems, source);
  }

  private static void CheckSolution(string solution, List<string> problems, params string[] projects)
    => problems.AddRange(projects.Where(project => !solution.Contains($"\"{project}\"", StringComparison.Ordinal))
      .Select(project => $"{project} is not in Hecate.slnx."));

  private static void CheckTerms(string root, List<string> problems, params string[] directories) {
    foreach (var file in directories.Where(Directory.Exists).SelectMany(ListTextFiles)) {
      var text = File.ReadAllText(file);
      foreach (var term in _gameTerms.Where(term => text.Contains(term, StringComparison.OrdinalIgnoreCase)))
        problems.Add(
          $"{Path.GetRelativePath(root, file).Replace('\\', '/')} mentions \"{term}\", which belongs to a game.");
    }
  }

  private static bool IsModule(string reference)
    => reference.StartsWith("Hecate.", StringComparison.Ordinal);

  /// <summary>Returns what the project in a directory references, and whether it uses the code of each one.</summary>
  private static (string Name, bool IsCode)[] ReadReferences(string directory)
    => [
      .. new[] { "*.csproj", "*.targets", "*.props" }.SelectMany(pattern => Directory.GetFiles(directory, pattern))
        .SelectMany(file => XDocument.Load(file).Descendants("ProjectReference"))
        .Select(element => (Path.GetFileNameWithoutExtension(element.Attribute("Include")!.Value.Replace('\\', '/')),
          element.Attribute("ReferenceOutputAssembly")?.Value is not "false"))
    ];

  /// <summary>The modules are the links in the first column of the table under the <c>## Modules</c> heading.</summary>
  private static string[] ReadModules(string page) {
    var lines = File.ReadAllLines(page).SkipWhile(line => !string.Equals(line, "## Modules", StringComparison.Ordinal))
      .Skip(1);
    return [
      .. lines.TakeWhile(line => !line.StartsWith("## ", StringComparison.Ordinal))
        .Select(line => ModuleCell().Match(line)).Where(match => match.Success)
        .Select(match => match.Groups["module"].Value)
    ];
  }

  /// <summary>Git leaves the output of the build behind when it removes a prototype.</summary>
  private static bool HasSource(string directory)
    => Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories).Any(file => IsSource(directory, file));

  private static IEnumerable<string> ListTextFiles(string directory)
    => _textFiles.SelectMany(pattern => Directory.EnumerateFiles(directory, pattern, SearchOption.AllDirectories))
      .Where(file => IsSource(directory, file));

  private static bool IsSource(string directory, string file)
    => !Path.GetRelativePath(directory, file).Replace('\\', '/').Split('/').Any(part => part is "bin" or "obj");

  [GeneratedRegex(@"^\|\s*\[(?<module>\w+)\]\(", RegexOptions.ExplicitCapture | RegexOptions.NonBacktracking)]
  private static partial Regex ModuleCell();
}
