### v0.2.11.30 – Dave's Laundromat stash assigned
- Assigned Dave's debt-payment stash to the confirmed native dead-drop GUID for “Alleyway behind the laundromat” in the Docks.
- Removed temporary dead-drop diagnostic enumeration now that the correct scene identifier is confirmed.

### v0.2.11.29 – Dave dead-drop scene diagnostics
- Removed the premature pre-save Laundromat lookup. Dave's prefab is configured before scene dead drops exist.
- Logs every loaded dead-drop name, description, GUID, position, and region so the exact Laundromat alley box can be assigned by stable GUID in the next fix.

### v0.2.11.28 – Dave's Laundromat stash
- Assigned Dodgy Dave's debt-payment stash to the existing scene dead drop named for the alleyway behind the Laundromat.
- Resolves the dead drop from the loaded scene's own name/description and GUID, avoiding a hard-coded location identifier.
- If the scene dead drop is unavailable during NPC prefab configuration, logs a clear warning instead of silently pretending the assignment succeeded.
- Preserves v0.2.11.27 phone ordering and supplier progression changes.

### v0.2.11.27 – Dave dead-drop progression fix
- Fixed Dave's starting supplier credit limit: he now starts at relationship 2 with a $100 minimum dead-drop limit, rather than relationship 0 with a $0 minimum that prevented phone orders.
- Keeps the native S1API supplier debt, stash repayment, relationship progression, meeting unlock, and later delivery progression intact; paying off dead-drop orders advances Dave's relationship through the game's supplier system.
- Preserved all v0.2.11.26 supplier and product functionality.

### v0.2.11.26 – Dodgy Dave supplier
- Added Dodgy Dave as a new native S1API supplier NPC.
- Unlocks at Enforcer rank, tier 5, and sends an introductory text inviting the player to meet him.
- His supplier meeting shop lists Lab Solvent, Pressed Substrate, and Catalyst Pack.
- Removed the three supplies from ordinary compatible shops; they are no longer sold by the general vendors.
- Uses the game's native supplier meeting-location system instead of a fixed roaming schedule, so Dave is moved to valid supplier meeting spots when contacted.

# Changelog

## 0.2.11.25
- Fixed packaged mixed variants displaying as a white square.
- Added baggie and jar packaging-content fallback registrations by logical product kind, so generated mix IDs reuse their source product visual.
- Preserved product-specific packaging profiles for the original un-mixed products.

## 0.2.11.24
- V2 storage persistence, 10-unit batches with GUI collection, full-stack drag/drop, and smaller LSD packaging model.

## 0.2.11.23
- Mixed product variants now retain the custom product's own presentation model instead of falling back to the vanilla cocaine ball.
- Registered the same presentation profile at both product-ID and logical-kind level so generated mixed variants inherit the correct visual.
- Enabled S1API property-colour mixing so ingredient combinations tint the generated product while retaining its original model; the mixed colour is persisted by S1API.
- No changes to base product models, addictiveness values, packaging, Chemistry Set V2, or customer listings.

## 0.2.11.22
- Fixed the mixing-profile registration failure: `WithOutputFactoryCompatibility` now receives a valid namespaced identity (`community.expandedproducts:native-mix-output`).
- The invalid identity previously threw during `OnPreLoad`, aborting product registration and causing products, supplies, and save-provider presentation restoration to fail.
- No gameplay or balance changes; retains the v0.2.11.21 mixing output profile and all v0.2.11.20 addictiveness settings.

## 0.2.11.21
- Fixed custom products being rejected by the native mixing flow after the mixing timer completed.
- Registers an explicit `ProductMixingProfile` for each logical product kind, using the existing Cocaine native mixer strategy.
- The output factory preserves the selected mix name, original logical product kind, and source price so mixed products remain the same custom product and can be retrieved normally.
- Leaves the v0.2.11.20 addictiveness balance, product visuals, packaging, Chemistry Set V2, save restoration, and customer listing unchanged.

## 0.2.11.20
- Rebalanced the native product addictiveness values: heroin targets about 90%, fentanyl about 60%, and ketamine about 25% after their default effect contributions.
- LSD now starts at 0% addictiveness and has no default effects. Its native mixer mapping remains enabled, so mixing-station ingredients can add their normal effect/addictiveness contributions.
- No changes to product visuals, packaging, Chemistry Set V2, production, save restoration, or customer listing.

