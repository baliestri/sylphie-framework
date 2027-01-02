{ config, lib, pkgs, ... }:

let
  solution = "Hecate.slnx";

  # Runs a ReSharper command on the C# files that changed since the branch left develop, committed or not, and on the
  # untracked ones, as `$changed`. CleanupCode fails when it finds nothing to clean.
  onChangedFiles = command: ''
    base="$(git merge-base HEAD develop 2>/dev/null || echo HEAD)"
    tracked="$(git diff --name-only --diff-filter=d "$base" -- '*.cs')"
    untracked="$(git ls-files --others --exclude-standard -- '*.cs')"
    changed="$(printf '%s\n' "$tracked" "$untracked" | sed '/^$/d' | paste -sd ';')"
    if [[ -n $changed ]]; then
      dotnet tool restore
      ${command}
    else
      echo "No modified or new C# files."
    fi
  '';

  # Lists the files that match, new ones that were not added to git included, for `xargs -0`.
  listFiles = patterns: "git ls-files -z --cached --others --exclude-standard -- ${patterns}";
  markdown = listFiles "'*.md' ':(exclude)CHANGELOG.md'";
  python = listFiles "'*.py'";
  shell = listFiles "'*.sh'";

  commands = {
    build = "dotnet build ${solution}";
    test = "dotnet test --solution ${solution}";
    format = ''
      ${onChangedFiles ''dotnet jb cleanupcode --profile="Built-in: Full Cleanup" --include="$changed" ${solution}''}
      ${markdown} | xargs -0 -r oxfmt --write
    '';
    inspect = onChangedFiles ''dotnet jb inspectcode ${solution} --include="$changed" --stdout --format=Text'';
    lint = ''
      actionlint
      ${shell} | xargs -0 -r shellcheck
      ${shell} | xargs -0 -r shfmt --diff --indent 2
      ${python} | xargs -0 -r ruff check --no-cache
      ${python} | xargs -0 -r ruff format --no-cache --check --line-length 120
      ${markdown} | xargs -0 -r oxfmt --check
    '';
  };

  # The site has its own packages, which pnpm installs from its lock file.
  inSite = command: ''
    cd site
    pnpm install --frozen-lockfile
    ${command}
  '';

  task = description: exec: {
    inherit description;
    exec = "set -euo pipefail\n${exec}";
    cwd = config.devenv.root;
    showOutput = true;
  };
in
{
  languages.dotnet = {
    enable = true;
    # The band that global.json asks for.
    package = pkgs.dotnetCorePackages.sdk_10_0;
  };

  packages = [
    pkgs.actionlint
    pkgs.directx-shader-compiler
    pkgs.git-cliff
    pkgs.nodejs
    pkgs.oxfmt
    pkgs.pnpm
    pkgs.ruff
    pkgs.shellcheck
    pkgs.shfmt
    pkgs.typos
  ];

  tasks = {
    "hecate:build" = task "Build the solution" commands.build;
    "hecate:test" = task "Run all tests" commands.test;
    "hecate:format" = task "Clean up the modified and new C# files, and format Markdown" commands.format;
    "hecate:inspect" = task "Inspect the modified and new C# files" commands.inspect;
    "hecate:lint" = task "Check the workflows, the shell and Python scripts, and the format of Markdown" commands.lint;
    "hecate:validate" = task "Format, inspect, lint, build, and test, in this order" (
      lib.concatStringsSep "\n" [
        commands.format
        commands.inspect
        commands.lint
        commands.build
        commands.test
      ]
    );
    "site:dev" = task "Serve the site with the wiki on disk, and reload it when the site changes" (
      inSite "pnpm run dev"
    );
    "site:validate" =
      task "Check, test, and build the site, with the wiki on disk and the one of every release" (inSite ''
        pnpm run lint
        pnpm run test
        pnpm run build
        pnpm run typecheck
      '');
    "site:preview" =
      task "Build the site with the wiki on disk and serve the result, with the search" (inSite ''
        pnpm run build
        pnpm run preview
      '');
    "prototype:animation" = task "Open the animation showcase on Windows, from WSL" "./eng/run-showcase.sh animation";
    "prototype:authentication" = task "Run the tour of the authentication showcase" "dotnet run --project src/prototype/Prototype.Authentication";
    "prototype:assets" = task "Open the assets showcase on Windows, from WSL" "./eng/run-showcase.sh assets";
    "prototype:audio" = task "Open the audio showcase on Windows, from WSL" "./eng/run-showcase.sh audio";
    "prototype:effects" = task "Open the effects showcase on Windows, from WSL" "./eng/run-showcase.sh effects";
    "prototype:images" = task "Open the images showcase on Windows, from WSL" "./eng/run-showcase.sh images";
    "prototype:input" = task "Open the input showcase on Windows, from WSL" "./eng/run-showcase.sh input";
    "prototype:hd2d" = task "Open the HD-2D showcase on Windows, from WSL" "./eng/run-showcase.sh hd2d";
    "prototype:interface" = task "Open the interface showcase on Windows, from WSL" "./eng/run-showcase.sh interface";
    "prototype:lighting" = task "Open the lighting showcase on Windows, from WSL" "./eng/run-showcase.sh lighting";
    "prototype:liquids" = task "Open the liquids showcase on Windows, from WSL" "./eng/run-showcase.sh liquids";
    "prototype:network" = task "Run the tour of the network showcase" "dotnet run --project src/prototype/Prototype.Network";
    "prototype:particles" = task "Open the particles showcase on Windows, from WSL" "./eng/run-showcase.sh particles";
    "prototype:scene" = task "Open the scene showcase on Windows, from WSL" "./eng/run-showcase.sh scene";
    "prototype:watermill" = task "Open the watermill showcase on Windows, from WSL" "./eng/run-showcase.sh watermill";
  };
}
