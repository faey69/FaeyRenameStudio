# Faey Rename Studio

Batch rename GameObjects in Unity 2022.3. This Editor package works independently of the other Faey Studios.

## Install

In Unity Package Manager, choose **+ → Add package from git URL…** and paste the following URL. You can also download the source, extract it and use the disk option below.

```text
https://github.com/faey69/FaeyRenameStudio.git?path=/com.faey.renamestudio
```

## First rename

1. If you downloaded the source, choose **+ → Add package from disk…** and select `com.faey.renamestudio/package.json`. Skip this step if you installed via Git.
2. Open **Tools → Faey → Rename Studio**. Drag one or more objects from the Hierarchy onto the blue area, or use the object picker.
3. Choose **Suffix** to append text, **Prefix** to prepend it, or **Replace** to replace every exact, case-sensitive match. An empty replacement removes matches.
4. Check the preview. Bold numbers match the target list. Children are indented under their parents. Rows without an arrow provide context and don't count toward the changes on that page. **!** warns of a duplicate sibling name. Click **Select** to select the object in Unity, or the marker to highlight it without selecting it.
5. Choose **Rename** to apply all pages together. To restore the batch, look for **Undo Rename GameObjects** in Unity’s **Edit** menu. If another action is listed first, review it before undoing. The notice confirms when the original names are back.

By default, targets and all descendants are included, even inactive objects. Overlapping targets change only once. Selecting a preview row leaves your targets intact.

Renaming can break animation paths and scripts that look up objects by name. Review those references separately. Project assets are excluded. Renaming prefab instances records overrides.

## 日本語

Unity のパッケージマネージャーの「+」から Git URL での追加を選び、上記の URL を貼り付けます。ソースをダウンロードした場合は、展開後にディスク上のパッケージを追加し、`com.faey.renamestudio/package.json` を選択します。

**Tools → Faey → Rename Studio** を開き、ヒエラルキーから青い枠に対象をドラッグします。初期設定では対象自身と非アクティブなものを含むすべての子孫が対象です。

「接尾辞」で末尾に、「接頭辞」で先頭に文字列を追加します。「置換」は大文字と小文字を区別し、一致した部分をすべて置き換えます。置換後の文字列を空にすると、一致した部分を削除します。

プレビューでは対象の番号と名前を太字で表示し、子を一段下げて表示します。矢印のない行は階層を示すためのもので、そのページの変更件数には含まれません。「選択」でヒエラルキーの該当オブジェクトを選択できます。名前の変更対象は変わりません。

「!」は同じ階層に同名のオブジェクトができることを示します。プレビューを確認し、「名前を変更」で全ページの変更を適用します。アニメーションやスクリプトからの参照は自動更新されません。

一括で戻すには、Unity の編集メニューの「元に戻す」で「ゲームオブジェクトの名前を変更」を確認してください。別の操作が表示された場合は、戻す前に内容を確認してください。元の名前に戻ると、ウィンドウに確認メッセージが表示されます。

## License / ライセンス

[MIT](LICENSE) © 2026 Faey
