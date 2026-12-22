### v0.2.11.30 – Dave's Laundromat stash
- Dave now uses the confirmed existing dead drop in the alleyway behind the Laundromat (Docks) for debt payments.

### v0.2.11.21 – Product addictiveness balance
- Heroin has the highest starting addictiveness (~90%), followed by fentanyl (~60%) and ketamine (~25%).
- LSD starts at 0% with no default effects; mixing-station ingredients can add their native effect contributions.
- Existing product visuals, packaging, bench, and customer listing are unchanged.

### v0.2.11.19 – Compact product visuals
- Ketamine now appears as a small pile of white crystals rather than a blue tin.
- Heroin now appears as brown rocky slabs with restrained glimmer details.
- Added product-specific contents for native baggie and jar packaging.
- Existing bench and product-manager systems are unchanged.

# Schedule I – Expanded Products (Mono + IL2CPP)

This package contains the Expanded Products source project and a Windows installer/manager.

## Supported runtimes

- Mono: builds `ExpandedProducts_Mono.dll` for `netstandard2.1`.
- IL2CPP: builds `ExpandedProducts_Il2cpp.dll` for `net6.0`, referencing MelonLoader's generated `Il2CppAssemblies` and IL2CPP interop assemblies.

The manager detects the game runtime, installs/locates MelonLoader and S1API, selects the matching build configuration, compiles, and copies the resulting mod to `Mods\ExpandedProducts.dll`.

## IL2CPP first-run requirement

For an IL2CPP game copy, MelonLoader must generate its proxy assemblies before this project can compile. After MelonLoader is installed, launch Schedule I once and wait until it reaches the main menu, then close it and run the manager again. The generated files should be in `MelonLoader\Il2CppAssemblies`.

## Current mod content (v0.2.11.0)

- Four custom product kinds: LSD, ketamine, heroin and fentanyl.
- Three fictional, abstract lab-supply items: Lab Solvent, Pressed Substrate and Catalyst Pack.
- Four V2-only production batches, one for each custom product. They use only the fictional mod-owned supplies.
- The three supplies are ordinary inventory items sold exclusively by the custom supplier Dodgy Dave; they do not register vanilla Chemistry Station StationItems.
- Product definitions retain stable namespaced IDs and save-provider restoration.

The v0.2.8.1 update adds S1API product-presentation profiles for LSD, Ketamine, Heroin, and Fentanyl. Each product receives its own mod-owned 3D visual for loose, held, stored, station, and functional-product contexts, while S1API retains the native interaction scaffolds. S1API generates inventory icons from the loose product visuals. No external asset bundle is required.

The three lab-supply items have custom inventory icons and are ordinary inventory items used only by Chemistry Set V2. All models in this source build are assembled from simple Unity primitives; bespoke high-detail meshes, unique filled packaging, custom production stations, and bespoke animations are not included.

## v0.2.10.0 — independent Chemistry Set V2 furniture

Chemistry Set V2 is now registered through `S1API.Items.Buildable.FurnitureCreator.CreateBuilder()` as a new furniture definition. It does not call `CloneFrom`, does not inspect or reuse the vanilla Chemistry Station prefab, and does not patch or replace any vanilla station components. The workbench model is assembled from mod-owned Unity primitives, with its own item ID (`community.expandedproducts:chemistry-set-v2`), grid footprint, collision bounds, generated icon, placement ghost, and $2,500 price. It is added to Oscar's Store by shop name; no vanilla item definition is changed.

This earlier update established the independent placeable workbench and vendor listing. Version 0.2.11.0 adds the separate interaction and production loop described below.

## Requirements / limitations

- Windows 10/11, PowerShell, .NET 6 SDK, and an installed MelonLoader/S1API version compatible with the selected Schedule I build.
- The game assemblies must match the game version and runtime.
- The installer does not bypass DRM or modify game executables. It only builds and installs the mod into the selected game folder.
- Version 0.2.11.0 source has been prepared against the supplied Schedule I IL2CPP assemblies and S1API 3.2.5. It still requires a local build and in-game test with the installed MelonLoader environment.

## Use

1. Extract the ZIP.
2. Run `Manage-ExpandedProducts.bat`.
3. Choose install/update or uninstall.
4. Select the folder containing `Schedule I.exe`.
5. If using IL2CPP and prompted that generated assemblies are missing, launch the game once with MelonLoader, close it, then rerun the manager.

Uninstall removes only `Mods\ExpandedProducts.dll`; it leaves MelonLoader, S1API, saves, and other mods in place.


