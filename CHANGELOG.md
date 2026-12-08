# Changelog / 更新履歴

🇬🇧 **English** | 🇯🇵 **日本語**

All notable changes to this project will be documented in this file.
このプロジェクトの注目すべき変更はすべてこのファイルに記録されます。

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).
フォーマットは [Keep a Changelog](https://keepachangelog.com/en/1.0.0/) に基づいており、
このプロジェクトは [Semantic Versioning](https://semver.org/spec/v2.0.0.html) に準拠しています。

## [Unreleased]

## [1.4.2] - 2026-12-08

### Fixed

- **MA Material Helper** — Projects without NDMF (Non-Destructive Modular Framework), such as world projects, no longer fail to compile with an error in Color Menu Creator (since 1.4.0).

---

### 修正

- **MA Material Helper** — ワールド用など NDMF（Non-Destructive Modular Framework）が入っていないプロジェクトで、Color Menu Creator がコンパイルエラーになっていた問題を修正しました（1.4.0 から）。

## [1.4.1] - 2026-12-08

### Added

- **MA Material Helper** — Color Menu Creator can now ignore words at the start or end of object names when matching the color Prefabs to the base (`Match exclusions`). Use it when only the color Prefabs' object names carry an extra word such as the outfit name (`Hat_Outfit` for `Hat`), which could leave objects unmatched or matched to the wrong mesh. Words that would let more objects match by name are suggested.

---

### 追加

- **MA Material Helper** — Color Menu Creator で、オブジェクト名の先頭や末尾に付いた語を取り除いてから、色違いの Prefab とベースを対応付けられるようにしました（「マッチング除外」）。色違いの Prefab のオブジェクト名にだけ衣装名などの語が付いていて（`Hat` に対して `Hat_Outfit` など）、オブジェクトが対応付けられなかったり、別のメッシュに対応付けられたりするときに使います。取り除くと名前が一致するオブジェクトが増える語は、候補として表示します。

## [1.4.0] - 2026-12-06

### Added

- **MA Material Helper** — Added **Color Menu Creator**, a window that builds a color change menu from color variation Prefabs. Drop the Prefabs in, compare them on the outfit in the scene with an NDMF preview, `Swap` the outfit to the color you like, and create the menu.
  - Open it by right-clicking the outfit → `Open Color Menu Creator...`, or from `Tools > Kanameliser Editor Plus > Color Menu Creator`
  - Menu item names are derived from the Prefab names and can be edited; drag the rows to set the menu order
  - Only checked colors go into the menu; unchecked ones can still be previewed and swapped. The base row's check adds an item that selects the base color
  - Objects in the scene can be colors too, read with the material changes made on the instance (Swap is not available for them)
  - Shows the estimated texture memory of the outfit with the checked colors next to the base alone, and the outfit's material slots including those of the meshes the menu changes. Since AAO: Avatar Optimizer does not merge those meshes automatically, the window suggests merging them with `Create Merge Skinned Mesh (Exclude Object Toggle)`
  - The menu parameter can be synced with fewer bits than the usual 8 (Modular Avatar 1.19.0 or later); the window shows the bits needed and how many more colors fit
- **MA Menu Group Converter** — Added `Convert to MA Menu Group` and `Convert to MA Menu Item (Submenu)` to the ⋮ menu of the MA Menu Item and MA Menu Group components. They swap a submenu built from child objects for an MA Menu Group, which lists the same items directly in the parent menu, and back. The source object override and the component's place are kept.

### Changed

- **MA Material Helper** — `[How to Create Color Menu]` now also explains Color Menu Creator.
- **MA Material Helper** — When colors added with `Create Color Menu` (or the Material Swap commands) no longer fit a menu whose parameter bit count was reduced, the bit count is raised.

---

### 追加

- **MA Material Helper** — 色違いの Prefab から色変更メニューを作るウィンドウ **Color Menu Creator** を追加しました。Prefab をドラッグ＆ドロップし、シーン上の衣装で NDMF プレビューを使って色を見比べ、気に入った色に `Swap` で入れ替えてからメニューを作成できます。
  - 衣装を右クリック → `Open Color Menu Creator...`、または `Tools > Kanameliser Editor Plus > Color Menu Creator` から開けます
  - メニュー項目の名前は Prefab 名から自動で付き、編集できます。行をドラッグしてメニューの順番を変えられます
  - チェックした色だけがメニューに入ります。チェックを外した色もプレビューと Swap には使えます。ベースの行をチェックすると、ベースの色を選ぶ項目も作られます
  - シーン上のオブジェクトも色として使え、インスタンスでのマテリアルの変更も含めて読み取ります（Swap は使えません）
  - チェックした色を入れたときの、この衣装のテクスチャメモリの見積もりをベースだけの場合と並べて表示し、マテリアルスロット数とそのうち色変更の対象の分も表示します。色変更の対象のメッシュは AAO: Avatar Optimizer で自動統合されないため、`Create Merge Skinned Mesh (Exclude Object Toggle)` での統合を案内します
  - メニューのパラメーターを、通常の 8 ビットより少ないビット数で同期できます（Modular Avatar 1.19.0 以上）。必要なビット数と、あと何色追加できるかが表示されます
- **MA Menu Group Converter** — MA Menu Item と MA Menu Group のコンポーネントの ⋮ メニューに `Convert to MA Menu Group`／`Convert to MA Menu Item (Submenu)` を追加しました。子オブジェクトから作るサブメニューと、同じ項目を親メニューにそのまま並べる MA Menu Group を相互に変換します。引用元オブジェクトとコンポーネントの位置は引き継ぎます。

### 変更

- **MA Material Helper** — `[How to Create Color Menu]` に Color Menu Creator の説明を追加しました。
- **MA Material Helper** — パラメーターのビット数を減らしたメニューに `Create Color Menu`（または Material Swap の各コマンド）で色を足して収まらなくなった場合、ビット数を自動で上げるようにしました。

## [1.3.0] - 2026-11-03

### Added

- **Open Imported Folder** — After a .unitypackage import, the Project window now opens the folder the import added, ignoring files that went into folders which existed before the import (a shop's shared folder, for instance). Can be turned off from `Tools > Kanameliser Editor Plus > [Settings] > Open Imported Folder`.

---

### 追加

- **Open Imported Folder** — unitypackage のインポート後、インポートされたフォルダーを Project ウィンドウで自動的に開くようにしました。ショップ共通の素材フォルダーのように、インポート前からあるフォルダーへ入ったファイルは無視してフォルダーを決めます。`Tools > Kanameliser Editor Plus > [Settings] > Open Imported Folder` でオフにできます。

## [1.2.1] - 2026-09-25

### Added

- **Component Copier** — The report after applying and the diff check now list references that point outside of the target's avatar (**Refers outside the avatar**), such as a reference to the source's avatar that is kept because it has no counterpart. Each one names the avatar or asset the object is in and selects it on a click.

---

### 追加

- **Component Copier** — コピー後の検証結果と差分チェックで、コピー先のアバターの外を指している参照（対応先がなくそのまま残った、コピー元のアバターへの参照など）を **アバターの外を参照** として表示するようにしました。参照先があるアバターやアセットを示し、クリックで選択できます。

## [1.2.0] - 2026-09-25

### Added

- **Component Copier** — Added a `⇅` button that swaps the source and the target
- **Component Copier** — Added **Copy to the other side**, which copies the components of one side of an outfit or avatar to the other side of the same hierarchy.
  - Objects are paired by the side marker of their name (`_L` / `_R`, `Left` / `Right`, `左` / `右`) or by their humanoid bone, and missing objects are created under the flipped name
  - Positions and rotations are mirrored across the middle of the avatar, and the side of Contact tags, the Parameter of PhysBones and Contact Receivers, the Collider to Remap of MA Global Colliders, and the bone of MA Bone Proxies is flipped
  - Values that depend on the bone axes (PhysBone Limit Rotation, some constraint offsets, frozen axes) are copied as is and listed in the pre-check
- **Component Copier** — Added **Copy to Other Side** to the right-click menu of component headers (the Transform's included) and of objects in the Hierarchy. A small window copies that one object's Transform (mirrored) and components to the matching object on the other side, and creates it below the other side's parent when there is none.

### Fixed

- **Component Copier** — Copying onto a Prefab instance no longer leaves overrides on values that end up equal to the Prefab, such as a reference redirected to the object the Prefab already points at.
- **Component Copier** — A reference to the avatar root itself (e.g. a constraint that follows the avatar) no longer shows a raw localization key in the Mapping section.
- **Component Copier** — When an avatar root sits inside another avatar, references to the avatar around the source were redirected as if the inner one was an avatar of its own. The outermost avatar root counts now, as it does for NDMF.
- **Component Copier** — A target that is moved into the source (or the source into the target) in the Hierarchy after it was picked is no longer copied to; the window now warns about it as when it is picked that way.
- **Component Copier** — An existing component is no longer skipped as identical while a reference that the copy clears still points at an object named "None", or while a difference comes after 50 or more such references.
- **Component Copier** — Changing the target, the source or **Copy to the other side** now also resets objects set to **Pick an existing object**. They used to stay listed among the objects that need a counterpart instead of under **To be created**.
- **Component Copier** — A nested Prefab added to the target now follows the source instance's overrides: objects and components removed there are removed from the new instance, and a renamed object is found under its new name instead of being created a second time next to the Prefab's own.
- **Component Copier** — Components on same-name sibling objects (two `Chain` below one bone, ...) can now be checked apart. They used to share one checkbox state and one status label.
- **Component Copier** — A reference to an object or component that the copy creates is no longer taken for "None" when the existing component's reference is empty, which skipped the component as identical and left the reference unset.
- **Component Copier** — **Replace** now removes components in dependency order, and a component that another one requires is planned as an overwrite and shown as such before applying; the number of removed components is reported correctly.
- **Component Copier** — A component that Unity adds automatically to satisfy a RequireComponent is now reused when it is also copied, instead of failing to add or being duplicated.
- **Component Copier** — When two components of one type had been added to a source Prefab instance and only the second was selected, both copies ended up on one component of the new instance. Each now gets a component of its own, in the source's order.
- **Component Copier** — A component held back by **Skip the component** no longer stays in a nested Prefab that is added; it is removed from the new instance like an unchecked component, and reported when another component requires it.
- **Component Copier** — A mirror copy now mirrors MA Mesh Settings bounds as a whole: the new bounds enclose the mirror image of the original ones, so a root bone with different axes on the other side no longer cuts them off.
- **Component Copier** — Applying a plan whose objects were deleted in the meantime no longer stops halfway; the window refreshes the plan and asks to apply again, and an unexpected error reverts the partial copy.
- **Component Copier** — A search pattern that takes too long no longer freezes the window; the search is cut off and the pattern is marked until it is changed.
- **Component Copier** — A nested Prefab that the target lacks is no longer added as a whole once an object inside it is mapped by hand: that object goes to its counterpart, and the other objects are created one by one as needed. The whole Prefab used to be added, and the mapping was ignored.
- **Component Copier** — Mirrored Transform copies now account for negative parent scales and rotated child axes under non-uniform scales, preserving the mirrored rotation and world size when updating or creating a counterpart. The rest rotation of constraints is mirrored the same way.

---

### 追加

- **Component Copier** — コピー元とコピー先を入れ替える `⇅` ボタンを追加
- **Component Copier** — **反対側へコピー** を追加。衣装やアバターの片側のコンポーネントを、同じ階層の反対側へコピーします。
  - オブジェクトは名前の左右表記（`_L` / `_R`、`Left` / `Right`、`左` / `右`）または Humanoid ボーンで対応付け、足りないオブジェクトは反転した名前で作成します
  - 位置と回転はアバターの中心を基準に左右反転し、Contact のタグ、PhysBone と Contact Receiver の Parameter、MA Global Collider の上書き対象のコライダー、MA Bone Proxy の追従先は左右を入れ替えます
  - ボーンの軸に依存する値（PhysBone の Limit Rotation、一部の Constraint のオフセット、固定する軸）はそのままコピーし、適用前チェックに一覧表示します
- **Component Copier** — コンポーネントヘッダー（Transform を含む）と Hierarchy の右クリックメニューに **Copy to Other Side** を追加。小さなウィンドウで、そのオブジェクト 1 つの Transform（左右反転）とコンポーネントを、反対側の対応するオブジェクトへコピーします。反対側にない場合は、反対側の親の下に作成します。

### 修正

- **Component Copier** — Prefab インスタンスへコピーしたとき、Prefab と同じ値に戻った項目（Prefab がもともと指しているオブジェクトへ置き換えた参照など）がオーバーライドとして残らないようにしました。
- **Component Copier** — アバターのルート自体への参照（アバターに追従する Constraint など）があると、対応付けセクションに翻訳前のキーがそのまま表示される問題を修正しました。
- **Component Copier** — アバターの中に別のアバタールートが入れ子になっているとき、コピー元の周囲のアバターへの参照を、内側のアバタールートを独立したアバターとみなして置き換えていた問題を修正しました。NDMF と同じく、いちばん外側のアバタールートを基準にします。
- **Component Copier** — コピー先を指定したあとに Hierarchy でコピー元の中へ移動した（またはコピー元をコピー先の中へ移動した）場合に、そのままコピーできてしまう問題を修正しました。最初からその配置で指定したときと同じく警告します。
- **Component Copier** — コピーで空になる参照が「None」という名前のオブジェクトを指しているときや、そうした参照が 50 個以上あり、その後ろに差分があるときに、既存のコンポーネントが「同一」としてスキップされる問題を修正しました。
- **Component Copier** — **既存のオブジェクトを指定** にしたオブジェクトが、コピー先・コピー元・**反対側へコピー** を切り替えたあとも元に戻らず、**作成予定** ではなく対応先が必要なオブジェクトとして表示され続ける問題を修正しました。
- **Component Copier** — コピー先に追加されるネストされた Prefab が、コピー元インスタンスのオーバーライドに従うようになりました。コピー元で削除したオブジェクトやコンポーネントは新しいインスタンスからも削除し、改名したオブジェクトは Prefab 側の名前のものと二重に作らず、新しい名前で引き継ぎます。
- **Component Copier** — 同名の兄弟オブジェクト（1 つのボーンの下に `Chain` が 2 つある場合など）にあるコンポーネントを、別々にチェックできるようになりました。以前はチェック状態とステータス表示が連動していました。
- **Component Copier** — コピーで作成されるオブジェクトやコンポーネントへの参照が、コピー先の既存コンポーネントで空のとき「None と同じ」とみなされ、コンポーネントが「同一」としてスキップされて参照が設定されない問題を修正しました。
- **Component Copier** — **置き換え** がコンポーネントを依存関係の順に削除するようになりました。ほかのコンポーネントに必要とされていて削除できないものは、適用前に上書きとして表示したうえでその場で上書きします。削除件数の報告も正しくなりました。
- **Component Copier** — RequireComponent のために Unity が自動追加したコンポーネントを、それもコピー対象のときは再利用するようにしました。以前は追加に失敗するか重複していました。
- **Component Copier** — コピー元の Prefab インスタンスに同じ型のコンポーネントを 2 つ追加し、2 つめだけを選択してコピーすると、新しいインスタンスでは両方が 1 つのコンポーネントに書き込まれていました。それぞれ別のコンポーネントへ、コピー元の順で書き込むようにしました。
- **Component Copier** — **コンポーネントごとスキップ** で保留されたコンポーネントが、追加されるネストされた Prefab の中に残らないようにしました。チェックを外したコンポーネントと同様に新しいインスタンスから削除し、ほかのコンポーネントに必要とされていて削除できない場合は報告します。
- **Component Copier** — **反対側へコピー** で MA Mesh Settings の Bounds を箱ごと反転するようにしました。新しい Bounds は元の Bounds の鏡像を包含するので、反対側のボーンの軸が異なるときに切り詰められる問題を修正しました。
- **Component Copier** — 適用までの間にオブジェクトが削除されていた計画を適用しても途中で止まらないようにしました。計画を更新して再適用を促し、想定外のエラー時は途中までのコピーを元に戻します。
- **Component Copier** — 時間のかかりすぎる検索パターンでウィンドウが固まらないようにしました。検索を打ち切り、パターンを変更するまで警告表示します。
- **Component Copier** — コピー先にないネストされた Prefab の中のオブジェクトに手動で対応先を指定したとき、Prefab ごと追加せず、そのオブジェクトは指定した対応先へ、ほかのオブジェクトは必要に応じて 1 つずつ作成するようにしました。以前は指定を無視して、Prefab ごと追加していました。
- **Component Copier** — Transform の左右反転で、親の負のスケールと非均等スケール下の子の回転を考慮するようにしました。対応先の更新時・新規作成時ともに、反転した回転とワールド空間の大きさを保ちます。Constraint の静止時の回転（Rotation At Rest）も同じように反転します。

## [1.1.0] - 2026-09-22

### Added

- **Component Copier** (`Tools > Kanameliser Editor Plus > Component Copier`) — Copies components (PhysBone, Contact, Constraint, Modular Avatar, ...) from one outfit or avatar to another, and redirects the references inside them (bones, colliders, constraint sources, ...) to the corresponding objects of the target. Also opens from the right-click menu of a Hierarchy object, a Prefab asset, or a component header.
  - Objects are matched by path, name, and a humanoid bone dictionary. Similar-name matches are only suggested, and every match can be corrected by hand
  - Components are listed by type or by object, with presets (PhysBone / Contact / Constraint / MA / other tools), a search box that accepts regular expressions, and per-component selection
  - Prefabs and empty objects missing in the target are added. References to the avatar around the source are redirected to the avatar around the target, and Modular Avatar's path-based references are rewritten along with the object
  - Existing components can be overwritten, duplicated, skipped, or replaced. Components with a reference that cannot be redirected are copied with it cleared, or skipped as a whole until the object is mapped
  - A pre-check lists what will happen, a diff check verifies the result (or compares two hierarchies without copying), and everything reverts with a single Undo

---

### 追加

- **Component Copier**（`Tools > Kanameliser Editor Plus > Component Copier`）— 衣装やアバターのコンポーネント（PhysBone、Contact、Constraint、Modular Avatar など）を別の衣装やアバターへコピーし、コンポーネント内の参照（ボーン、コライダー、Constraint のソースなど）をコピー先の対応するオブジェクトへ置き換えます。Hierarchy のオブジェクト、Prefab アセット、コンポーネントヘッダーの右クリックからも開けます。
  - オブジェクトはパス、名前、Humanoid ボーン辞書で対応付けます。類似名による対応は候補として表示するだけで、すべての対応は手動で補正できます
  - コンポーネントは種類別またはオブジェクト別に一覧表示され、プリセット（PhysBone / Contact / Constraint / MA / その他のツール）、正規表現も使える検索、個別選択で絞り込めます
  - コピー先にない Prefab や空のオブジェクトは追加します。コピー元のアバターへの参照はコピー先のアバターの対応するオブジェクトへ置き換え、Modular Avatar のパスによる参照もオブジェクトと一緒に書き換えます
  - 既存のコンポーネントは、上書き、追加、スキップ、置き換えから選べます。置き換えられない参照を持つコンポーネントは、参照を None にしてコピーするか、対応先を指定するまでコンポーネントごとスキップするかを選べます
  - 適用前チェックで何が起きるかを一覧表示し、差分チェックで結果を検証できます（コピーせずに 2 つの階層を比較するだけの使い方もできます）。1 回の Undo ですべて元に戻せます

## [1.0.1] - 2026-08-14

### Fixed

- **Merge Skinned Mesh (Color Menu Safe)** — Renderers driven by a Cloth component are now excluded from the merge sources in all three commands. AAO does not merge cloth-driven renderers, so including one made the build fail. Excluded renderers are listed in the console log.

---

### 修正

- **Merge Skinned Mesh (Color Menu Safe)** — Cloth コンポーネントで動くレンダラーを、3 つのコマンドすべてで統合対象から除外するようにしました。AAO は Cloth 付きレンダラーを統合せず、含めるとビルドがエラーになるためです。除外されたレンダラーはコンソールログで確認できます。

## [1.0.0] - 2026-08-09

First stable release. This entry consolidates the changes from 1.0.0-beta.1 through 1.0.0-beta.3.

### Added

- **Documentation site** — Launched the official documentation site at [https://kxn4t.github.io/kanameliser-editor-plus/](https://kxn4t.github.io/kanameliser-editor-plus/) (available in Japanese and English). It provides getting-started and per-feature guides; explanations and screenshots are still being expanded.
- **Multi-language support (NDMF localization)** — Component Manager, MA Material Helper dialogs and the guide window, AO Bounds Setter, and the Material Slot Remapping Inspector are now available in Japanese, Korean, Simplified Chinese, and Traditional Chinese. The language follows NDMF's shared language preference and can be switched from the language selector shown in each window (requires NDMF 1.11.0+). Without NDMF, the UI remains in English. The documentation site remains English/Japanese only.
- **MA Material Helper: Material Slot Remapping** — Added a `Kanameliser Editor Plus > Add Material Slot Remapping` component (Hierarchy right-click). Use it when an outfit conversion (e.g. auto-fitting tools) reorders a renderer's material slots and Material Setter/Swap color changes no longer land correctly. It maps the converted outfit's material slots back to the original (reference) outfit's slots, so Material Setter/Swap color changes apply to the correct slots even when the conversion shifted the slot order.
- **MA Material Helper: `[How to Create Color Menu]` guide window** — Added a guide item to the Hierarchy right-click menu. It opens a window explaining the two-step workflow, with a live status and a list of the currently copied objects.
- **MA Material Helper: Verbose Matching Logs toggle** — Added a menu toggle at `Tools > Kanameliser Editor Plus > [Settings] > Verbose Matching Logs` to enable detailed matching diagnostics in the console.
- **Merge Skinned Mesh (Color Menu Safe)** — Added Hierarchy right-click commands that create an AAO Merge Skinned Mesh without breaking color change menus (shown when both AAO: Avatar Optimizer 1.8.0+ and Modular Avatar 1.13.0+ are installed). They analyze MA Material Setter / Material Swap components in the avatar: materials whose color changes would leak into other meshes after slot merging are automatically excluded, while materials changed uniformly across all merged slots stay merged, so color change menus keep working after the merge while preserving as much draw call reduction as possible.
  - `Create Merge Skinned Mesh (Color Menu Safe)` — merges the selected renderers
  - `Create Merge Skinned Mesh (Exclude Object Toggle)` — merges the selected renderers excluding any targeted (directly or via an ancestor) by an MA Object Toggle in the avatar
  - `Create Merge Skinned Mesh (From Object Toggle)` — shown when right-clicking an object with an MA Object Toggle; merges the renderers under the toggle's targets grouped by the ON/OFF state each entry sets, and automatically adds the merged object to the toggle when no toggled subtree contains it, so the toggle keeps working. Renderers targeted by a different Object Toggle are excluded automatically
  - The `[How to Create Color Menu]` guide window and the docs explain the recommended workflow — build color menus and toggles first, then merge with these commands — and note that color-changed meshes are not auto-merged by AAO's Trace and Optimize
- **FBX Settings Copier** — Copy & paste FBX import settings between FBX assets from the Project window right-click menu (`Kanameliser Editor Plus > Copy FBX Settings / Paste FBX Settings`). Copies Model tab settings (including Legacy Blend Shape Normals), basic Rig settings (Animation Type, Avatar Definition, Skin Weights, Optimize Bones / Optimize Game Objects), and Materials tab settings including Remapped Materials. Remaps are applied only to material names that exist on the target; animation clip definitions and Humanoid bone mappings are not copied. Pasting to multiple FBX files at once is supported, and files whose settings already match are skipped without reimporting.
- **Mesh Info Display: Particle system info** — When the selection contains particle systems or Trail/Line renderers, the Mesh Info display now shows a separate section below the mesh counts: `Particle Systems` (component count), `Particle Slots` (material slots used by particle systems; trails use a second slot), and `Trail/Line Slots` (material slots used by Trail/Line renderers). These renderers consume Material Slots in VRChat's avatar performance rank separately from Mesh/Skinned Mesh Renderers, so they are shown apart from the mesh-based counts, which keep their meaning; the rank's actual Material Slots value is the sum of `Material Slots` and the new slot counts. The section can be toggled via `Tools > Kanameliser Editor Plus > [Settings] > Show Particle Info Display`.

### Changed

- **MA Material Helper: Clearer Hierarchy context menu naming** — Renamed `Copy Material Setup` to `Copy Color Variants` and `Create Material Setter` to `Create Color Menu`, so the commands describe the color-menu workflow instead of internal component names and are no longer confusable with `Copy Materials`. The `[Optional]` variants and Material Swap commands moved into an `Advanced` submenu.
- **Component Manager: Migrated to UI Toolkit** — The window UI was rebuilt with Unity's UI Toolkit. Filters, select-all checkboxes, column resizing, hierarchy selection, and the deletion flow all work the same as before, with a slightly cleaner layout.
- **AO Bounds Setter: Transform selector fully migrated to UI Toolkit** — The remaining IMGUI code (Esc key handling) in the Transform selector popup was replaced with a UI Toolkit event callback. Closing with the Esc key works the same as before.

### Removed

- **Missing BlendShape Inserter** — Removed from Kanameliser Editor Plus. Please use [Zatools' Missing BlendShape Inserter](https://zatools.kb10uy.dev/editor-extension/missing-blendshape-inserter/) instead.

### Fixed

- **Component Manager**
  - Fixed an issue where closing the deletion confirmation dialog with the Esc key or the close (×) button would execute the deletion instead of cancelling it. The dialog buttons and the confirmation message were corrected
  - Fixed a "Mismatched LayoutGroup" error in the console when switching the target object
  - Components that fail to delete (e.g. non-added components on a Prefab instance) no longer abort the remaining deletions; failures are now reported together after the operation completes
  - Component Manager UI exceptions are no longer swallowed by helper methods; they now reach Unity's console, while `ExitGUIException` continues to propagate correctly
  - The window now follows hierarchy changes and undo/redo, so the list no longer goes stale when components are added or removed outside the window (stale rows could previously be checked but were silently skipped on deletion)
  - When a component and another component that requires it (`RequireComponent`) are deleted together, the dependent is now removed first so both are deleted regardless of order; components that still cannot be deleted are reported instead of being silently left behind
- **MA Material Helper**
  - Fixed an issue where a Material Swap limitation warning detected in one group could be overwritten and lost when later groups had no conflicts
  - Cleanup on failure (no matching objects) now uses Undo-compatible deletion, preventing broken Undo history after a failed generation
  - Raised the hierarchy scan depth limit from 10 to 32 so deeply nested meshes (e.g. under avatar bones) are no longer skipped, and a warning is now logged when the limit is reached
- **Mesh Info**
  - Fixed Material Slots being double-counted when a parent and its child were selected at the same time
- **AO Bounds Setter**
  - Fixed a MissingReferenceException that could abort Apply (and row clicks) when a listed object was deleted before applying
  - Fixed the Transform selector popup remaining open as an unclosable window; it now closes on focus loss and with the Esc key

---

初の安定版リリースです。この項目は 1.0.0-beta.1 〜 1.0.0-beta.3 の変更をまとめたものです。

### 追加

- **ドキュメントサイト** — 公式ドキュメントサイト [https://kxn4t.github.io/kanameliser-editor-plus/](https://kxn4t.github.io/kanameliser-editor-plus/) を公開しました（日本語・英語対応）。導入手順と各機能の使い方を掲載しています。説明やスクリーンショットは今後も拡充していく予定です。
- **多言語対応（NDMF ローカライズ）** — Component Manager、MA Material Helper のダイアログとガイドウィンドウ、AO Bounds Setter、Material Slot Remapping の Inspector が日本語・韓国語・簡体字中国語・繁体字中国語の表示に対応しました。言語は NDMF 共通の言語設定に従い、各ウィンドウの言語セレクターから切り替えできます（NDMF 1.11.0 以上が必要）。NDMF がない環境では英語表示になります。ドキュメントサイトは英語・日本語のみです。
- **MA Material Helper: Material Slot Remapping** — `Kanameliser Editor Plus > Add Material Slot Remapping`（ヒエラルキー右クリック）コンポーネントを追加。もちふぃった～等で変換を行った際にマテリアルスロット順が変わってしまい、Material Setter/Swap の色変更がうまく行かないときに使用します。変換後の衣装のマテリアルスロットを元（参照）衣装のスロットに対応付けることで、変換でスロット順がずれていても Material Setter/Swap の色変更が正しいスロットに適用されるようにします。
- **MA Material Helper: `[How to Create Color Menu]` ガイドウィンドウ** — ヒエラルキー右クリックメニューにガイド項目を追加。2 ステップの作成手順の説明と、コピー済みオブジェクトの状態・一覧をリアルタイム表示するウィンドウが開きます。
- **MA Material Helper: 詳細マッチングログのトグル** — `Tools > Kanameliser Editor Plus > [Settings] > Verbose Matching Logs` にデバッグ用ログのトグルを追加。有効にするとマッチング判定の詳細情報をコンソールに出力します。
- **Merge Skinned Mesh (Color Menu Safe)** — 色変更メニューを壊さずに AAO の Merge Skinned Mesh を作成するコマンド群をヒエラルキー右クリックメニューに追加しました（AAO: Avatar Optimizer 1.8.0 以上と Modular Avatar 1.13.0 以上の両方がある場合に表示）。アバター内の MA Material Setter/Swap を解析し、スロット統合すると色変更が他のメッシュへ波及するマテリアルだけを自動で統合対象から除外します。全スロットが同じように変更されるマテリアルは統合されたままになるため、色変更メニューを壊さずにドローコール削減効果を最大限維持できます。
  - `Create Merge Skinned Mesh (Color Menu Safe)` — 選択したメッシュを統合します
  - `Create Merge Skinned Mesh (Exclude Object Toggle)` — 選択したメッシュのうち、アバター内の MA Object Toggle の対象（配下を含む）を自動で除外して統合します
  - `Create Merge Skinned Mesh (From Object Toggle)`（MA Object Toggle が付いたオブジェクトを右クリックで表示）— トグル対象のメッシュを ON/OFF 設定ごとに統合し、トグルが統合オブジェクトに届かない場合は自動でトグルの対象に追加します。別の Object Toggle の対象になっているメッシュは自動で統合から除外されます
  - `[How to Create Color Menu]` ガイドウィンドウとドキュメントに、メニュー類を作り終えてからこれらのコマンドで統合する推奨ワークフローの手順と、色変更対象のメッシュが AAO の Trace and Optimize では自動統合されないことの案内を追加しました
- **FBX Settings Copier** — Project ウィンドウの FBX 右クリックメニュー（`Kanameliser Editor Plus > Copy FBX Settings / Paste FBX Settings`）で FBX アセット間のインポート設定をコピー & ペーストできるようになりました。Model タブの全設定（Legacy Blend Shape Normals を含む）、Rig タブの基本設定（Animation Type、Avatar Definition、Skin Weights、Optimize Bones / Optimize Game Objects）、Materials タブの Remapped Materials を含む設定をコピーします。リマップはターゲットに同名のマテリアルが存在する場合のみ適用され、Animation タブのクリップと Humanoid のボーンマッピングはコピーされません。複数 FBX への一括ペーストに対応し、設定に差分のないファイルは再インポートせずスキップします。
- **Mesh Info Display: パーティクルシステム情報** — 選択中のオブジェクトにパーティクルシステムや Trail/Line レンダラーが含まれる場合、メッシュ情報の下に別セクションとして `Particle Systems`（コンポーネント数）、`Particle Slots`（パーティクルが消費するマテリアルスロット数。Trails 有効時は 2 スロット）、`Trail/Line Slots`（Trail/Line レンダラーが消費するマテリアルスロット数）を表示するようになりました。これらは Mesh/Skinned Mesh Renderer とは別枠で VRChat のパフォーマンスランクの Material Slots を消費するため、既存のメッシュ系カウントの意味は変えずに分けて表示します（ランク上の実際の Material Slots は既存の `Material Slots` と追加スロットの合計です）。表示は `Tools > Kanameliser Editor Plus > [Settings] > Show Particle Info Display` でオンオフできます。

### 変更

- **MA Material Helper: 右クリックメニュー名の見直し** — `Copy Material Setup` を `Copy Color Variants` に、`Create Material Setter` を `Create Color Menu` に名称変更しました。コマンド名が内部コンポーネント名ではなく「色変更メニューを作る」という目的を表すようになり、`Copy Materials` とも混同しにくくなりました。あわせて `[Optional]` 系と Material Swap 系のコマンドは `Advanced` サブメニューに移動しました。
- **Component Manager: UI Toolkit へ移行** — ウィンドウ UI を Unity の UI Toolkit で再構築しました。フィルター・全選択チェックボックス・列リサイズ・Hierarchy 選択・削除フローの動作は変わらず、レイアウトが少しすっきりしました。
- **AO Bounds Setter: Transform セレクターを UI Toolkit へ完全移行** — Transform セレクターのポップアップに残っていた IMGUI コード（Esc キー処理）を UI Toolkit のイベントコールバックに置き換えました。Esc キーで閉じる動作は変わりません。

### 削除

- **Missing BlendShape Inserter** — Kanameliser Editor Plus から削除しました。同等機能については、[Zatools 版 Missing BlendShape Inserter](https://zatools.kb10uy.dev/editor-extension/missing-blendshape-inserter/) をご利用ください。

### 修正

- **Component Manager**
  - 削除確認ダイアログを Esc キーや閉じる（×）ボタンで閉じると、キャンセルではなく削除が実行されてしまう問題を修正。ダイアログのボタンと確認メッセージを修正しました
  - ターゲットオブジェクトを差し替えた際にコンソールに「Mismatched LayoutGroup」エラーが出る問題を修正
  - 削除に失敗するコンポーネント（Prefab インスタンス上の非追加コンポーネント等）があっても残りの削除が中断されないように修正。失敗した項目は処理完了後にまとめて通知するようにしました
  - Component Manager の UI 補助メソッドで例外を握り潰さないようにし、Unity のコンソールへ表出するように修正
  - ウィンドウがヒエラルキーの変更や Undo/Redo に追従するようになり、ウィンドウ外でコンポーネントを追加・削除しても一覧が古いまま残らないように修正（以前は古い行にチェックを入れても削除時に黙ってスキップされていました）
  - コンポーネントとそれを必要とするコンポーネント（`RequireComponent`）を同時に削除した際、依存する側を先に削除することで順序に関係なく両方削除されるように修正。それでも削除できないコンポーネントは黙って残さず通知するようにしました
- **MA Material Helper**
  - あるグループで検出された Material Swap 制限の警告が、後続グループに競合がない場合に上書きされて消えてしまう問題を修正
  - 失敗時（マッチ 0 件）のクリーンアップを Undo 対応の削除に変更し、生成失敗後に Undo 履歴が壊れる問題を修正
  - 階層スキャンの深さ上限を 10 から 32 に引き上げ、深い階層のメッシュ（アバターのボーン下など）が漏れる問題を修正。上限到達時には警告を出力するようにしました
- **Mesh Info**
  - 親とその子を同時に選択した際に Material Slots が二重カウントされる問題を修正
- **AO Bounds Setter**
  - リスト表示後に対象オブジェクトが削除されると、Apply（および行クリック）が MissingReferenceException で中断する問題を修正
  - Transform セレクターのポップアップが閉じられないウィンドウとして残ってしまう問題を修正。フォーカスを失ったときと Esc キーで閉じるようにしました

## [0.5.0] - 2026-04-23

### Improved

- **MA Material Helper / Material Copier: Object Matching Algorithm** — Exact name matches work the same as before. When no exact match is found, the algorithm now tries score-based similar-name matching as a last resort, so color variants and numbered duplicates can be matched where possible
  - **Color variants** — `Ribbon_blue` ↔ `Ribbon_red`, `Kutsu kuro` ↔ `Kutsu shiro`, `top-blue` ↔ `top-red`
  - **Numbered/versioned duplicates** — `Body_01` ↔ `Body_02`, `Skirt (1)` ↔ `Skirt (2)`, `Hair.001` ↔ `Hair.002`
  - **Same-name disambiguation** — When multiple objects share the same name (e.g., `Mesh` under `Jacket/`, `Skirt/`, `Boots/`), parent hierarchy similarity is used to match them correctly

---

### 改善

- **MA Material Helper / Material Copier: オブジェクトマッチングアルゴリズム** — 名前が完全一致するものは従来通りにマッチング。完全一致が見つからない場合に、最終手段としてスコアリングに基づく類似名マッチングを試みるようになり、色違いや番号違いもなるべく自動的に対応付けされるように改善しました
  - **色違い** — `Ribbon_blue` ↔ `Ribbon_red`、`Kutsu kuro` ↔ `Kutsu shiro`、`top-blue` ↔ `top-red`
  - **番号・バージョン違い** — `Body_01` ↔ `Body_02`、`Skirt (1)` ↔ `Skirt (2)`、`Hair.001` ↔ `Hair.002`
  - **同名オブジェクトの振り分け** — `Jacket/Mesh`・`Skirt/Mesh`・`Boots/Mesh`のように同じ名前のオブジェクトが複数ある場合、親の階層構造の類似度で正しく対応付けるように改善

## [0.4.1] - 2025-10-19

### Added

- **MA Material Helper: Material Swap Limitation Detection**
  - Added automatic detection of Material Swap limitations
  - Detects when the same material in a mesh needs to be swapped to different materials in different slots
  - User can choose to continue with Material Swap or cancel to use Material Setter instead
  - Cancel option uses Undo to cleanly remove all created objects

### Fixed

- **MA Material Helper: Fixed Parameter Name Conflicts in Multiple Color Menus**
  - Fixed issue where creating Material Setter/Swap menus on multiple objects would cause parameter conflicts
    - Now allows independent color changes on multiple objects
  - Sub-menus within the same Color Menu now share the same parameter
    - Now allows mixing Material Setter and Material Swap changes simultaneously
  - When adding to an existing Color Menu, the most commonly used parameter is now reused

---

### 追加

- **MA Material Helper: Material Swap制限の自動検出**
  - Material Swapの制限を自動検出する機能を追加
  - 同じメッシュ内の同じマテリアルを異なるスロットで別のマテリアルに変更しようとする場合を検出
  - ユーザーはMaterial Swapを続行するか、キャンセルしてMaterial Setterを使用するか選択可能
  - キャンセルした場合はUndoを使用してすべての作成オブジェクトを削除します

### 修正

- **MA Material Helper: 複数のColor Menuでのパラメーター名競合を修正**
  - 複数のオブジェクトでMaterial Setter/Swapメニューを作成するとパラメーターが競合する問題を修正
    - 複数のオブジェクトで個別に色変更ができるようになりました
  - 同じColor Menu内のサブメニューは同じパラメーターを共有するようになりました
    - MaterialSetterとMaterialSwapによる変更を混ぜて同時に利用できるようになりました
  - 既存のColor Menuに追加する場合、もっとも多く使用されているパラメーターを再利用するようになりました

## [0.4.0] - 2025-10-12

### Added

- **AO Bounds Setter: Batch Anchor Override and Bounds Configuration**
  - Added AO Bounds Setter window for batch configuration of Anchor Override, Root Bone, and Bounds on meshes
  - Access via `Tools > Kanameliser Editor Plus > AO Bounds Setter`

- **MA Material Helper: Material Setter Support**
  - Added Material Setter automatic generation feature alongside existing Material Swap
  - Allows changing from the same source material to different materials within the same mesh by specifying per-slot
  - More accurately reproduces the material layout of the source prefab compared to Material Swap
  - Context menu: `Kanameliser Editor Plus > Create Material Setter`

- **MA Material Helper: Material Setter All Slots Mode**
  - Added All Slots mode to Material Setter for cases where all material slots need to be set regardless of changes
  - Standard mode only sets material slots that differ from current materials
  - Context menu: `[Optional] Create Material Setter (All Slots)`

- **MA Material Helper: Material Swap vs Material Setter - Usage Guide**
  - **Material Setter (Recommended)**:
    - Sets materials per material slot, ensuring accurate material placement
    - Handles cases where the same source material maps to different target materials within the same mesh
    - More reliable for complex prefab structures with mixed materials
    - **Use Material Setter when in doubt - it works in all scenarios**
  - **Material Swap (Optional)**:
    - Swaps materials by material reference, simpler configuration
    - Suitable when each source material consistently maps to one target material across all meshes
    - May not work correctly if the same source material needs to map to different targets in different slots
    - Use `[Optional] Create Material Swap (Per Object)` for more granular control if needed

### Improved

- **Material Copier & Material Swap Helper: Enhanced Object Matching Algorithm**
  - Improved 4-stage priority matching system
  - Added hierarchy depth tracking for better matching accuracy
  - Added parent hierarchy filtering to narrow down candidates
  - Added Levenshtein distance-based similarity scoring as final tiebreaker
  - Added rootObjectName tracking for multiple object copy operations
  - Updated Priority 2 from "same directory + cleaned name" to "same depth + exact name"
  - Added Priority 4: Case-insensitive name matching
  - Fixed issue where same-name objects in different branches could match incorrectly
  - Improved matching accuracy for hierarchies with different depths

### Changed

- **MA Material Helper: Refactored codebase**
  - Renamed from "Material Swap Helper" to "MA Material Helper" to reflect expanded functionality
  - Reorganized namespace from `MaterialSwapHelper` to `MAMaterialHelper`
  - Extracted common functionality into shared modules:
    - `ObjectMatcher` - Object matching logic for both Material Swap and Material Setter
    - `GenerationResult` - Unified result structure
    - `ModularAvatarIntegration` - Enhanced MA component integration with parameter support
  - Improved code maintainability and reusability

- **MA Material Helper: Menu Reorganization**
  - Reordered menu items to prioritize Material Setter as the recommended option
  - Added `[Optional]` prefix to special case options (All Slots mode, Per Object mode)
  - Material Setter is now recommended for most use cases

---

### 追加

- **AO Bounds Setter: Anchor OverrideとBoundsの一括設定**
  - メッシュのAnchor Override、Root Bone、Boundsを一括設定するAO Bounds Setterウィンドウを追加
  - `Tools > Kanameliser Editor Plus > AO Bounds Setter` からアクセス

- **MA Material Helper: Material Setter対応**
  - 既存のMaterial Swapに加えてMaterial Setter自動生成機能を追加
  - スロット単位で指定するため、同じメッシュ内で同一の元マテリアルから異なるマテリアルへの変更が可能
  - Material Swapより正確にコピー元Prefabのマテリアル配置を再現
  - 右クリックメニュー：`Kanameliser Editor Plus > Create Material Setter`

- **MA Material Helper: Material Setter全スロットモード**
  - 変更の有無に関係なく全マテリアルスロットを設定する必要がある場合のために全スロットモードを追加
  - 標準モードは現在のマテリアルと異なるスロットのみを設定
  - 右クリックメニュー：`[Optional] Create Material Setter (All Slots)`

- **MA Material Helper: Material Swap と Material Setter - 使い分けガイド**
  - **Material Setter（推奨）**:
    - マテリアルスロット単位で設定するため、正確なマテリアル配置を保証
    - 同じメッシュ内で同一の元マテリアルが異なるターゲットマテリアルに対応するケースに対応
    - 混合マテリアルを含む複雑なPrefab構造でより信頼性が高い
    - **迷ったら Material Setter を使用してください - すべてのシナリオで動作します**
  - **Material Swap（オプション）**:
    - マテリアル参照による置換、よりシンプルな設定
    - 各元マテリアルがすべてのメッシュで一貫して1つのターゲットマテリアルに対応する場合に適しています
    - 同じ元マテリアルが異なるスロットで異なるターゲットに対応する必要がある場合、正しく動作しない可能性があります
    - 必要に応じて `[Optional] Create Material Swap (Per Object)` でより細かい制御が可能

### 改善

- **Material Copier & Material Swap Helper: オブジェクトマッチングアルゴリズムを強化**
  - 4段階優先度マッチングシステムを改善
  - マッチング精度向上のため階層深度追跡を追加
  - 候補を絞り込むための親階層フィルタリングを追加
  - 最終的な判定基準としてLevenshtein距離ベースの類似度スコアリングを追加
  - 複数オブジェクトコピー操作用のrootObjectName追跡を追加
  - 優先度2を「同階層+クリーニング後の名前」から「同じ深さ+完全名前一致」に変更
  - 優先度4を追加: 大文字小文字を区別しない名前マッチング
  - 異なるブランチ内の同名オブジェクトが誤マッチする問題を修正
  - 異なる深さの階層でのマッチング精度を向上

### 変更

- **MA Material Helper: コードベースをリファクタリング**
  - 拡張された機能を反映するため「Material Swap Helper」から「MA Material Helper」に名称変更
  - 名前空間を `MaterialSwapHelper` から `MAMaterialHelper` に再編成
  - 共通機能を共有モジュールに抽出:
    - `ObjectMatcher` - Material SwapとMaterial Setter両方のオブジェクトマッチングロジック
    - `GenerationResult` - 統合された結果構造
    - `ModularAvatarIntegration` - パラメーター対応を含むMAコンポーネント統合の強化
  - コードの保守性と再利用性を向上

- **MA Material Helper: メニュー構成の変更**
  - Material Setterを推奨オプションとして優先するようにメニュー項目を並び替え
  - 特殊なケース向けオプション（全スロットモード、個別オブジェクトモード）に `[Optional]` 接頭辞を追加
  - ほとんどのケースでMaterial Setterが推奨されるようになりました

## [0.3.1] - 2025-09-07

### Fixed

- **Material Swap Helper: Fixed Object Matching Issues**
  - Fixed incorrect matching with Armature bones that have similar names to mesh objects
  - Fixed matching algorithm
  - **Priority 1**: Exact relative path match + Renderer present
  - **Priority 2**: Same directory + cleaned name match + Renderer present
  - **Priority 3**: Exact name match + Renderer present
  - **Priority 4**: Cleaned name match + Renderer present

---

### 修正

- **Material Swap Helper: オブジェクトマッチングの問題を修正**
  - メッシュオブジェクトと類似名のArmatureボーンとの誤マッチング問題を修正
  - マッチングアルゴリズムを修正
  - **優先度1**: 相対パスの完全一致 + Renderer有り
  - **優先度2**: 同階層でクリーニング後の名前一致 + Renderer有り
  - **優先度3**: 名前の完全一致 + Renderer有り
  - **優先度4**: クリーニング後の名前一致 + Renderer有り

## [0.3.0] - 2025-07-14

### Added

- **Material Copier** — Copy materials between GameObjects via right-click context menu
  - (Step1) Select source objects in Hierarchy → Right-click → Copy Materials
  - (Step2) Select target objects → Right-click → Paste Materials
  - Context menu: `Kanameliser Editor Plus > Copy/Paste Materials`

- **Material Swap Helper** — Automatic color change menu creation using Modular Avatar
  - Creates color variation menus from color prefabs with automatic object matching
  - Two creation modes: unified Material Swap components and per-object components
  - (Step1) Select color variation prefabs → Right-click → Copy Material Setup
  - (Step2) Select target avatar → Right-click → Create Material Swap
  - Context menu: `Kanameliser Editor Plus > Copy Material Setup / Create Material Swap`
  - Requires Modular Avatar 1.13.0 or later to be installed

---

### 追加

- **Material Copier** — 右クリックメニューからGameObject間でマテリアルをコピー
  - (Step1) ヒエラルキーでコピー元オブジェクトを選択 → 右クリック → Copy Materials
  - (Step2) ペースト先オブジェクトを選択 → 右クリック → Paste Materials
  - コンテキストメニュー：`Kanameliser Editor Plus > Copy/Paste Materials`

- **Material Swap Helper** — Modular Avatarを使用した色変更メニュー自動生成機能
  - カラーバリエーションのPrefabから色変更メニューを作成
  - 統合型と個別オブジェクト型の2つのMaterial Swapコンポーネント作成モード
  - (Step1) カラーバリエーションPrefabを選択 → 右クリック → Copy Material Setup
  - (Step2) ターゲットAvatarを選択 → 右クリック → Create Material Swap
  - コンテキストメニュー：`Kanameliser Editor Plus > Copy Material Setup / Create Material Swap`
  - 利用にはModular Avatar 1.13.0以上のインストールが必要

## [0.3.0-rc.3] - 2025-07-13

### Fixed

- Corrected Modular Avatar minimum version requirement from 1.8.0 to 1.13.0

---

### 修正

- Modular Avatar最小バージョン要件を1.8.0から1.13.0に修正

## [0.3.0-rc.2] - 2025-07-13

### Fixed

- Added missing Modular Avatar minimum version requirement (1.8.0+) to assembly definition

---

### 修正

- アセンブリ定義に不足していたModular Avatar最小バージョン要件（1.8.0以上）を追加

## [0.3.0-rc.1] - 2025-07-13

### Added

- **Material Copier** — Copy materials between GameObjects via right-click context menu
  - (Step1) Select source objects in Hierarchy → Right-click → Copy Materials
  - (Step2) Select target objects → Right-click → Paste Materials
  - Context menu: `Kanameliser Editor Plus > Copy/Paste Materials`

- **Material Swap Helper** — Automatic color change menu creation using Modular Avatar
  - Creates color variation menus from color prefabs with automatic object matching
  - Two creation modes: unified Material Swap components and per-object components
  - (Step1) Select color variation prefabs → Right-click → Copy Material Setup
  - (Step2) Select target avatar → Right-click → Create Material Swap
  - Context menu: `Kanameliser Editor Plus > Copy Material Setup / Create Material Swap`
  - Requires Modular Avatar package to be installed

---

### 追加

- **Material Copier** — 右クリックメニューからGameObject間でマテリアルをコピー
  - (Step1) ヒエラルキーでコピー元オブジェクトを選択 → 右クリック → Copy Materials
  - (Step2) ペースト先オブジェクトを選択 → 右クリック → Paste Materials
  - コンテキストメニュー：`Kanameliser Editor Plus > Copy/Paste Materials`

- **Material Swap Helper** — Modular Avatarを使用した色変更メニュー自動生成機能
  - カラーバリエーションのPrefabから色変更メニューを作成
  - 統合型と個別オブジェクト型の2つのMaterial Swapコンポーネント作成モード
  - (Step1) カラーバリエーションPrefabを選択 → 右クリック → Copy Material Setup
  - (Step2) ターゲットAvatarを選択 → 右クリック → Create Material Swap
  - コンテキストメニュー：`Kanameliser Editor Plus > Copy Material Setup / Create Material Swap`
  - 利用にはModular Avatarパッケージのインストールが必要

## [0.2.1] - 2025-07-12

### Fixed

- Fixed incorrect changelog URL in package.json

---

### 修正

- package.jsonのchangelog URLの修正

## [0.2.0] - 2025-07-12

### Added

- Added changelog documentation (CHANGELOG.md)
- Added NDMF preview support to Mesh Info Display
  - Shows optimized mesh information when NDMF preview is active
  - Preview effects of optimization tools like AAO and TexTransTool before building
  - Green dot indicator appears when preview is active
  - Only available when NDMF is installed

### Changed

- Improved mesh analysis accuracy for complex hierarchies
- Optimized update cycles for better editor performance
- Better error handling and reliability

### Technical

- Split monolithic MeshInfoDisplay into specialized classes:
  - `MeshInfoCalculator` - Core calculation logic
  - `MeshInfoConstants` - UI constants and styling
  - `MeshInfoData` - Data structures
  - `MeshInfoNDMFIntegration` - NDMF integration
  - `MeshInfoRenderer` - UI rendering
  - `MeshInfoUtility` - Utility functions
- Added `NDMFPreviewHelper` for NDMF preview integration
- Conditional compilation support for optional NDMF dependency
- Assembly definition updates with version define detection

---

### 追加

- 変更履歴ドキュメント（CHANGELOG.md）を追加
- Mesh Info DisplayにNDMFプレビュー対応を追加
  - NDMFプレビュー有効時に最適化後のメッシュ情報を表示
  - AAOやTexTransToolなどの最適化ツールの効果を事前確認可能に
  - プレビュー有効時は左上に緑のドットで表示
  - NDMFがインストールされている場合のみ利用可能

### 変更

- 複雑な階層におけるメッシュ解析精度の向上
- エディタパフォーマンス向上のための更新サイクル最適化
- エラーハンドリングと信頼性の向上

### 技術的変更

- モノリシックなMeshInfoDisplayを各クラスに分割:
  - `MeshInfoCalculator` - コア計算ロジック
  - `MeshInfoConstants` - UI定数とスタイリング
  - `MeshInfoData` - データ構造
  - `MeshInfoNDMFIntegration` - NDMF統合
  - `MeshInfoRenderer` - UIレンダリング
  - `MeshInfoUtility` - ユーティリティ関数
- NDMFプレビュー統合のための`NDMFPreviewHelper`を追加
- NDMF依存関係の条件付きコンパイル
- バージョン定義検出を含むアセンブリ定義の更新

## [0.1.1] - 2025-05-30

### Added

- Japanese README documentation (README.ja.md)

### Changed

- Updated installation instructions for clarity
- Improved README documentation with usage tips

---

### 追加

- 日本語READMEドキュメント（README.ja.md）

### 変更

- 明確性のためのインストール手順の更新
- 使用上のヒントを含むREADMEドキュメントの改善

## [0.1.0] - 2024-05-27

Initial release of Kanameliser Editor Plus.

### Added

- **Mesh Info Display** — Real-time mesh information display in Scene view with polygon and material counting
- **Toggle Objects Active** — GameObject active state and EditorOnly tag toggling with Ctrl+G shortcut
- **Component Manager** — Batch component operations with component listing and management across object hierarchies, with search functionality
- **Missing BlendShape Inserter** — BlendShape key insertion for animation files for animation compatibility
- VRChat Creator Companion package support

---

Kanameliser Editor Plusの初回リリース。

### 追加

- **Mesh Info Display** — シーンビューでのリアルタイムメッシュ情報表示（ポリゴン・マテリアルカウント機能付き）
- **Toggle Objects Active** — Ctrl+Gショートカット付きGameObjectアクティブ状態とEditorOnlyタグの切り替え
- **Component Manager** — オブジェクト階層全体でのコンポーネント一覧と管理、検索機能付き一括コンポーネント操作
- **Missing BlendShape Inserter** — アニメーション互換性のためのアニメーションファイルへのBlendShapeキー挿入
- VRChat Creator Companionパッケージサポート
