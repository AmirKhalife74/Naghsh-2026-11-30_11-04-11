# Production Level Guide

How to author, validate, test and preview a production puzzle with the existing engine. No level-specific runtime script is created; everything below is data.

## 1. Create the level asset

1. `Assets → Create → Naghsh → Level Definition`, saved under `Assets/Naghsh/Content/Levels/`.
2. Set a unique `levelId` (`<unique-slug>`), schema version `1`, positive `contentRevision`, and a display name that reads as atmosphere rather than instructions.
3. Choose an answer: an ordered list of symbol ids, at least one, each of which must exist in the symbol table.
4. Add two or three hints with ids and plain text (max eight hints, no duplication).

## 2. Add the chapter symbol bank

The chapter shares one bank, `Assets/Naghsh/Content/PressSymbols.asset`, which maps a symbol id to a glyph sprite. A level lists only the glyphs it offers:

```csharp
fixture.symbols = new List<AuthoredSymbol> {
    new AuthoredSymbol { id = "glyph-star", displayText = "D" }, ...
};
fixture.answerSymbolIds.Add("glyph-star");
```

`displayText` is the fallback when a glyph has no sprite. The engine never assumes an alphabet.

## 3. Add artwork

1. Draw the background and every interactive object as separate sprites (see `ART_DIRECTION.md`).
2. Import as sprite, 100 pixels per unit, FullRect, centre pivot, uncompressed, no mipmaps.
3. Create one prefab per visual asset under `Assets/Naghsh/Content/Prefabs/Press/` (a `RectTransform`, `CanvasRenderer` and `Image`; the runtime adds the rest).

## 4. Author entities

Each `AuthoredEntity` needs a unique `id`, an `assetId` that maps to exactly one prefab, a centre-relative `position`, an authored `size`, optional initial rotation and interaction capabilities:

- Tap: `interactions.tappable`.
- Drag: `interactions.drag.enabled` with optional axis, bounds and `returnOnInvalidDrop`.
- Rotation: `interactions.rotation.enabled` with `onTap`, `increment` or continuous input, constraints and `snapIncrement`.
- Snap: `interactions.snappable` plus `snapTargetIds`.
- Toggle: `interactions.toggleable` with at least two distinct states; the initial logical state must be one of them.
- Overlap: `interactions.detectOverlap` with a threshold.

Physical entities also opt into `physics.enabled` with a physical material id, body mode, mass, colliders and response parameters.

## 5. Author the reveal

Never reveal a clue because an object reached a position or animation finished. Reveal it because the authored simulation produced the condition:

- Optical: a shadow receiver with authored samples, or a light receiver with an expected colour.
- Physics: bodies inside a trigger zone, or contact/speed conditions.
- Liquid: a fill ratio, volume or submerged receiver.
- Assembly: `SnappedTo` for every socket.
- Logical: named states, sequences, variables and timers.

```csharp
new AuthoredRule {
    id = "…", trigger = new AuthoredTrigger { kind = PuzzleEventKind.EntityMoved, entityId = "lamp" },
    conditions = Tree(new AuthoredConditionNode { kind = ConditionKind.ShadowPatternMatches, referenceId = "shadow-fish" }),
    actions = new List<AuthoredAction> {
        Action(ActionKind.RevealEntity, "clue"),
        Action(ActionKind.RevealSymbol, reference: "glyph-wave"),
        Action(ActionKind.RequestSound, text: "shadow-aligned")
    }
}
```

The production presenter handles `RequestSound` by resolving the action text as a clip name under `Assets/Naghsh/Resources/NaghshSounds/`. It respects the existing Sound preference. `RequestFeedback` handles visual feedback.

## 6. Register the level

Append the level to the Levels list in `Assets/Naghsh/Content/ProductionCatalog.asset`. MainMenu and Gameplay use that same asset. Keep the order stable because progress tracks catalog indices. The legacy direct list is ignored when the catalog is assigned. Both selectors check the previous completion bit. The active save uses naghsh.press.progress and reads the old bit zero only when no active save exists.

Enable **Require Answer Reveal** if every answer symbol must first be revealed by rules. Leave it off for puzzles whose solution is inferred without explicit symbol events. Only manual Submit can finish the level through the production interface.

## 7. Validate

Run Validate Level and Print Rule Summaries in the Inspector and inspect the errors, then exercise the intended solution through a real session.

## 8. Test

Add Play Mode coverage (`Assets/Naghsh/Tests/PlayMode/`):

1. Load the level with `controller.LoadProductionLevel(index)`.
2. Drive the intended interaction through the domain API (`Interactions.MoveEntity`, `RotateEntity`, `SnapEntity`, `ToggleEntity`) or the physics adapter, then `Session.ProcessRules()`.
3. Assert the clue is visible and the symbol is revealed, and that the level is *not* completed.
4. Assert a wrong answer does not complete, that Reset restores state, and that progression is recorded only after a correct answer.
5. For physics levels, step the adapter with the authored fixed timestep; never assert on a single frame.

## 9. Preview

Open MainMenu in portrait. Check Play, Levels and the chapter panel. For an example of capturing the live game Canvas from a Play Mode test see [the press report](Press/README.md).