## 0.2.11.19
- Reduced ketamine crystals to individual small pieces with a much tighter footprint for packaging.
- Reworked heroin into several individual, much smaller brown rock fragments with subtle glimmer flecks.
- Replaced the fentanyl packet visual with a small round tablet.
- Preserved the existing LSD visual and all production, packaging registration, customer listing, and bench systems.

## 0.2.11.18
- Replaced the ketamine blue tin with a loose cluster of small white crystal shards.
- Replaced the heroin packet with overlapping brown rocky slabs and subtle warm glints.
- Registered custom product contents for native baggies and jars so packaged versions can use each product's own visual.
- Preserved the working Chemistry Set V2 bench, production flow, save registration, and product-manager listing.

## v0.2.11.16 — Product Manager compile fix
- Removed references to the unsupported `CustomProductDefinition.Id` property.
- Discovery logging now uses the supported product `Name` property; discovery behaviour is unchanged.

## 0.2.11.15
- Explicitly discover the four custom products after the save finishes loading, so the native Product Manager app creates active per-product entries and enables its List For Sale controls.
- Discovery uses `Discover(false)`, so products are not automatically listed; the player can choose which products to list in the phone app.
- Leaves product IDs, product-kind metadata, prices, inventory behavior, Chemistry Set V2, and saved listing preferences unchanged.

## 0.2.11.14
- Fixed inventory removal reflection to select the overload by its actual first parameter type. Your log showed the game expects a `System.String` item ID, not a `StorableItemDefinition` object.
- Inventory quantity verification now supports both string-ID and item-definition overloads.

## 0.2.11.13
- Fixed automatic ingredient consumption: invoke the game's native `PlayerInventory.RemoveAmountOfItem(ItemDefinition, uint)` overload without the unreliable IL2CPP `IsInstanceOfType` filter.
- Verify the inventory quantity decreases after removal and log the exact failure if it does not.

## 0.2.11.12
- Removed the unreliable drag-and-drop ingredient staging UI.
- Chemistry Set V2 now checks the player's inventory automatically and consumes the required supplies when Start Batch is pressed.
- If an ingredient transfer fails partway through, previously removed ingredients are returned where possible and the batch does not start.

## 0.2.11.11
- Replaced the physical worktop trigger with GUI-based ingredient loading.
- The V2 window now shows the player's three Expanded Products supplies in an inventory panel; drag a supply onto its matching recipe input slot to transfer one unit into the table.
- The table tracks loaded quantities independently. Starting a batch consumes only the supplies already transferred into its GUI slots; unused supplies can be returned to inventory.
- Inventory reading and removal use the game's PlayerInventory slot and RemoveAmountOfItem methods through reflection, avoiding a hard compile-time dependency on version-specific game types.

## 0.2.11.10
- Added missing reflection helpers (`ReadMember` and `ReadInt`) required by the previous ingredient-tray implementation, fixing the reported compile errors.

## 0.2.11.8
- Fixed IL2CPP build failure caused by an unavailable Unity `Input` reference.
- Kept the in-interface Close button for closing the V2 interface.

## 0.2.11.7
- Removed every direct `GUI.DrawTexture` call from the V2 interface. The IL2CPP game build reports that method as unstripped; the interface now uses supported IMGUI boxes, skin styles, labels, and buttons instead.
- A rendering exception now disables further drawing attempts for that opening and logs once instead of flooding Latest.log. Reopening resets the guard.
- Moved independent Chemistry Set V2 furniture registration to `GameLifecycle.OnPreLoad`, before the game's saved-world restoration. Shop insertion remains in `OnLoadComplete`. This lets the native FurnitureCreator buildable save lifecycle resolve the stable custom furniture ID when loading an existing placement.

## 0.2.11.6
- Rebuilt the Chemistry Set V2 interface to match Schedule I's compact station/HUD visual language.
- Added a darkened backdrop, charcoal station panel, amber status accent, recipe tabs, output summary, ingredient slots with live inventory counts, and a batch progress bar.
- Kept the independent V2 interaction relay, recipe definitions, inventory checks, consumption, timer, and output behavior unchanged.

## 0.2.11.5
- Attach the V2 interaction prompt on the instantiated furniture copy via an IL2CPP relay, so the callback is bound after FurnitureCreator cloning.

## 0.2.11.4
- Replaced the V2 bench interface layout groups with direct IMGUI controls for more reliable rendering after pressing E.
- Added a log entry confirming the interaction callback opened the interface.

# Changelog

