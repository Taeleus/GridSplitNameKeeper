# GridSplitNameKeeper — Magnetar development port

Original plugin by N1Ran. This server-only port is isolated from the original Torch project. No upstream release or MagnetarHub registration is intended. The upstream repository has no explicit license; do not redistribute the port outside your own permitted use without checking the author's permissions.

## Local installation (recommended first test)

Magnetar can compile a development-folder plugin itself against its installed game/runtime. No separate .NET SDK or Pulsar client plugin is required for this path.

1. Stop the dedicated server and back up its world.
2. Download/extract the **dev** branch of Taeleus/GridSplitNameKeeper, or clone it with `git clone -b dev https://github.com/Taeleus/GridSplitNameKeeper.git`.
3. Keep the extracted folder on the server VM in a permanent location. Open MagnetarConfig for the exact instance/profile used by Quasar. Enable the Sources interface (the official template documents launching with `-sources`).
4. Add the **Magnetar** subfolder as a local development-folder source, selecting `GridSplitNameKeeper.xml` as its manifest if prompted. Enable that plugin in the active profile and save. The original Torch files outside this directory are not compiled.
5. Start the server. Check logs for `Loaded; patched` from GridSplitNameKeeper and ensure no compile or initialization error is reported. Check Quasar's plugin configuration editor and `!gsnk status` as an admin.
6. Test in a disposable world first (see below). Do not enable actual deletion until validated.

The source folder is an alternative to a prebuilt DLL; do not enable both copies at once.

## Optional compiled local DLL

Use the .NET 10 SDK and the matching server/game assemblies and Magnetar libraries from your installation. Example PowerShell (replace the three paths):

```powershell
dotnet build .\Magnetar\GridSplitNameKeeper.Magnetar.csproj -c Release -p:Dedicated64="C:\path\DedicatedServer64" -p:PluginSdkDll="C:\path\PluginSdk.dll" -p:HarmonyDll="C:\path\0Harmony.dll"
```

For Windows Legacy explicitly target `-p:TargetFramework=net48` and install the appropriate .NET Framework developer pack. Use assemblies for that runtime. The default is Interim/CoreCLR .NET 10. Verify your installed SDK supports the APIs used here; older releases may not.

Copy only `GridSplitNameKeeper.dll` and `GridSplitNameKeeper.dll.xml` from the matching build output into the active Magnetar configuration directory's `Local` folder (normally `<Magnetar install>\Magnetar\Local`). Enable the local DLL in the active profile. Do not copy game, Harmony or SDK DLLs. Remove the dev source from the profile first. No compiled binary is included in this development commit.

## Configuration and commands

- Enable: true
- KeepSplitName: true
- RenameGridBlockMin: 0 (strictly greater than)
- CleanSplits: false
- SplitThreshold: 0 (set a positive maximum to consider debris)
- DryRun: true
- IgnoreBlockList: empty (exact type/subtype matches, case-insensitive)

Use Quasar configuration to persist settings in a managed deployment; standalone XML is under the server's Storage directory as GridSplitNameKeeper.Magnetar.xml. Edit standalone XML while stopped and restart. Old Torch XML is not migrated automatically. The admin command `!gsnk enable false` pauses the current process and clears pending work, and `!gsnk enable true` clears that pause (cannot override persistent Enable=false). `!gsnk status` reports effective settings. No in-place reload command: managed configuration is deployment-owned.

## Differences from Torch

Uses a Harmony prefix/postfix on MyCubeGrid.MoveBlocks with signature validation. Only moves into an empty grid qualify. Naming occurs after 120 plugin update ticks; no global grid scans. Cleanup is opt-in, dry-run by default, and limited to the smaller fragment (equal sizes are excluded). Checks the same live grid references, unchanged candidate block membership, survivor still larger, physical isolation, protected block list and seated pilots before sending a close request. Skips renaming when another name was assigned during the delay. Work is bounded and cleared across sessions. The original numeric naming convention can produce duplicate names when a grid repeatedly splits, as in the Torch version.

## Qualification checklist — not yet executed

- Confirm successful source compilation and patch registration on your actual installed Magnetar and Space Engineers versions.
- Break a named ship into two fragments; after ~120 updates the new grid should inherit the name with a numeric suffix. Repeat and check the client sees the name.
- With cleanup off, neither grid is deleted.
- Set a small threshold, CleanSplits=true and DryRun=true; confirm a qualifying fragment logs a dry-run message but survives.
- Verify equal-size, oversized, occupied, protected-block, reconnected, modified and renamed fragments behave as documented; no unrelated grids should be deleted.
- On a disposable world only, turn DryRun off and repeat the small-fragment case. Verify only the eligible debris disappears and the survivor is intact.
- Pause, restart, unload/reload a world, and test again; ensure no stale actions run. Confirm admin-only command access.
- Disable the plugin in the profile and restart to roll back.

This is a development candidate, not a runtime-qualified release. The game method is private and may change. The port fails initialization on absent/ambiguous signatures, but only an actual server test proves the patch behavior.

## Configuration persistence update

On regular servers, configuration changes delivered by Quasar through SDK property setters are now saved immediately to the existing local XML file using ConfigStorage. Startup logs identify the file path; edits log `Configuration saved to ...`. Failed saves are logged and retried on the next change or orderly disposal. In canonical managed mode, the deployment owns configuration and the plugin does not write local XML. Existing values that were lost before this update must be entered again. Test by changing a setting, confirming the save log, restarting, and checking the value. This change does not alter plugin IDs, defaults, or operational policy. Compilation and restart persistence require validation on the installed server.
