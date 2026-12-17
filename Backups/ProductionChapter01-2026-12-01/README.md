# Backup — Production Chapter 01 (Echoes of Persia)

Created before the production reset of 2026-12-01. This folder is a complete, self-contained copy of
everything that was removed from the active project. Nothing here is referenced by the project or by
any build; it exists only so the previous work can be restored or consulted.

## What is here

| Path | Contents |
| --- | --- |
| `Assets/Naghsh/Art/Chapter01/` | 36 chapter sprites (backgrounds, objects, shards, glass panes, glyphs) and their `.meta` files |
| `Assets/Naghsh/Content/Levels/` | the five chapter level definitions `chapter-01-shadow` … `chapter-05-cistern` |
| `Assets/Naghsh/Content/Prefabs/Chapter/` | 30 chapter entity prefabs |
| `Assets/Naghsh/Content/Libraries/` | `chapter01-symbols.asset`, `chapter01-sockets.asset` |
| `Assets/Naghsh/Content/Materials/` | the five chapter optical materials `optics-*` |
| `Assets/Naghsh/Editor/` | `ArtCanvas.cs`, `ChapterArt.cs`, `ChapterPreview.cs`, `ProductionFixtures.cs` |
| `Assets/Naghsh/Tests/PlayMode/` | `ProductionChapterTests.cs` |
| `Docs/` | `PRODUCTION_CHAPTER_01.md`, `ART_DIRECTION.md`, `Preview/` (five level composites) |
| `Gameplay.unity.before-reset` | the shared scene as it was wired to the five production levels |
| `EditorBuildSettings.asset.before-reset` | the build scene list before the main menu was added |

## What is *not* here, because it was kept

The puzzle engine, the interaction system, the rule engine, physics, force fields, optics, the liquid
system, all 25 technical development fixtures, the shared scene, `ProductionHud`, `ProductionTheme`,
`ProductionOpticalGraphic`, `AnswerSession`, `HintSequence`, `ProductionProgress`, `SymbolLibraryAsset`,
`SocketLibraryAsset`, the assembly definitions and every retained test.

## Restoration

The previous chapter was built by an editor generator and wired into the shared scene. To restore it:

1. Copy the folders back, keeping their paths:
   ```sh
   B=Backups/ProductionChapter01-2026-12-01
   cp -R "$B/Assets/Naghsh/Art/Chapter01"                 Assets/Naghsh/Art/
   cp -R "$B/Assets/Naghsh/Content/Prefabs/Chapter"        Assets/Naghsh/Content/Prefabs/
   cp    "$B"/Assets/Naghsh/Content/Levels/*.asset*        Assets/Naghsh/Content/Levels/
   cp    "$B"/Assets/Naghsh/Content/Libraries/*.asset*     Assets/Naghsh/Content/Libraries/
   cp    "$B"/Assets/Naghsh/Content/Materials/*.asset*     Assets/Naghsh/Content/Materials/
   cp    "$B"/Assets/Naghsh/Editor/*.cs                    Assets/Naghsh/Editor/
   cp    "$B"/Assets/Naghsh/Tests/PlayMode/ProductionChapterTests.cs* Assets/Naghsh/Tests/PlayMode/
   cp -R "$B/Docs/Preview"                                Docs/
   ```
2. In Unity, let the assets import, then run `Naghsh → Create Missing Production Chapter`
   (`Naghsh.Editor.ProductionFixtures.Create`). It regenerates the art, prefabs, libraries and materials
   from `ChapterArt` and wires the five level assets into the scene.
3. Register them in the production catalog: either add the five assets to
   `Assets/Naghsh/Content/Catalog/production-catalog.asset`, or run the editor menu item
   `Naghsh → Add Production Levels From Chapter Backup` (see `Docs/MAIN_MENU.md`).

Restoring the old chapter will not by itself change the main menu: the catalog is the single source of
production levels, so the menu picks them up as soon as they are listed there.

## Notes

- The chapter was authored content, not final art. It is preserved for reference and for reuse of its
  code, not as approved visual design.
- `ProductionHud` in the active project has since been simplified (no in-game chapter overlay; the back
  button returns to the main menu). Restoring `ProductionChapterTests.cs` unchanged would fail on the
  removed overlay assertions.