## 0.2.11.3 - Interaction and performance fix
- Removed the repeating whole-scene GameObject scan that caused periodic stutters.
- Attach the independent V2 interaction prompt to the custom furniture source hierarchy before FurnitureCreator generates its placed prefab.
- No changes to the existing products, lab supplies, recipes, or shop registration.

# Changelog

## 0.2.11.0 — Independent Chemistry Set V2 production system
- Added a V2-only interaction prompt and production interface.
- Added V2-owned recipe selection, inventory requirement checks, ingredient consumption, processing timer, and output delivery.
- Removed V2 recipe registration from the vanilla Chemistry Station recipe system.
- Ingredient consumption now uses the game's PlayerInventory removal API rather than directly editing inventory slots.
- Added the Unity IMGUI assembly reference required by the V2 interface.
- The vanilla Chemistry Station and its processing components are not cloned or patched by V2.

- Replaced the clone-based Chemistry Set V2 registration with S1API FurnitureCreator.CreateBuilder().
- Built the workbench from mod-owned Unity primitives and registered it with a unique namespaced ID, independent placement footprint, collision bounds, generated icon, and placement ghost.
- Added the new item to Oscar's Store by shop name; no vanilla item definition or prefab is used or modified.
- Kept the new workbench as placeable furniture only for this step; custom production interaction and processing are not implemented yet.

## v0.2.9.3
- Disabled experimental StationItem/IngredientModule/PourableModule/GridItem Harmony runtime visual patches associated with the reported pre-menu crash.
- Kept the recipe dropdown patch, custom products/supplies/recipes, Chemistry Set V2 native buildable clone, vendor registration, and custom placement ghost.
- Temporarily disables the post-placement custom V2 exterior replacement; avoids risky runtime patching while preserving native station functionality.

## v0.2.9.2
- Fixed the missing `S1API.Items` namespace import in ChemistrySetV2Registration.cs, resolving the four CS0103 ItemManager errors.
- Updated assembly/package version to 0.2.9.2. No intended runtime behavior changes.

# Changelog

## v0.2.9.1
- Fixed IL2CPP compile ambiguity by fully qualifying HarmonyLib.Harmony in runtime patch signatures.
- No runtime behavior changes from v0.2.9.0.


## 0.2.9.0 — Chemistry Set V2 + runtime ingredient visuals
- Registers a separate purchasable Chemistry Set V2 by cloning the actual native buildable that contains the game's ChemistryStation component.
- Gives the V2 its own stainless/graphite workbench exterior and placement ghost while preserving the native ChemistryStation component and game logic.
- Finds the shop(s) that already sell the normal Chemistry Station and adds Chemistry Set V2 to those exact same shop(s), priced at $2,500.
- Installs runtime visual refresh hooks for custom lab supplies after StationItem initialization and ingredient/pourable module activation, re-hiding inherited donor meshes and ensuring custom models are visible on active drag pieces.
- Preserves existing product IDs, supply IDs, recipes, save provider, recipe dropdown and pickup scaffold.
- Source package only; build and in-game placement/mixing/purchase need verification in the user's IL2CPP runtime.

## 0.2.8.8 — Chemistry Station piece visuals
- Custom supply models are now attached to every native IngredientModule piece, rather than only the first piece's Draggable.
- Pourable supplies remain attached to their native Draggable anchor.
- This is intended to keep custom visuals with the actual objects the Chemistry Station activates and moves during mixing.
- Preserves custom item IDs, models, icons, recipes, shop registration, and the 0.2.8.7 native module interaction path.

- Keep the existing custom supply IDs, icons, primitive models, product visuals, recipes, shops, save provider, and recipe dropdown.
- Select Chemistry Station donor prefabs by querying the StationItem's native `GetModule<T>()` / `Modules` data instead of incorrectly searching child MonoBehaviours.
- Prefer `PourableModule` for Lab Solvent and `IngredientModule` for the two solid supplies, with the other native interaction type as a compatibility fallback.
- Parent each custom supply model to the native draggable ingredient piece or pourable draggable so its visible model follows the item while it is picked up and moved.
- Source-only update; compile and in-game pickup/placement still need confirmation on the local IL2CPP setup.

## 0.2.8.1 — Interaction and scale correction
- Reduced custom product presentation models to 20% of their previous authored scale.
- Reduced lab supply station models to 22% scale.
- Preserved the donor StationItem colliders instead of disabling them, restoring the native pickup / placement interaction path for Chemistry Station ingredients.
- Kept the existing item IDs, recipes, product definitions, save provider, and recipe dropdown patch unchanged.

