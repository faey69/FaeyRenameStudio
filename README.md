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
4. Check the preview. The defaults include targets and all descendants, including inactive objects. Overlapping targets change only once. Click the marker next to a row to locate the object. **!** warns of a duplicate sibling name.
5. Choose **Rename** to apply all pages together. Use Unity Undo to restore the previous names in one step.

Renaming can break animation paths and scripts that look up objects by name. Review those references separately. Project assets are excluded. Renaming prefab instances records overrides.

## 日本語

Unity のパッケージマネージャーの「+」から Git URL での追加を選び、上記の URL を貼り付けます。ソースをダウンロードした場合は、展開後にディスク上のパッケージを追加し、`com.faey.renamestudio/package.json` を選択します。

**Tools → Faey → Rename Studio** を開き、ヒエラルキーから青い枠に対象をドラッグします。初期設定では対象自身と非アクティブなものを含むすべての子孫が対象です。

「接尾辞」で末尾に、「接頭辞」で先頭に文字列を追加します。「置換」は大文字と小文字を区別し、一致した部分をすべて置き換えます。置換後の文字列を空にすると、一致した部分を削除します。

「!」は同じ階層に同名のオブジェクトができることを示します。プレビューを確認し、「名前を変更」で全ページの変更を適用します。Unity の「元に戻す」で一括して復元できます。アニメーションやスクリプトからの参照は自動更新されません。

## License / ライセンス

[MIT](LICENSE) © 2026 Faey