### IL2CPP .NET runtime
The installer places a portable .NET 6 runtime in `MelonLoader\Dependencies\dotnet`, which is the location checked by MelonLoader's IL2CPP bootstrap. This is separate from the .NET SDK used to compile the mod.




## Chemistry Set V2 (0.2.11.0)
Chemistry Set V2 is a separate furniture item with its own interaction prompt and production window. It uses a V2-owned recipe list and processing timer; it does not register these batches with the vanilla Chemistry Station. Its GUI shows the three lab supplies in an inventory panel. Drag a supply onto the matching input slot to transfer one unit into the table; the GUI tracks the loaded amount, lets unused supplies be returned, and consumes loaded supplies when a batch starts. The selected custom product is added to the player's inventory when the batch completes.

This first standalone production implementation is local-player gameplay. It does not add multiplayer synchronization or persistent in-progress batch saves.


### v0.2.11.7 update

- The V2 interface avoids `GUI.DrawTexture`, which is unavailable in this IL2CPP game build, and uses standard IMGUI boxes and controls.
- V2 furniture is now registered during `OnPreLoad` so its stable buildable ID exists before the game's native save restoration; shop insertion still occurs after load.
- Press Escape to close the V2 interface.


### v0.2.11.8 update
- Fixed the IL2CPP compile error by removing the unsupported Escape-key check. The interface's Close button remains available.


### v0.2.11.11 update

Chemistry Set V2 now has an inventory-to-table drag-and-drop interface. Drag Lab Solvent, Pressed Substrate, or Catalyst Pack from the left inventory panel into its matching recipe input slot. Each drop transfers one unit out of the player's inventory and into the table's loaded ingredients. Unused loaded supplies can be returned with the arrow button. No physical objects need to be dropped onto the 3D worktop.


### v0.2.11.12 update

Chemistry Set V2 no longer requires drag-and-drop or physical ingredient placement. It checks the player's inventory automatically and removes the recipe's required Lab Solvent, Pressed Substrate, and/or Catalyst Pack when Start Batch is pressed. The interface shows current inventory counts and whether the selected recipe can be started.


### v0.2.11.13 update
Automatic ingredient removal now invokes the game's native PlayerInventory removal method and verifies the resulting quantity change.


### v0.2.11.15 update

Custom products are now explicitly discovered after the save loads. This populates their individual entries in the native Product Manager app and enables the normal **List For Sale** controls. Products are discovered but not automatically listed, so the player chooses which ones to sell.


### v0.2.11.16
Fixed Product Manager discovery logging to use the supported CustomProductDefinition.Name property.


### v0.2.11.17 – Chemistry Set V2 bench storage
The V2 GUI now lets you drag individual supplies from its inventory list into the matching bench slot. Supplies are removed from the player inventory on transfer and remain staged in the bench when the GUI is closed. Use the return arrow on a loaded slot to return its contents to the player inventory. While open, the interface continually reasserts mouse focus and typing mode so game movement/look input does not steal the pointer.


### v0.2.11.24 update
- Chemistry Set V2 ingredient storage is saved with the active save slot.
- Dragging a supply transfers the whole available stack into bench storage.
- Each completed V2 production cycle creates 10 units, held for collection in the bench GUI.
- The LSD blotter model is scaled down for standard baggie and jar packaging.


### v0.2.11.28 – Dave stash location
Dave uses the existing dead-drop in the alley behind the Laundromat as his debt-payment stash. The mod resolves the scene dead drop by its display name/description and logs the selected GUID.

### v0.2.11.27 – Dave dead-drop progression
Dave now starts at supplier relationship 2 with a non-zero minimum order limit, so phone dead-drop orders can be placed immediately after he unlocks. His orders use the native supplier debt/stash repayment system: pay off the amount owed at his stash to build relationship, unlock in-person meetups, and eventually unlock supplier deliveries through the game's progression.

### v0.2.11.26 – Dodgy Dave
Dodgy Dave is a native S1API supplier. He unlocks when the player reaches Enforcer tier 5, sends an introductory message asking the player to meet him, and sells Lab Solvent, Pressed Substrate, and Catalyst Pack through his supplier meeting shop. The three ingredients are no longer added to ordinary shops. S1API handles supplier meetings and chooses valid meeting standpoints; Dave is not kept on a fixed roaming route.

### v0.2.11.29 – Dave dead-drop diagnostics
The supplier prefab is discovered before the save scene is loaded, so the Laundromat box cannot be looked up during prefab configuration. This diagnostic build logs all registered dead drops after load to identify the exact stable GUID. Dave temporarily retains the generated fallback stash until that identifier is confirmed.
