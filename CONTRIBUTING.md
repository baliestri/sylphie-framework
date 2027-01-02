# Contributing to Hecate

Thanks for your interest. This document covers how to build, validate, and submit changes. For how each part behaves,
see the [wiki](wiki/Home.md).

Hecate grows with the games made on it, so a feature enters when a game or a prototype needs it. Before writing
something large, open an issue to talk about it.

## Prerequisites

The client runs only on Windows x64, and development happens in WSL. [Getting started](wiki/Getting-Started.md) has the
complete list. There are three ways to get the tools:

| Way                          | Provides                                                                                                | You install                                                                             |
| ---------------------------- | ------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------- |
| [devenv](https://devenv.sh)  | The .NET SDK, `dxc`, Node.js, pnpm, the tools of `hecate:lint` and of the releases, and the tasks below | Nix and devenv                                                                          |
| [mise](https://mise.jdx.dev) | The .NET SDK                                                                                            | mise, `dxc`, the script tools if you change scripts, and `oxfmt` if you change Markdown |
| By hand                      |                                                                                                         | Everything                                                                              |

`global.json` pins the SDK to **10.0.405** or a later patch, and `dotnet-tools.json` pins the ReSharper command line
tools (`dotnet tool restore`).

Clone the repository inside the Linux file system, not in a directory of Windows.

## Repository layout

```text
src/
  Hecate.*                  modules of the framework
  prototype/
    Fonts                    font of the prototypes, with its license
    Loading                  screen that the showcases with a window load behind
    Prototype.<Feature>      showcase of one capability, such as Prototype.Lighting
    Prototype.<Feature>.Builder  tool that prepares the files of a showcase while it is built
tests/
  Hecate.Tests              one directory per module, and the rules of the showcases
  Prototype.<Feature>.Tests  what a showcase decides without a window
wiki/                        documentation of the framework
  prototypes/<feature>/      documentation of each showcase
docs/brand/                  logo, icon, social preview, and the scripts of the head in them
eng/                         scripts
site/                        the documentation site, made with Astro from wiki/ and CHANGELOG.md
```

## Building and testing

With devenv, the usual commands are tasks:

| Task                                        | Does                                                                |
| ------------------------------------------- | ------------------------------------------------------------------- |
| `devenv tasks run hecate:build`             | Builds the solution                                                 |
| `devenv tasks run hecate:test`              | Runs all tests                                                      |
| `devenv tasks run hecate:format`            | Runs the ReSharper cleanup on changed C# files and formats Markdown |
| `devenv tasks run hecate:inspect`           | Runs the ReSharper inspection on changed C# files                   |
| `devenv tasks run hecate:lint`              | Checks the workflows, the shell and Python scripts, and Markdown    |
| `devenv tasks run hecate:validate`          | Does all of the above, in the right order                           |
| `devenv tasks run prototype:animation`      | Opens the animation showcase on Windows                             |
| `devenv tasks run prototype:authentication` | Runs the tour of the authentication showcase in the terminal        |
| `devenv tasks run prototype:audio`          | Opens the audio showcase on Windows                                 |
| `devenv tasks run prototype:effects`        | Opens the effects showcase on Windows                               |
| `devenv tasks run prototype:images`         | Opens the images showcase on Windows                                |
| `devenv tasks run prototype:input`          | Opens the input showcase on Windows                                 |
| `devenv tasks run prototype:interface`      | Opens the interface showcase on Windows                             |
| `devenv tasks run prototype:lighting`       | Opens the lighting showcase on Windows                              |
| `devenv tasks run prototype:liquids`        | Opens the liquids showcase on Windows                               |
| `devenv tasks run prototype:hd2d`           | Opens the HD-2D showcase on Windows                                 |
| `devenv tasks run prototype:particles`      | Opens the particles showcase on Windows                             |
| `devenv tasks run prototype:network`        | Runs the tour of the network showcase in the terminal               |
| `devenv tasks run prototype:scene`          | Opens the scene showcase on Windows                                 |
| `devenv tasks run prototype:watermill`      | Opens the watermill showcase on Windows                             |

`format` and `inspect` look at the C# files that changed since the branch left `develop`, committed or not, and at the
new ones. A change can also cause a finding in a file that it did not touch, such as a member that lost its last use, and
only the inspection of the whole solution shows it.

The plain commands work everywhere:

```bash
dotnet build Hecate.slnx
dotnet test --solution Hecate.slnx
```

Tests run on **Microsoft.Testing.Platform**, not VSTest, with xUnit v3. VSTest filters and options do not apply.

## Before you submit

Run `devenv tasks run hecate:validate`, or these commands in order, which look at the whole solution:

```bash
dotnet tool restore
dotnet jb cleanupcode --profile="Built-in: Full Cleanup" Hecate.slnx
git ls-files -z --cached --others --exclude-standard -- '*.md' ':(exclude)CHANGELOG.md' | xargs -0 oxfmt --write
dotnet jb inspectcode Hecate.slnx --stdout --format=Text
dotnet build Hecate.slnx
dotnet test --solution Hecate.slnx
```

- **The inspection must report nothing.** Its findings do not make the command fail, so read them: CI does fail on
  them. Fix real problems. When a finding flags a deliberate choice, suppress it with `[SuppressMessage]` at the smallest
  scope, with a concrete justification.
- **Builds have no warnings.** Compiler and analyzer warnings are errors.
- Review what the cleanup changed.

Tests do not open a window. Depending on what you touched, also look at the result on Windows:

| Change                            | Check                                                                                                                                                                              |
| --------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Platform, Graphics, or shaders    | Open the showcases that use it, and compare their [captures](wiki/prototypes/lighting/Home.md#capture) before and after                                                            |
| Something that runs every frame   | The [benchmark](wiki/prototypes/scene/Home.md#benchmark) of the scene showcase, before and after                                                                                   |
| Network                           | The [tour](wiki/prototypes/network/Home.md#the-tour) of the network and [authentication](wiki/prototypes/authentication/Home.md#the-tour) showcases, and a server with two clients |
| `site/`, `wiki/`, or `cliff.toml` | `site:validate`                                                                                                                                                                    |
| A script that makes models        | [Build the files](wiki/prototypes/scene/Home.md#the-models) again and commit them together                                                                                         |

### Measuring

The wiki has the times of many things, all of them from [one computer](wiki/Graphics.md#how-the-times-were-measured). To
measure the tables of the showcases again, close everything else that uses the CPU or the GPU, and run this from WSL. It
needs an NVIDIA GPU:

```bash
./eng/measure.py --list           # the names of the tables
./eng/measure.py effects lighting # some of them, or all without a name
```

It publishes the showcases, opens and closes their windows for some minutes, and writes the median of three rounds, with
the smallest and the largest one. The first row of each table is measured twice, which shows how much of a difference is
noise. When something else was running, it measures the table again. Compare only times from the same session: to know
the cost of a change, measure before and after it.

## Documentation site

[hecate.baliestri.dev](https://hecate.baliestri.dev) shows the `wiki/` of every release tag, and the one of `develop` as a
version named `next`, which says that its changes were not released yet. A change to the wiki appears in `next` when it
is merged, and in `/docs` with the next release. Pull requests build the site with the wiki of the branch as `next`,
without publishing it.

| Task            | Does                                                                                          |
| --------------- | --------------------------------------------------------------------------------------------- |
| `site:dev`      | Serves the site with the wiki on disk, without the search. Restart it after changing the wiki |
| `site:preview`  | Builds the site with the wiki on disk and serves it as it is published                        |
| `site:validate` | Checks, tests, and builds the site, with the wiki on disk as `next`                           |

Without devenv, use Node.js 24.2 or later and pnpm 12 in `site/`: `pnpm install`, then the scripts of
[`package.json`](site/package.json).

- **A new wiki page needs a place in the navigation**, in [`navigation.ts`](site/src/lib/navigation.ts), with a short
  description. The build fails without it.
- **A page starts with its title**, and links to other pages by their file, such as `Graphics.md#rendering`. A link to a
  file or a heading that does not exist fails the build, and so does an image. Images are PNG files.
- **A release cannot be corrected.** When the site gets stricter and a page of an old release fails, add the link to
  `CORRECTED_LINKS`, in [`routes.ts`](site/src/lib/routes.ts).
- **The changelog is read strictly.** A change to `cliff.toml` that writes a new kind of line or group needs a change in
  [`changelog.ts`](site/src/lib/changelog.ts).

## Continuous integration

Every pull request to `develop` or `main` runs [`ci.yml`](.github/workflows/ci.yml):

| Job                           | On      | Does                                                                                          | Runs for                                                                                   |
| ----------------------------- | ------- | --------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------ |
| Find what to run              | Ubuntu  | Compares the changed paths                                                                    | Every change                                                                               |
| Lint, formatting & inspection | Ubuntu  | `hecate:lint`, and the inspection and the cleanup of changed C# files                         | Every change, but only the lint without C# files                                           |
| Build & tests (linux-x64)     | Ubuntu  | Release build, tests, the tours of the network and authentication showcases, and the packages | Code, devenv, the pages of the showcases, which the tests read, and what the packages have |
| Build & tests (win-x64)       | Windows | The same, and publishes the showcases that open a window                                      | Code                                                                                       |

[`changes.sh`](.github/scripts/changes.sh) says which paths need what. One that it does not list needs both builds, so
list only what they do not read.

[`site.yml`](.github/workflows/site.yml) is apart, so that a problem in the site does not stop a release. It checks the
pull requests that change the site or the wiki, and publishes the site after a change to it in `develop` and after each
release.

The validation before a release, and a run started by hand, do everything, and inspect and clean the whole solution. A
finding in a file that the pull request did not touch only appears there.

The restore also audits the NuGet packages, and a known vulnerability fails it. The runners have no GPU, so nothing opens
a window: the checks by eye above are still needed.

## Releases

A release is a pre-release on GitHub with its changelog, and a package of each module on NuGet. Its tag is `vYYYY.M.N`,
such as `v2027.1.0`: the year, the month, and the number of the release in that month, from 0. The packages have the same
version with a suffix, such as `2027.1.0-preview`.

The maintainer runs [`release.yml`](.github/workflows/release.yml) by hand. It validates `develop` with CI, writes
`CHANGELOG.md` from the commits with [git-cliff](https://git-cliff.org), merges into `main`, tags, merges back into
`develop`, checks the packages, and creates the pre-release. Its last job publishes the packages, and can run again by
itself when NuGet fails. A version on NuGet can be hidden, but never replaced or deleted.

The workflow has no key of NuGet. It uses [trusted publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing),
which needs a policy on nuget.org for `release.yml` and the environment `nuget`, and the name of the account in the
variable `NUGET_USER` of the repository.

[`pack-and-verify.sh`](.github/scripts/pack-and-verify.sh) makes the packages in `artifacts/packages` and installs them
in small games, which have the examples of the README, of Hosting, of Getting started, and of Testing, to see that the shaders and
the symbols arrive with them. Run it after changing what a package has. A new module needs a `Description` in its
project.

## Conventions

- **Tests first.** Write the failing test, see it fail for the expected reason, then implement.
- **Rules stay apart from what shows them.** Whatever can be decided without a window, a GPU, or a connection goes where
  a test can reach it.
- **Modules keep their boundaries.** See the [table of dependencies](wiki/Modules.md#dependencies). A type leaves a
  prototype for a module only when it mentions nothing of a game.
- **NuGet versions are central.** Put them in `Directory.Packages.props`, never on a `PackageReference`, and commit the
  `packages.lock.json` changes that belong to your change.
- **Modules work with Native AOT.** `IsAotCompatible` turns on its analyzers in all of them, but they do not see inside
  the packages. After adding or updating one, publish a game that uses it with `PublishAot`. The version of the
  analyzers is in `Directory.Build.targets`, and it follows the runtime of the SDK in `global.json`.
- **A showcase shows one capability.** It is one executable in `src/prototype/Prototype.<Feature>` with a page in
  `wiki/prototypes/<feature>`, whose `Modules` table lists exactly the modules that it references. It references no
  other prototype, mentions nothing of a game, and accepts `--capture`. One without a window has a tour instead, which
  checks what it shows. `ShowcaseRulesTests` checks what it can of this. `Prototype.Hd2d` and `Prototype.Watermill` are
  the exceptions to the one capability: they show a look that comes from several of them together. One with a window
  runs with `Hecate.Hosting`, imports `Loading.props`, and loads behind its `LogoScreen`. One can have a tool in
  `src/prototype/Prototype.<Feature>.Builder`, which runs in its build. The showcase does not use the code of the tool,
  and the page and the tests of the showcase are of both.
- **A changed message changes the version.** In the network showcase, it is `CounterProtocol.VERSION`.
- **The wiki describes the present.** Update the page of what you changed in the same pull request. Examples that start
  with `using System;` are complete programs and must compile.
- Code, comments, messages, documentation, and what the showcases write on the screen are in English.
- Public members need XML documentation, and the build fails without it. Tests are the exception.

## Commits and branches

- Commits follow [Conventional Commits](https://www.conventionalcommits.org/), with the affected area as the scope:
  `feat(network): ...`, `fix(input): ...`, `docs(wiki): ...`.
- Keep commits atomic: one coherent change that builds and passes on its own.
- Branches follow git-flow. `main` holds releases and `develop` is the integration branch. Start from `develop` on a
  `feature/<name>` or `bugfix/<name>` branch and open the pull request against `develop`.

## Reporting issues

Include the SDK version (`dotnet --version`), the version of Windows, the graphics card for anything that is drawn, and
the smallest steps that reproduce the problem.

Do not open an issue for a vulnerability: report it in private, as the [security policy](SECURITY.md) says.

## License

By contributing, you agree that your contributions are licensed under the [zlib/libpng License](LICENSE.md).
