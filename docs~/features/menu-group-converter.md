# MA Menu Group Converter

Modular Avatar の MA Menu Item（タイプが SubMenu のもの）と MA Menu Group を相互に変換します。サブメニューにまとめていた項目を親メニューにそのまま並べたいとき、またはその逆のときに、コンポーネントを付け替えて設定し直す手間がなくなります。

| コンポーネント | メニューでの見え方 |
| --- | --- |
| MA Menu Item（SubMenu） | 子オブジェクトのメニュー項目を 1 つのサブメニューにまとめる |
| MA Menu Group | 子オブジェクトのメニュー項目を親メニューにそのまま並べる |

子オブジェクトのメニュー項目には手を加えず、このオブジェクトのコンポーネントだけを付け替えます。

## 使い方

- MA Menu Item → MA Menu Group: MA Menu Item のコンポーネントヘッダーの ⋮（または右クリック）→ `Kanameliser Editor Plus > Convert to MA Menu Group`
- MA Menu Group → MA Menu Item: MA Menu Group のコンポーネントヘッダーの ⋮（または右クリック）→ `Kanameliser Editor Plus > Convert to MA Menu Item (Submenu)`

Undo 1 回で元に戻せます。複数のオブジェクトを選択していれば、まとめて変換できます。

## 引き継がれる設定

- 引用元オブジェクト（別のオブジェクトの子をメニュー項目として使う設定）
- コンポーネントの並び順での位置

MA Menu Group にない設定、たとえば MA Menu Item のアイコン・表示名・パラメーター名は、MA Menu Group にすると消えます。MA Menu Item に戻したときは、オブジェクト名がサブメニューの名前になります。

## 変換できないもの

次の場合はメニューがグレーアウトします。

- タイプが SubMenu 以外の MA Menu Item
- サブメニュー引用元が「Expressions Menu アセットを指定」の MA Menu Item。MA Menu Item の「オブジェクトに展開」ボタンで子オブジェクトに展開すると変換できます
- 同じオブジェクトに MA Menu Item と MA Menu Group の両方が付いている場合
- Project ウィンドウで選択した Prefab アセット。Prefab Mode で開いて変換してください

::: tip
Prefab インスタンス上で変換すると、元のコンポーネントの削除と新しいコンポーネントの追加がオーバーライドとして記録されます。新しいコンポーネントは Prefab 由来のコンポーネントより上には移動できないため、それらの下に付きます。
:::
