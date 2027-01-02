// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Hecate.Tests.Prototypes;

public sealed class ShowcaseRulesTests {
  private const string PROJECT = "src/prototype/Prototype.Lighting/Prototype.Lighting.csproj";
  private const string BUILDER = "src/prototype/Prototype.Lighting.Builder/Prototype.Lighting.Builder.csproj";
  private const string TESTS = "tests/Prototype.Lighting.Tests/Prototype.Lighting.Tests.csproj";
  private const string PAGE = "wiki/prototypes/lighting/Home.md";

  [Fact]
  public void AcceptsAShowcaseThatFollowsEveryRule() {
    using var tree = Create();
    Assert.Empty(ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void LeavesWhatTheShowcasesShareAlone() {
    using var tree = Create();
    tree.Write("src/prototype/Fonts/License.txt", "Free to use.");
    tree.Write("src/prototype/Loading/LogoScreen.cs", "return 0;");
    Assert.Empty(ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void LeavesWhatOnlyTheBuildWroteAlone() {
    using var tree = Create();
    // It stays there when git removes a prototype.
    tree.Write("src/prototype/Prototype.Old/obj/project.assets.json", "{}");
    tree.Write("src/prototype/Prototype.Old/bin/Debug/Prototype.Old.dll", "");
    Assert.Empty(ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesADirectoryThatIsNotAShowcase() {
    using var tree = Create();
    tree.Write("src/prototype/Lamps/Lamp.cs", "return 0;");
    Assert.Equal(["src/prototype/Lamps is not named Prototype.<Feature>."], ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesAReferenceToAnotherPrototype() {
    using var tree = Create();
    tree.Write(PROJECT, ShowcaseTree.Project([
      "../../Hecate.Graphics/Hecate.Graphics.csproj", "../Prototype.Scene/Prototype.Scene.csproj"
    ]));
    Assert.Equal(["Prototype.Lighting references Prototype.Scene, which is not a module."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesTestsThatReferenceAnotherPrototype() {
    using var tree = Create();
    tree.Write(TESTS, ShowcaseTree.Project([
      "../../src/prototype/Prototype.Lighting/Prototype.Lighting.csproj",
      "../../src/prototype/Prototype.Scene/Prototype.Scene.csproj", "../../src/Hecate.Graphics/Hecate.Graphics.csproj"
    ]));
    Assert.Equal(["Prototype.Lighting.Tests references Prototype.Scene, which is another prototype."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void AcceptsAToolThatOnlyItsShowcaseUses() {
    using var tree = CreateWithBuilder();
    Assert.Empty(ShowcaseRules.Check(tree.Root));
  }

  /// <summary>The tool runs during the build, so the code of one never goes with the other.</summary>
  [Theory]
  [InlineData("")]
  [InlineData(" ReferenceOutputAssembly=\"true\"")]
  public void RefusesAShowcaseThatUsesTheCodeOfItsTool(string attribute) {
    using var tree = CreateWithBuilder();
    tree.Write(PROJECT,
      "<Project><ItemGroup><ProjectReference Include=\"../../Hecate.Graphics/Hecate.Graphics.csproj\" />" +
      $"<ProjectReference Include=\"../Prototype.Lighting.Builder/Prototype.Lighting.Builder.csproj\"{attribute} />" +
      "</ItemGroup></Project>");
    Assert.Equal(
      ["Prototype.Lighting uses the code of Prototype.Lighting.Builder, which should only run in the build."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void ReadsTheReferencesOfTheTargetsToo() {
    using var tree = CreateWithBuilder();
    tree.Write("src/prototype/Prototype.Lighting/Pack.targets",
      ShowcaseTree.Project(["../Prototype.Lighting.Builder/Prototype.Lighting.Builder.csproj"]));
    Assert.Equal(
      ["Prototype.Lighting uses the code of Prototype.Lighting.Builder, which should only run in the build."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesTheToolOfAnotherShowcase() {
    using var tree = CreateWithBuilder();
    tree.AddShowcase("Scene", "Graphics");
    tree.Write("src/prototype/Prototype.Scene/Prototype.Scene.csproj", ShowcaseTree.Project([
      "../../Hecate.Graphics/Hecate.Graphics.csproj", "../Prototype.Lighting.Builder/Prototype.Lighting.Builder.csproj"
    ]));
    tree.Write("tests/Prototype.Scene.Tests/Prototype.Scene.Tests.csproj", ShowcaseTree.Project([
      "../../src/prototype/Prototype.Lighting.Builder/Prototype.Lighting.Builder.csproj"
    ]));
    Assert.Equal([
      "Prototype.Scene references Prototype.Lighting.Builder, which is not a module.",
      "Prototype.Scene.Tests references Prototype.Lighting.Builder, which is another prototype."
    ], ShowcaseRules.Check(tree.Root));
  }

  [Theory]
  [InlineData("Prototype.Lighting")]
  [InlineData("Prototype.Scene")]
  public void RefusesAToolThatUsesAPrototype(string other) {
    using var tree = CreateWithBuilder();
    tree.Write(BUILDER, ShowcaseTree.Project([$"../{other}/{other}.csproj"]));
    Assert.Equal([$"Prototype.Lighting.Builder references {other}, which is not a module."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesAToolWithoutItsShowcase() {
    using var tree = Create();
    tree.Write("src/prototype/Prototype.Lamps.Builder/Prototype.Lamps.Builder.csproj", ShowcaseTree.Project([]));
    tree.Write("Hecate.slnx",
      File.ReadAllText(Path.Combine(tree.Root, "Hecate.slnx")) +
      "<Project Path=\"src/prototype/Prototype.Lamps.Builder/Prototype.Lamps.Builder.csproj\" />");
    Assert.Equal(["Prototype.Lamps.Builder is the tool of Prototype.Lamps, which does not exist."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesAToolThatIsNotInTheSolution() {
    using var tree = CreateWithBuilder();
    var solution = Path.Combine(tree.Root, "Hecate.slnx");
    tree.Write("Hecate.slnx",
      File.ReadAllText(solution).Replace($"<Project Path=\"{BUILDER}\" />", "", StringComparison.Ordinal));
    Assert.Equal([$"{BUILDER} is not in Hecate.slnx."], ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesATermOfAGameInATool() {
    using var tree = CreateWithBuilder();
    tree.Write("src/prototype/Prototype.Lighting.Builder/Lamp.cs", "var room = 1;");
    Assert.Equal(["src/prototype/Prototype.Lighting.Builder/Lamp.cs mentions \"room\", which belongs to a game."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesAModuleThatThePageDoesNotList() {
    using var tree = Create();
    tree.Write(PROJECT, ShowcaseTree.Project([
      "../../Hecate.Graphics/Hecate.Graphics.csproj",
      "../../Hecate.Network/Hecate.Network.csproj"
    ]));
    Assert.Equal(["Prototype.Lighting references Network, which its page does not list."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesAListedModuleThatIsNotReferenced() {
    using var tree = Create();
    tree.Write(PROJECT, ShowcaseTree.Project([]));
    Assert.Equal(["The page of Prototype.Lighting lists Graphics, which it does not reference."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void ReadsTheModulesOnlyFromTheirTable() {
    using var tree = Create();
    tree.Write(PAGE, "# Lighting\n\n| [Engine](../../Engine.md) | Before |\n\n## Modules\n\n" +
                     "| [Graphics](../../Graphics.md) | Lights |\n\n## Options\n\n| [UI](../../UI.md) | After |\n");
    Assert.Empty(ShowcaseRules.Check(tree.Root));
  }

  [Theory]
  [InlineData("src/prototype/Prototype.Lighting/Lamp.cs", "var roomLight = 1;", "room")]
  [InlineData("src/prototype/Prototype.Lighting/Lamp.cs", "// A piece of Furniture.", "furniture")]
  [InlineData("tests/Prototype.Lighting.Tests/LampTests.cs", "var inventory = 1;", "inventory")]
  [InlineData("wiki/prototypes/lighting/Presets.md", "Como na sala.", "sala")]
  public void RefusesATermOfAGame(string path, string text, string term) {
    using var tree = Create();
    tree.Write(path, text);
    Assert.Equal([$"{path} mentions \"{term}\", which belongs to a game."], ShowcaseRules.Check(tree.Root));
  }

  [Theory]
  [InlineData("SdlWindow")]
  [InlineData("GpuDevice")]
  [InlineData("SceneRenderer")]
  [InlineData("AudioOutput")]
  public void RefusesWhatTheHostDoes(string type) {
    using var tree = Create();
    tree.Write("src/prototype/Prototype.Lighting/Program.cs", $"using var created = new {type}();");
    Assert.Equal([$"src/prototype/Prototype.Lighting/Program.cs uses {type}, which Hecate.Hosting does for it."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void DoesNotReadWhatTheBuildWrites() {
    using var tree = Create();
    tree.Write("src/prototype/Prototype.Lighting/obj/Generated.cs", "// room");
    tree.Write("tests/Prototype.Lighting.Tests/bin/Debug/notes.txt", "room");
    Assert.Empty(ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesAShowcaseWithoutAPage() {
    using var tree = Create();
    tree.Delete("wiki/prototypes/lighting");
    Assert.Equal(["Prototype.Lighting has no page at wiki/prototypes/lighting/Home.md."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesAShowcaseWithoutTests() {
    using var tree = Create();
    tree.Delete("tests/Prototype.Lighting.Tests");
    Assert.Equal(["Prototype.Lighting has no tests at tests/Prototype.Lighting.Tests."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void RefusesProjectsThatAreNotInTheSolution() {
    using var tree = Create();
    tree.Write("Hecate.slnx", "<Solution />");
    Assert.Equal([$"{PROJECT} is not in Hecate.slnx.", $"{TESTS} is not in Hecate.slnx."],
      ShowcaseRules.Check(tree.Root));
  }

  [Fact]
  public void TheRepositoryFollowsTheRules()
    => Assert.Empty(ShowcaseRules.Check(FindRepository()));

  private static ShowcaseTree Create() {
    var tree = new ShowcaseTree();
    tree.AddShowcase("Lighting", "Graphics");
    return tree;
  }

  /// <summary>Returns a showcase with a tool that runs in its build, and that its tests use.</summary>
  private static ShowcaseTree CreateWithBuilder() {
    var tree = Create();
    tree.Write(BUILDER, ShowcaseTree.Project(["../../Hecate.Assets/Hecate.Assets.csproj"]));
    tree.Write(PROJECT,
      "<Project><ItemGroup><ProjectReference Include=\"../../Hecate.Graphics/Hecate.Graphics.csproj\" />" +
      "<ProjectReference Include=\"../Prototype.Lighting.Builder/Prototype.Lighting.Builder.csproj\" " +
      "ReferenceOutputAssembly=\"false\" /></ItemGroup></Project>");
    tree.Write(TESTS, ShowcaseTree.Project([
      "../../src/prototype/Prototype.Lighting/Prototype.Lighting.csproj",
      "../../src/prototype/Prototype.Lighting.Builder/Prototype.Lighting.Builder.csproj"
    ]));
    tree.Write("Hecate.slnx",
      File.ReadAllText(Path.Combine(tree.Root, "Hecate.slnx")) + $"<Project Path=\"{BUILDER}\" />");
    return tree;
  }

  private static string FindRepository() {
    var directory = new DirectoryInfo(AppContext.BaseDirectory);
    while (directory is not null &&
           !File.Exists(Path.Combine(directory.FullName, "Hecate.slnx"))) directory = directory.Parent;

    return directory?.FullName ?? throw new InvalidOperationException("The tests must run inside the repository.");
  }
}
