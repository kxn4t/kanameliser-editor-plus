# Kanameliser Editor Plus

UnityおよびVRChatのための便利なエディター拡張機能セット。

**ドキュメント**: [https://kxn4t.github.io/kanameliser-editor-plus/](https://kxn4t.github.io/kanameliser-editor-plus/)

## インストール方法

### VRChat Creator Companion経由（推奨）

1. [https://kxn4t.github.io/vpm-repos/](https://kxn4t.github.io/vpm-repos/) にアクセス
2. 「Add to VCC」ボタンをクリックして、「Kanameliser VPM Packages」リポジトリをVCCまたはALCOMに追加
3. Manage Projectからパッケージ一覧上の「Kanameliser Editor Plus」をプロジェクトに追加

### 手動インストール

1. [GitHub Releases](https://github.com/kxn4t/kanameliser-editor-plus/releases)から最新リリースをダウンロード
2. パッケージをUnityプロジェクトにインポート

## 機能

### Mesh Info Display

選択したオブジェクトとその子オブジェクトのメッシュ情報をシーンビュー左上に表示します。
ポリゴン数・マテリアル数・マテリアルスロット数・メッシュ数を確認できます。

選択したオブジェクトにパーティクルシステムやTrail/Lineレンダラーが含まれる場合は、メッシュ情報の下に別セクションとしてパーティクルシステム数とこれらが消費するマテリアルスロット数を表示します。これらもVRChatのパフォーマンスランクのMaterial Slotsを消費しますが、上のメッシュ系カウントには含まれないため分けて表示します。

#### NDMFプレビュー対応

NDMFプレビューがアクティブな場合、AAO/TTT/Meshiaなどの最適化結果を確認しながら調整できます。

- 最適化前後のメッシュ数の差分を並列表示
- NDMFプロキシメッシュを自動検出し、緑のドットでプレビュー中であることを表示

表示切替: `Tools > Kanameliser Editor Plus > [Settings] > Show Mesh Info Display`
パーティクル情報の表示切替: `Tools > Kanameliser Editor Plus > [Settings] > Show Particle Info Display`

### Toggle Objects Active

GameObjectのアクティブ状態とEditorOnlyタグをすばやく切り替えます。

ショートカット: `Ctrl+G`

### Open Imported Folder

unitypackage のインポートが終わると、インポートされたフォルダーを Project ウィンドウで自動的に開きます。ショップ共通の素材フォルダーのように、インポート前からあるフォルダーへ入ったファイルは無視してフォルダーを決めます。

表示切替: `Tools > Kanameliser Editor Plus > [Settings] > Open Imported Folder`

### Component Manager

選択したオブジェクトとその子オブジェクトの全コンポーネントを一覧表示します。

- 特定のオブジェクトやコンポーネントタイプを検索
- どのコンポーネントがどのオブジェクトに付いているかを瞬時に確認
- 複数オブジェクトを同時に選択して一括編集
- 不要なコンポーネントを簡単に一括削除

アクセス: `Tools > Kanameliser Editor Plus > Component Manager`

### Component Copier

衣装やアバターのコンポーネント（PhysBone、Contact、Constraint、Modular Avatar など）を別の衣装やアバターへコピーし、中のオブジェクト参照（ボーン、コライダー、Constraint のソースなど）をコピー先の対応するオブジェクトへ置き換えます。

- 同じ衣装の更新版や別アバター対応版への設定の引き継ぎに
- パス・名前・Humanoid ボーン辞書でオブジェクトを自動対応付け。類似名は候補として表示し、手動で補正可能
- プリセット（PhysBone / Contact / Constraint / MA / すべて）、正規表現検索、個別選択
- コピー先にない Prefab や空オブジェクトの追加、アバターへの参照のコピー先アバターへの置き換えに対応
- 反対側へコピー: 片側のコンポーネントを同じ階層の反対側へ。位置と回転は左右反転し、タグやパラメーターの左右も入れ替え
- 右クリックの Copy to Other Side: 小さなウィンドウで、オブジェクト 1 つを Transform ごと反対側へ反映
- 適用前チェックで内容を確認、差分チェックで結果を検証、Undo 1 回で元に戻せる

アクセス: `Tools > Kanameliser Editor Plus > Component Copier`、または Hierarchy のオブジェクト・Prefab アセット・コンポーネントヘッダーの右クリック → `Kanameliser Editor Plus`

### Material Copier

複数選択したGameObjectから同名のGameObjectへマテリアルをコピー&ペーストできます。

- FBXセットアップや衣装のカラーバリエーション対応が一瞬で可能
- MeshRendererとSkinnedMeshRendererの両方に対応

#### 使い方

1. コピー元のGameObjectを選択（複数選択可）→ 右クリック → `Copy Materials`
2. コピー先のGameObjectを選択 → 右クリック → `Paste Materials`

#### マッチング仕様

コピー元とコピー先のオブジェクトは、以下の優先順位で自動的に対応付けられます。いずれもRendererを持つオブジェクトのみが対象です。

1. **相対パスの完全一致（ルート名を除く）** — `Outfit/Jacket` → `Outfit/Jacket`
2. **同じ階層深度での名前一致** — 親の名前が異なっていても、同名かつ同じ深度のオブジェクトを対応付け
   - 例: `Outfit_A/Outer/Accessories/Earing`（深度3）→ `Outfit_B/Inner/Accessories/Earing`（深度3）
3. **名前一致（深度不問）** — 複数候補がある場合はもっとも近い深度を優先
   - 例: `Outfit/Outer/Jacket`（深度3）→ `Jacket`（深度1）
4. **大文字小文字を区別しない名前一致** — `earing` → `Earing`
5. **類似名マッチ** — 構造的サフィックス除去後の名前一致（例: `Body_01` ≈ `Body_02`）または共通ベース名の一致（例: `Ribbon_blue` ≈ `Ribbon_red`）を複合スコアでランキング
   - 例: `Ribbon_blue` → `Ribbon_red`、`Hair.001` → `Hair.002`

同じ優先度で複数の候補が残る場合は、階層パスの類似度（末端側から親オブジェクトを比較）、祖先コンテキストの一致度、深度の近さ、レーベンシュタイン距離の順に判定されます。

この仕様はMA Material Helperのマッチングでも共通です。

#### 詳細マッチングログ

自動マッチングが期待通りの結果にならない場合、Unityコンソールにマッチング判定の詳細情報を出力できます。このトグルはMA Material Helperのマッチングにも適用されます。

切り替え: `Tools > Kanameliser Editor Plus > [Settings] > Verbose Matching Logs`

アクセス: ヒエラルキー右クリック `Kanameliser Editor Plus > Copy/Paste Materials`

### FBX Settings Copier

ProjectウィンドウでFBXアセット間のインポート設定をコピー&ペーストできます。同じインポート設定にしたいFBXが複数あるとき（複数のアバター対応時など）に便利です。

- Modelタブの全設定（Legacy Blend Shape Normalsを含む）、Rigタブの基本設定、MaterialsタブのRemapped Materialsを含む設定をコピー
- 複数FBXへの一括ペーストに対応 — コピーした設定と差分のないファイルは再インポートせずスキップ

#### 使い方

1. コピー元のFBXをProjectウィンドウで選択 → 右クリック → `Copy FBX Settings`
2. コピー先のFBXを選択（複数選択可）→ 右クリック → `Paste FBX Settings`

#### コピーされる設定

- **Modelタブ**: 全設定（Scale Factor、Read/Write、Blend Shapes、Normals/Tangents、Legacy Blend Shape Normalsなど）
- **Rigタブ**: Animation Type、Avatar Definition（Copy From Other Avatarの場合は参照アバターも）、Skin Weights、Optimize Bones / Optimize Game Objects
- **Materialsタブ**: Material Creation Mode、Location、Naming/Search設定、Remapped Materials

Remapped Materialsはターゲットに同名のマテリアルが存在する場合のみ適用され、一致しないものは変更されません。
Animationタブのクリップ定義とHumanoidのボーンマッピング（Avatar Configuration）はファイル固有のためコピーされません。

注意: インポート設定の変更はCtrl+Zで元に戻せません。

アクセス: ProjectウィンドウのFBX右クリック `Kanameliser Editor Plus > Copy FBX Settings / Paste FBX Settings`

### MA Material Helper

Modular Avatarのマテリアル制御コンポーネントを使用した色変更メニューを自動生成します。カラーバリエーションのPrefabから数クリックで色変更メニューを作成でき、複数のPrefabからの同時生成にも対応しています。

使用条件: [Modular Avatar](https://modular-avatar.nadena.dev/ja) 1.13.0以上（Color Menu Creator のプレビューには NDMF 1.11.0 以上、パラメーターのビット数を減らすには Modular Avatar 1.19.0 以上が必要）

#### 使い方

**Color Menu Creator（おすすめ）**：ベースにする衣装をアバターの下に置き、右クリック → `Open Color Menu Creator...` で開きます。色違いの Prefab（シーン上で色を変えたオブジェクトも可）をドラッグ＆ドロップすると、シーン上の衣装で色を見比べられ（NDMF プレビュー）、気に入った色は `Swap` でシーン上の衣装と入れ替えられます。メニュー項目の名前は Prefab 名から自動で付き、メニューに入れる色をチェックし、並び順と名前を整えてから `色変更メニューを作成` で作ります。チェックした色を基準に、この衣装のテクスチャメモリの見積もりと、マテリアルスロット数（うち色変更の対象。AAO で自動統合されないため注意書きも表示）を表示します。生成方式やパラメーターのビット数も選べます。

**右クリックだけで作る**：

1. カラーバリエーションPrefabを選択 → 右クリック → `Copy Color Variants`（複数選択可）
2. ターゲットの衣装を選択 → 右クリック → `Create Color Menu`（コピー後に表示されます）

手順が分からなくなったときは、右クリックメニューの `[How to Create Color Menu]` を開くと、手順の説明とコピー済みオブジェクトの一覧をいつでも確認できます。

番号付きカラーバリエーション（Color1、Color2など）を含む「Color Menu」が自動作成されます。`Create Color Menu` はModular AvatarのMaterial Setterコンポーネントをスロット単位で生成し、ほとんどのケースに対応できます。

特殊なケース向けに、`Advanced` サブメニューで別の生成モードを選択できます:

- `Create Material Setter (All Slots)` — すべてのスロットにSetterを作成（パフォーマンスに影響する可能性があるため、カスタマイズしたい場合のみ推奨）
- `Create Material Swap` — マテリアルの置き換えルールで設定
- `Create Material Swap (Per Object)` — オブジェクト毎に個別のSwapを作成

#### Material SetterとMaterial Swapの違い

基本的にはMaterial Setter（`Create Color Menu` が使用）を推奨します。

- **Material Setter**: スロット単位で設定するため、同一メッシュ内で同じマテリアルからそれぞれ異なるマテリアルへの変更が可能
- **Material Swap**: マテリアル名ベースで置き換えるため、同一マテリアルは同じ変更先になる。シンプルな構成向け

#### どちらを選ぶべきか

**Material Setterを使う場合（ほとんどのケース）:**

- 同一メッシュ内の異なるスロットで同じマテリアルを使用しているが、それぞれ別のマテリアルに変更したい
- コピー元のマテリアル配置をより正確に再現したい
- Material Swapで意図しない動作が発生する場合

**Material Swapを使う場合:**

- 同一メッシュ内で同じマテリアルスロットが変更先含めすべて同じマテリアルを使用している
- シンプルなマテリアル構成

Material Swapでは以下のようなケースに対応できません:

```
メッシュA:
  スロット0: マテリアルX → マテリアルY に変更したい
  スロット1: マテリアルX → マテリアルZ に変更したい
```

Material Swapは「マテリアルX」を1つのマテリアルにしか置き換えられないため、両スロットが同じ結果になります。Material Setterならスロット単位で異なるマテリアルを指定できます。

#### Material Slot Remapping

衣装を別アバター向けに変換（自動調整ツールなど）すると、レンダラーのマテリアルスロット順が変わり、インデックスベースの色変更設定がずれることがあります。変換後の衣装にリマッピングコンポーネントを追加し、元の衣装を指定することで補正できます:

1. 変換後の衣装を右クリック → `Add Material Slot Remapping`
2. 元の衣装を `Reference Prefab` に指定 → `Generate Mapping` をクリック
3. 通常どおり `Copy Color Variants` / `Create Color Menu` を実行 — 生成がマッピングに従い、色が正しいスロットに適用されます

マッピングはマテリアル参照から生成されるため、変換直後の衣装のマテリアルを変更する前に実行し、Material Slot Remappingを生成してください。  
生成後はスロットの対応付け（インデックス）のみ保持するため、生成後に衣装のマテリアルを変更してもマッピングは壊れません。
同じマテリアル（または空のスロット）が複数ある場合はスロット順を一意に判定できないため、確認ダイアログと警告が表示されます。推定結果を確認し、必要に応じてInspectorで手動修正してください。

#### パフォーマンスに関する注意

Material Setter/Swapはビルド時にマテリアル差し替えアニメーションを生成するため、色変更メニューの対象メッシュはAAO: Avatar OptimizerのTrace and Optimizeによる自動メッシュ統合の対象外になり、ドローコールなどの負荷が増えがちです。余裕があれば[Merge Skinned Mesh (Color Menu Safe)](#merge-skinned-mesh-color-menu-safe)で対象メッシュを統合すると、色変更メニューを壊さずに負荷を抑えられます。

アクセス: ヒエラルキー右クリック `Kanameliser Editor Plus > Open Color Menu Creator... / Copy Color Variants / Create Color Menu / Advanced / [How to Create Color Menu] / Add Material Slot Remapping`

### Merge Skinned Mesh (Color Menu Safe)

Material Setter/Swapによる色変更メニューを壊さずに、AAO: Avatar OptimizerのMerge Skinned Meshを作成します。AAOのTrace and Optimizeは現状、マテリアル差し替えアニメーションの対象メッシュを自動統合しないため手動統合が必要ですが、単純に統合すると色変更が同じマテリアルを使う他のメッシュへ波及することがあります。この機能では色変更の内容を解析し、波及の危険があるマテリアルだけを自動でスロット統合から除外します。

使用条件: [AAO: Avatar Optimizer](https://vpm.anatawa12.com/avatar-optimizer/ja/) 1.8.0以上、[Modular Avatar](https://modular-avatar.nadena.dev/ja) 1.13.0以上

#### 使い方

1. 統合したいメッシュ（SkinnedMeshRenderer・MeshRenderer）を複数選択
2. 右クリック → `Create Merge Skinned Mesh (Color Menu Safe)`

選択したメッシュを統合するMerge Skinned Meshオブジェクトが共通の親の下に作成され、危険なマテリアルはあらかじめ「統合する」チェックが外された状態になります。除外されたマテリアルはコンソールログで確認できます。作成されたオブジェクトは名前の変更やアバター内での移動が可能です（移動後は親のON/OFF状態を引き継ぐ点のみ注意）。

MA Object Toggleとの組み合わせ用に2つのバリエーションがあります。`Create Merge Skinned Mesh (Exclude Object Toggle)` は選択からObject Toggleの対象（配下含む）を自動除外して統合します。`Create Merge Skinned Mesh (From Object Toggle)`（Object Toggleが付いたオブジェクトを右クリックで表示）は、トグル対象のメッシュをON/OFF設定ごとに統合し、必要に応じて統合オブジェクトを自動でトグルに追加します。

推奨ワークフロー: 色変更メニューやトグルを作り終えてから、常時表示のメッシュを選択して `(Exclude Object Toggle)` を、MA Object Toggleの付いた各オブジェクトで `(From Object Toggle)` を実行します。解析は実行時点の構成に基づくため、メニューやトグルを変更した場合は統合オブジェクトを作り直してください。

#### 除外の判定ルール

いずれかのMaterial Setter/Swapが、同じマテリアルを使うスロットの一部だけを変更する場合や、別々の変更先に変える場合にそのマテリアルを除外します。すべてのコンポーネントが全スロットを同じように変更する（あるいはまったく変更しない）場合は統合されたままになり、ドローコール削減効果を最大限維持します。

| 色変更の構成（メッシュAとBが同じマテリアルGrayを使用） | 判定 |
|---|---|
| 1つのSetterがA・B両方のGrayをWhiteに変更 | 統合OK（除外なし） |
| AのGrayをWhiteに、BのGrayをBlueに変更 | Grayを除外 |
| AのGrayだけを変更（Bは変更なし） | Grayを除外 |
| Root未設定（アバター全体）のSwapで変更 | 統合OK（除外なし） |
| RootにメッシュAのみを含むSwapで変更 | Grayを除外 |

#### 注意事項

- 作成後にMaterial Setter/Swapの構成を変更した場合、除外リストは自動では追従しません。メニューを再実行して作り直してください
- アニメーションクリップで直接マテリアルを差し替える自作ギミックは解析対象外です。必要に応じて「統合する」チェックを手動で外してください
- 鞄などMA Object ToggleなどでON/OFFするメッシュは、基本的に統合対象へ含めず、常時表示のメッシュだけを統合してください。混ぜて統合するとトグルが動作しなくなります（該当する場合はビルド時にAAOが警告を表示します）。トグルの仕組みを理解している場合は、一緒にON/OFFされるメッシュだけを統合し、統合オブジェクト自体をON/OFFするようにメニューを組むと動作します

アクセス: ヒエラルキー右クリック `Kanameliser Editor Plus > Create Merge Skinned Mesh (Color Menu Safe) / (From Object Toggle) / (Exclude Object Toggle)`

### MA Menu Group Converter

Modular Avatar の MA Menu Item（タイプが SubMenu のもの）と MA Menu Group を相互に変換します。サブメニューにまとめていた項目を親メニューにそのまま並べたいとき（またはその逆）に、コンポーネントを設定し直す必要がありません。

- 子オブジェクトのメニュー項目はそのままで、このオブジェクトのコンポーネントだけを付け替え
- 引用元オブジェクトと、コンポーネントの並び順での位置を引き継ぎ。MA Menu Item のアイコン・表示名・パラメーター名は MA Menu Group にないため消える
- Expressions Menu アセットを使うサブメニューは変換不可。先に「オブジェクトに展開」で子オブジェクトに展開する
- Undo 1 回で元に戻せる

アクセス: MA Menu Item／MA Menu Group のコンポーネントヘッダーの ⋮ → `Kanameliser Editor Plus > Convert to MA Menu Group / Convert to MA Menu Item (Submenu)`

### AO Bounds Setter

複数メッシュのAnchor Override、Root Bone、Boundsを一括設定します。衣装製作やアバター制作時に便利です。

1. Root Objectフィールドにヒエラルキーのオブジェクトをドラッグ
2. Anchor Override・Root Bone・Boundsを設定
   - ドロップダウンの検索機能でルートオブジェクト配下のボーン/アンカーをすばやく選択できます
3. チェックボックスで対象メッシュを選択し、「Apply to Selected Meshes」で一括適用

オブジェクト名やAnchor Override、Root Boneのラベルをクリックすると、ヒエラルキー内でそのオブジェクトを選択できます。

アクセス: `Tools > Kanameliser Editor Plus > AO Bounds Setter`

## 必要環境

- Unity 2022.3.22f1以上
- オプション: NDMF 1.11.0以上（多言語UI（日本語・韓国語・簡体字/繁体字中国語）・言語切替、ビルドプレビュー機能拡張）
- オプション: Modular Avatar 1.13.0以上（MA Material HelperとMerge Skinned Mesh (Color Menu Safe) 機能に必要）
- オプション: AAO: Avatar Optimizer 1.8.0以上（Merge Skinned Mesh (Color Menu Safe) 機能に必要）

## 貢献

お気軽にIssueまたはPull Requestを送信してください。

## ライセンス

MITライセンス — 詳細はLICENSEファイルをご覧ください。

## 連絡先

質問やフィードバックがある場合は、GitHubでIssueを開くか、Xでお問い合わせください。
