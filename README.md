# Faey Rename Studio 1.0.0

Batch rename GameObjects in Unity 2022.3. Preview changes in the Hierarchy order, then restore the original names in one click. Tested with Unity 2022.3.22f1. No VRChat SDK, Modular Avatar or other Faey Studio package is required.

## Install

Back up your project and choose one installation method. Remove an existing installation before switching methods to avoid duplicate scripts.

- **BOOTH ZIP** — Extract the ZIP. Open **Assets → Import Package → Custom Package…**, select `FaeyRenameStudio-1.0.0.unitypackage` and import all items into `Assets/Faey/RenameStudio`.
- **Source ZIP** — Extract the source. In Package Manager choose **+ → Add package from disk…** and select `com.faey.renamestudio/package.json`.
- **Git** — With Git installed, choose **+ → Add package from git URL…** in Package Manager and paste the URL below.

```text
https://github.com/faey69/FaeyRenameStudio.git?path=/com.faey.renamestudio
```

## First rename

1. Wait for Unity to finish compiling. Back up any animation clips that depend on the names you plan to change.
2. Open **Tools → Faey → Rename Studio**. Drag one or more objects from the Hierarchy onto the blue area, or use the object picker.
3. Choose **Suffix** to append text, **Prefix** to prepend it, or **Replace** to replace every exact, case-sensitive match. An empty replacement removes matches.
4. Check the preview. Bold numbers match the target list. Children are indented under their parents. Rows without an arrow provide context and don't count toward the changes on that page. **!** warns of a duplicate sibling name. Click **Select** to select the object in Unity, or the marker to highlight it without selecting it.
5. Choose **Rename** to apply all pages together. To reverse just that batch, click **Restore Names** beside the confirmation before changing your settings. This creates a new, undoable edit and keeps other changes. If a name has changed again or an object is missing or locked, the entire restore is skipped.

You can also use **Edit → Undo Rename GameObjects** when it’s the next action. If Unity lists another action first, **Restore Names** lets you keep that action.

By default, targets and all descendants are included, even inactive objects. Overlapping targets change only once. Selecting a preview row leaves your targets intact.

Renaming can break animation paths and scripts that look up objects by name. Review those references separately. Project assets are excluded. Renaming prefab instances records overrides.

## Uninstall

For the BOOTH installation, delete only `Assets/Faey/RenameStudio` in Unity's Project window. For Git or disk installs, remove Faey Rename Studio in Package Manager. Uninstalling leaves renamed objects as they are.

## 日本語

Unity 2022.3.22f1 で動作確認済みです。VRChat SDK、Modular Avatar、他の Faey Studio は不要です。プロジェクトをバックアップし、次のいずれかの方法で導入してください。導入方法を切り替える場合は先に既存のツールを削除してください。

- **BOOTH 版** — ZIP を展開し、**Assets → Import Package → Custom Package…** から `FaeyRenameStudio-1.0.0.unitypackage` を選択します。すべての項目をインポートすると `Assets/Faey/RenameStudio` に入ります。
- **ソース版** — ソースを展開し、パッケージマネージャーの「+」からディスク上のパッケージを追加して `com.faey.renamestudio/package.json` を選択します。
- **Git 版** — Git をインストールし、パッケージマネージャーの「+」から Git URL での追加を選んで上記の URL を貼り付けます。

**Tools → Faey → Rename Studio** を開き、ヒエラルキーから青い枠に対象をドラッグします。初期設定では対象自身と非アクティブなものを含むすべての子孫が対象です。

「接尾辞」で末尾に、「接頭辞」で先頭に文字列を追加します。「置換」は大文字と小文字を区別し、一致した部分をすべて置き換えます。置換後の文字列を空にすると、一致した部分を削除します。

プレビューでは対象の番号と名前を太字で表示し、子を一段下げて表示します。矢印のない行は階層を示すためのもので、そのページの変更件数には含まれません。「選択」でヒエラルキーの該当オブジェクトを選択できます。名前の変更対象は変わりません。

「!」は同じ階層に同名のオブジェクトができることを示します。プレビューを確認し、「名前を変更」で全ページの変更を適用します。アニメーションやスクリプトからの参照は自動更新されません。

今回変更した名前だけを戻すには、設定を変更する前に確認メッセージの横にある「名前を元に戻す」を押します。他の変更は保持され、復元操作自体も取り消せます。名前が再度変更された場合や、削除された対象や編集できない対象がある場合は、どの名前も復元されません。

Unity の編集メニューで次に戻す操作が「ゲームオブジェクトの名前を変更」なら、「元に戻す」も使えます。別の操作を取り消したくない場合は「名前を元に戻す」を使ってください。

BOOTH 版を削除するには、Unity の Project ウィンドウで `Assets/Faey/RenameStudio` だけを削除します。ソース版と Git 版はパッケージマネージャーから削除します。削除しても変更した名前は元に戻りません。

## License / ライセンス

[MIT](LICENSE) © 2026 Faey
