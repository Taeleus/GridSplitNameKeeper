# GridSplitNameKeeper — Magnetar development port

Original plugin by N1Ran. This server-only port is isolated from the original Torch project. The port is distributed through TaeHub for the operator's use; no official MagnetarHub registration is intended. The upstream repository has no explicit license; do not redistribute the port outside your own permitted use without checking the author's permissions.

## TaeHub installation

Register `Taeleus/TaeHub` (branch `main`) in Quasar, select Grid Split Name Keeper (Magnetar), and restart. Use a disposable world and DryRun=true before enabling deletion. Preserve a backup of the world and XML settings before upgrading.

## Local development installation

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
- ProtectCockpits: true (all cockpit/seat blocks, not only occupied ones)
- ProtectRemoteControls: true (even damaged or unpowered)
- ProtectLandingGearAttachments: true (both directions of landing gear links and own locked gear)
- IgnoreBlockList: empty (exact type/subtype matches, case-insensitive)

Use Quasar configuration to persist settings in a managed deployment; standalone XML is under the server's Storage directory as GridSplitNameKeeper.Magnetar.xml. Edit standalone XML while stopped and restart. Old Torch XML is not migrated automatically. The admin command `!gsnk enable false` pauses the current process and clears pending work, and `!gsnk enable true` clears that pause (cannot override persistent Enable=false). `!gsnk status` reports effective settings. No in-place reload command: managed configuration is deployment-owned.

## Differences from Torch

Uses a Harmony prefix/postfix on MyCubeGrid.MoveBlocks with signature validation. Only moves into an empty grid qualify. Naming occurs after 120 plugin update ticks; no global grid scans. Cleanup is opt-in, dry-run by default, and limited to the newly detached destination grid, and only when it is strictly smaller than the original grid (equal sizes are excluded). The original source grid is never a deletion candidate, regardless of size. Checks the same live grid references, unchanged candidate block membership, survivor still larger, physical isolation, landing gear isolation, protected block list, cockpit/remote-control presence and seated pilots before sending a close request. Skips renaming when another name was assigned during the delay. Work is bounded and cleared across sessions. Any SDK configuration change invalidates already queued cleanup (including dry-run toggles); naming may still proceed. The original numeric naming convention can produce duplicate names when a grid repeatedly splits, as in the Torch version.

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

On regular servers, configuration changes delivered by Quasar through SDK property setters are now saved immediately to the existing local XML file using ConfigStorage. Startup logs identify the file path; edits log `Configuration saved to ...`. Failed saves are logged and retried on the next change or orderly disposal. In canonical managed mode, the deployment owns configuration and the plugin does not write local XML. Existing values that were lost before this update must be entered again. Test by changing a setting, confirming the save log, restarting, and checking the value. This change does not alter plugin IDs, defaults, or operational policy. The previous build's restart persistence was confirmed by the operator; the new safety build requires compilation and live validation.

## Safety update and rollback

The original grid protection is mandatory, not a toggle. If the original grid becomes the small piece it survives; the larger newly detached grid also survives. This deliberately favors false negatives over destructive cleanup. Even with the added protections, an unoccupied fragment without a control block can be valuable; the plugin cannot infer intent. Keep DryRun enabled until tested. Existing settings are preserved, and the three new options default to true. No new option permits deleting the original grid.

Rollback reference: `e400bb7855fc668e248a853c21d82fcf79479811` (branch `rollback-gsnk-pre-safety`). To roll back this plugin only, set the TaeHub manifest's Commit to that SHA, refresh and restart; use CleanSplits=false or DryRun=true before doing so, since the older code can delete the original grid. Rollback cannot restore deleted grids; restore from a world backup. The original Torch branch is unchanged.

Additional acceptance tests: original smaller than new; newly detached smaller; equal-size; intact, damaged and occupied cockpit; remote control; locked gear on either grid (and voxel); change DryRun or threshold during the delay; pause and resume. Run the standalone policy assertions via `dotnet run --project Magnetar/Tests/PolicyTests.csproj`. These tests do not exercise the game APIs.
