# MA Material Helper

Automatically generates color change menus using Modular Avatar's material control components. Create color change menus from color variation prefabs in just a few clicks, with support for simultaneous generation from multiple prefabs.

**Requirement:** [Modular Avatar](https://modular-avatar.nadena.dev/) 1.13.0 or higher (the Color Menu Creator preview needs NDMF 1.11.0 or higher, and reducing the parameter bit count needs Modular Avatar 1.19.0 or higher)

## Usage

There are two ways to create a color change menu. Color Menu Creator, which lets you compare the colors while you build the menu, is recommended.

### With Color Menu Creator (recommended)

1. Place the base outfit Prefab under your avatar, then right-click it → `Open Color Menu Creator...`
2. Drag and drop the color variation Prefabs from the Project window (multiple supported; objects in the scene work too)
3. Switch colors with the preview dropdown or ◀ ▶ and compare them on the outfit in the scene
4. If you like a color, `Swap` replaces the outfit in the scene with that Prefab
5. Click `Create Color Menu`

A "Color Menu" is created under the outfit. The window can also be opened from `Tools > Kanameliser Editor Plus > Color Menu Creator`.

| Item | Description |
| --- | --- |
| Base | The outfit placed under your avatar (a Prefab instance in the scene). The menu is created on it, and its colors become the default colors of the menu |
| Colors | The list of color variation Prefabs. The order is the menu order; drag the ≡ handle to reorder. The ★ row is the base |
| Check | Only checked colors become menu items. Unchecked colors can still be previewed and swapped. Unchecking the base row leaves out the item that selects the base color; the base color then shows when no color is selected |
| Name | The menu item name of each color. It is derived from the Prefab names by removing the parts they share, and can be edited with ✎ |
| Match | How many Renderers of the color Prefab were matched to the base. With ⚠, some of its colors are not applied |
| Preview | Shows the selected color on the base in the scene with an NDMF preview. Clicking a row also selects it |
| Swap | Replaces the base in the scene with the row's Prefab |

#### When object names differ {#name-affixes}

The objects of a color Prefab are matched to those of the base by name. When only the color Prefabs' object names carry an extra word such as the outfit name (`Hat` in the base, `Hat_Outfit` in the colors), which can happen after converting an outfit for another avatar, some objects may not be matched correctly.

When many object names of the base or of a color Prefab start or end with the same word, the word is suggested below the preview. Click it, and the word is removed from the start or end of the object names of both the base and the colors before they are matched; the Match column and the preview update right away. Only words that actually let more objects match by name are suggested. Even without ⚠ in the Match column, some objects may have been paired with another object of a similar name, so give a suggestion a try when one appears.

If no word is suggested, enter it (`Outfit` here) in "Match exclusions" in the menu's advanced settings and press Enter. While words are given, they are shown below the preview, as in "Match exclusions: Outfit".

- Separators (`_` `-` `.` space) and brackets (as in `Hat (Outfit)`) around the word go with it. Case is ignored
- Separate several words with commas
- Objects with identical names are matched first
- When the window is opened again on another outfit from the right-click menu and the list starts over, the words are cleared too

#### Using objects in the scene as colors

Objects dragged in from the Hierarchy are read as colors with the material changes made on the instance, so color tweaks that were never saved as a Prefab can go into the menu as they are.

- The menu gets the colors as they are when it is created
- Swap is not available for them: Swap replaces the Prefab asset, so the changes made on another instance cannot come along
- The base itself, objects inside it, and objects containing it (such as the avatar) cannot be used
- Left inside an avatar, they are built with it. Once the menu is created, move them out of the avatar or delete them (the window points this out)

#### How Swap works

- The swapped instance becomes an instance of the new Prefab, and is renamed to the new Prefab's name
- Added objects and components, and overrides other than materials, are kept. Material overrides on the instance would hide the new colors, so they are reverted after a confirmation
- Undo restores the previous Prefab
- An outfit nested inside an avatar Prefab cannot be swapped. Preview and menu creation still work

::: warning Swap renames the outfit
Anything that refers to the outfit by its path from the avatar root (material settings of Avatar Menu Creator for MA, hand-made animations, and so on) does not follow the rename. References from Modular Avatar components keep working.
:::

#### Menu settings

- **Texture memory**: estimate for this outfit with the checked colors in the menu. The textures of every color in the menu are included in the build, so it grows with each color; the value of the base alone is shown next to it. Computed from the size, mipmaps and format of each texture for the current build target
- **Material slots**: the material slots of this outfit, and how many of them belong to meshes whose materials the checked colors change. Counted like VRChat's Material Slots, the same as Mesh Info Display

::: warning AAO does not merge the meshes a color menu changes
Material Setter / Swap generate material replacement animations at build time, so the meshes a color menu changes are excluded from automatic merging by AAO: Avatar Optimizer's Trace and Optimize, and their slots remain after the build. The window points this out as well.

Once the menu is done, select those meshes together and merge them with the right-click `Create Merge Skinned Mesh (Exclude Object Toggle)` to reduce the load without breaking the color menu. Leave out meshes turned on and off by other means than MA Object Toggle (an animator, for instance): merging them breaks the switch. See [Merge Skinned Mesh (Color Menu Safe)](./color-menu-safe-merge) for details.
:::

- If the outfit already has a "Color Menu", it is recreated after a confirmation

The advanced settings offer:

| Item | Description |
| --- | --- |
| Method | Material Setter (default), Material Setter (All Slots), Material Swap, Material Swap (Per Object). The same methods as the right-click commands |
| Reduce the parameter bit count | Syncs the menu parameter with fewer bits than the usual 8 (Modular Avatar 1.19.0 or higher). Shows the bits needed and how many more colors fit in the chosen bit count |
| Match exclusions | Words removed from the start or end of object names before matching them. See [When object names differ](#name-affixes) |

The bits needed depend on the number of colors, the base included.

| Colors (base included) | Bits |
| --- | --- |
| 2 | 1 (a Bool, so there is nothing to reduce) |
| 3–4 | 2 |
| 5–8 | 3 |
| 9–16 | 4 |

When colors added with the right-click `Create Color Menu` no longer fit a reduced bit count, the bit count is raised automatically.

### With right-click commands only

1. Select color variation prefabs → Right-click → `Copy Color Variants` (multiple selection supported)
2. Select target outfit → Right-click → `Create Color Menu` (this item appears after copying)

![Workflow: copy the color variant prefabs, then run Create Color Menu on the outfit](/images/ma-material-helper/workflow-en.png)

If you are unsure of the steps, open `[How to Create Color Menu]` from the right-click menu at any time to review the workflow and see a list of the currently copied objects.

A "Color Menu" with numbered color variations (Color1, Color2, etc.) is automatically created. `Create Color Menu` generates Material Setter components per slot (**recommended** for most cases).

For special cases, the `Advanced` submenu (shown after copying) offers alternative generation modes:

| Command | Description |
|---|---|
| `Create Material Setter (All Slots)` | Create setters for all slots (for manual customization) |
| `Create Material Swap` | Set materials by replacement rules |
| `Create Material Swap (Per Object)` | Create individual swaps per object |

## Material Setter vs Material Swap

**Material Setter is recommended for most use cases.**

| | Material Setter | Material Swap |
|---|---|---|
| Assignment unit | Per slot | Per material name |
| Same material → different targets in one mesh | Supported | Not supported |
| Use case | Most cases | Simple configurations |

### Cases Material Swap Cannot Handle

```
Mesh A:
  Slot 0: Material X → want to change to Material Y
  Slot 1: Material X → want to change to Material Z
```

Material Swap can only replace "Material X" with one material, so both slots end up with the same result. Material Setter can specify per slot, allowing each to change to a different material.

![Changing the same material to different colors per slot: Material Setter handles it, Material Swap does not](/images/ma-material-helper/setter-vs-swap-en.png)

## Material Slot Remapping

When an outfit is converted to fit another avatar (e.g. with auto-fitting tools), a renderer's material slot order can change, so an index-based color setup ends up on the wrong slots. Add a remapping component to the converted outfit and point it at the original outfit to fix this.

![Material Slot Remapping maps the reordered slots of a converted outfit back to the original](/images/ma-material-helper/slot-remapping-en.png)

### Usage

1. Right-click the converted outfit → `Add Material Slot Remapping`
2. Set the original outfit as `Reference Prefab` → click `Generate Mapping`
3. Run `Copy Color Variants` / `Create Color Menu` as usual — generation follows the mapping so colors land on the correct slots

The mapping is generated from material references, so generate it before changing the converted outfit's materials (i.e. right after conversion).  
After generation, only the slot correspondence (indices) is stored, so changing the outfit's materials afterwards does not break the mapping.
When the same material (or an empty slot) occurs more than once, the slot order cannot be determined uniquely. A confirmation dialog and warnings identify these cases; review the estimated mapping and adjust it manually in the Inspector when needed.

## Performance Note

Material Setter / Material Swap generate material replacement animations at build time, so meshes targeted by a color change menu are excluded from automatic mesh merging by AAO: Avatar Optimizer's Trace and Optimize. The unmerged meshes cost extra draw calls.

When you can spare the effort, merge the target meshes with [Merge Skinned Mesh (Color Menu Safe)](./color-menu-safe-merge) to reduce the load without breaking the color change menu. Meshes that are toggled on/off, such as bags, should normally be left out of the merge — see the linked page for details.

## Access

Right-click in Hierarchy → `Kanameliser Editor Plus > Open Color Menu Creator... / Copy Color Variants / Create Color Menu / Advanced / [How to Create Color Menu] / Add Material Slot Remapping`

## Verbose Matching Logs

When automatic object matching does not produce the expected result, enable verbose logging to see full match decision details in the Unity console.

Toggle: `Tools > Kanameliser Editor Plus > [Settings] > Verbose Matching Logs`