## 0.2.8.0
- Added four mod-owned product presentation profiles for LSD, Ketamine, Heroin and Fentanyl.
- Product profiles supply distinct 3D visuals for loose, held, stored, station and functional-product contexts while retaining native interaction scaffolds.
- Added S1API-generated inventory icons from each product's loose visual.
- Preserved all product, product-kind, recipe and save-provider IDs; retained the expanded Chemistry Station recipe dropdown.
- Lab supply visuals remain custom at the Chemistry Station and in inventory icons; dedicated held models for those three ingredient items are not yet implemented.

# v0.2.7.0
- Refine Lab Solvent model with rounded shoulders, liquid window, ribbed cap, and front label.
- Refine Pressed Substrate model with individually layered sheets, darker cut edges, and side bands.
- Refine Catalyst Pack model with foil seams, crimped edges, front panel, and label details.
- Improve matching generated icons with clearer outlines and detail.
- Preserve all existing item, product, recipe, shop, and save IDs; no recipe logic changes.
- Local IL2CPP build and in-game model scale/visibility still require verification.

# v0.2.6.0
- Add unique generated UI sprites for the three fictional lab supplies.
- Add distinct primitive-based 3D visuals to each supply's cloned Chemistry Station StationItem prefab.
- Preserve native StationItem component and all existing product, ingredient, shop, recipe, and save IDs.
- No external asset bundles required. Local IL2CPP build and in-game verification still required.

# v0.2.4.5 - Move the active recipe-scroll patch into the existing file-scoped namespace; remove the duplicate using directives and second namespace declaration that caused CS1529. No product, supply, recipe, or save IDs changed.

# v0.2.4.4 - Route Chemistry Station scrolling to its active recipe-list ScrollRect via UIScreen.ChangeActiveScrollRect. Adds runtime diagnostics if the target cannot be found.

# v0.2.4.3 - Remove the conflicting Harmony alias and instantiate HarmonyLib.Harmony with a global-qualified type name.

# v0.2.4.2
- Fix Harmony type resolution by explicitly aliasing `HarmonyLib.Harmony`, avoiding collision with the `Harmony` namespace.

## v0.2.4.1 — IL2CPP namespace-independent scroll patch
- Removed the invalid compile-time `ScheduleOne.UI.Stations` type import.
- Resolve ChemistryStationInterface by runtime type name, supporting IL2CPP-prefixed and non-prefixed names without requiring a direct game UI assembly reference.
- Keep existing products, supplies, shops and recipe registration unchanged.
- Source package only: compilation and in-game behaviour must be verified against the local generated MelonLoader assemblies.

## v0.2.4 — Chemistry Station recipe scroll guard
- Add a Harmony-based guard that remembers vertical ScrollRect positions while the Chemistry Station is open.
- Restore the remembered position only when the list unexpectedly jumps back to the top after scrolling or dragging.
- Leave product, ingredient, shop, recipe and save IDs unchanged.
- Source package prepared for local IL2CPP build; in-game scroll behaviour still needs verification.

## v0.2.3 — StorableItemDefinition namespace fix
- Fully qualify the current StorableItemDefinition type to avoid the duplicate legacy S1API type name.

## v0.2.2 — StationItem runtime fix
- Create lab supplies with a cloned vanilla Ingredient StationItem prefab using the S1API builder.
- Keep recipes and shop integration unchanged.
- Requires local build and in-game verification.

## v0.2.1 — compile hotfix
- Fully qualify `S1API.Items.Storable.ItemCreator` to resolve the ambiguous legacy/current S1API type name.

# Changelog

## 0.2.0
- Added three fictional, abstract lab-supply items.
- Added four Chemistry Station recipes that output the four custom products.
- Added lab supplies to compatible Ingredient-category shops after a save loads.
- Kept all item, product, recipe, and save-provider IDs namespaced and stable.
- This release is source-only until built against the user's local Schedule I and S1API assemblies.

## 0.1.0
- Initial four custom product kinds.


## 0.2.11.17
- Reworked Chemistry Set V2 ingredient handling into bench-owned staged storage.
- Drag supplies from the GUI inventory list into the matching recipe slots; loaded supplies remain in the bench when the GUI closes.
- Added return-to-inventory controls and consume staged supplies when a batch starts.
- Reassert cursor visibility/unlocked state and S1API typing focus while the interface is open to prevent gameplay input from stealing mouse focus.
- Fixed drop handling so releasing over the second or third ingredient slot is not intercepted by the first slot.
