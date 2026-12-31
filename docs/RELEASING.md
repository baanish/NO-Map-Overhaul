# Releasing

A release is two ZIP archives and a checksum file, published as a GitHub prerelease, then listed in the Nuclear Option Mod Manager catalog. Releases stay prereleases until multiplayer has been tested.

## Before building

1. Set the version in `src/NoMapOverhaul/NoMapOverhaul.csproj` and `Plugin.PluginVersion`. The release script refuses a mismatch.
2. Set `GameVersion` in the same file to the installed game's version. The release script reads the version from the game folder (found the same way as `Build.ps1`, or passed with `-GameDir`) and refuses a mismatch. The packages, `meta.json`, and the NOMNOM listing all take the game version from it, and the script checks each one.
3. Add a `CHANGELOG.md` entry and `docs/release-notes/v<version>.md`. The script refuses a release without both.
4. Record the in-game checks in [testing](TESTING.md).
5. Commit, and close Nuclear Option.

## Build the packages

From the repository root:

```powershell
pwsh -NoProfile -File ./build/Release.ps1
```

The script refuses a dirty working tree. It runs the tests, does a clean Release build against the installed game, and checks that the assembly version matches and that no game or BepInEx assemblies were copied. It then writes these files, which Git ignores:

```text
artifacts/
  NoMapOverhaul-v<version>-nomm.zip
  NoMapOverhaul-v<version>-plugin-only.zip
  SHA256SUMS.txt
  NoMapOverhaul.nomnom.json
```

For a beta, add its number, such as `-Beta 2`. The files are then named `v<version>-beta-2`, the release notes are `docs/release-notes/v<version>-beta-2.md`, and no `NoMapOverhaul.nomnom.json` is written. The DLL and `meta.json` still read `<version>`.

To check packaging before committing, add `-AllowDirty`. The output then says it came from a dirty tree and must not be published.

The NOMM archive is flat:

```text
NoMapOverhaul.dll
nomapoverhaul-shaders.bundle
LICENSE.txt
README.txt
THIRD_PARTY_NOTICES.txt
```

The plugin-only archive extracts beside `NuclearOption.exe`:

```text
BepInEx/plugins/NoMapOverhaul/NoMapOverhaul.dll
BepInEx/plugins/NoMapOverhaul/nomapoverhaul-shaders.bundle
BepInEx/plugins/NoMapOverhaul/LICENSE.txt
BepInEx/plugins/NoMapOverhaul/meta.json
BepInEx/plugins/NoMapOverhaul/README.txt
BepInEx/plugins/NoMapOverhaul/THIRD_PARTY_NOTICES.txt
```

A commit that changes only docs keeps the DLL identical, so tests of the DLL still count after it. The project file leaves the commit out of the DLL for that, with `IncludeSourceRevisionInInformationalVersion` and `EnableSourceLink` off. The archives still change, because they carry the commit's time.

The same commit always produces the same archive bytes, because entries have a fixed order and carry the release commit's time. That time has to differ from the last release's: BepInEx caches each plugin's name and version by its DLL's path and last write time, so a DLL extracted over the old one with the same time loads under the old version's name and version.

For a private playtest, send the plugin-only archive. Its `meta.json` records the DLL hash and version with no download URL, so NOMM can manage the extracted folder without a public release. Extract beside `NuclearOption.exe`, then restart NOMM. NOMM's Add from File does not extract ZIP archives.

## Publish the GitHub prerelease

Tag the release commit `v<version>` only after the script passes. Push the commit and tag, then create a prerelease with the release notes as its body and these assets in this order:

1. `NoMapOverhaul-v<version>-nomm.zip`
2. `NoMapOverhaul-v<version>-plugin-only.zip`
3. `SHA256SUMS.txt`

Tag a beta with its number, such as `v<version>-beta-2`, never with `-pre`, which NOMNOM's updater reads as a full release and imports. Publish it as a prerelease that isn't marked Latest, and don't open a catalog pull request.

The NOMM archive must be first. The NOMNOM catalog treats the first asset as the package.

The notes link relative to `docs/release-notes/`, and relative links break on a release page. In the body, rewrite each one to an absolute link at the tag, such as `https://github.com/baanish/NO-Map-Overhaul/blob/v<version>/docs/TESTING.md`.

After publishing, read the tag, prerelease flag, asset order, and asset checksums back from GitHub. A successful upload alone doesn't prove the release is right.

## List it in Nuclear Option Mod Manager

NOMM reads its catalog from [NOMNOM](https://github.com/KopterBuzz/NOMNOM). Its [submission rules](https://github.com/KopterBuzz/NOMNOM#how-to-add-your-nuclear-option-mod-to-nomnom) require public source for custom DLLs, a GitHub release, one mod per repository, and a parseable version tag.

For the first listing, fork NOMNOM, add `artifacts/NoMapOverhaul.nomnom.json` as `modManifests/NoMapOverhaul.json`, and open a pull request to `main`. The manifest sets `autoUpdateArtifacts` to `True`, so NOMNOM's hourly updater imports later GitHub releases without another pull request.
