# Sprite Depth Randomizer

A small Unity editor tool that breaks up the "flat" look of tiled or repeated 2D sprites (grass, rocks, clutter, foliage, debris, etc.) by randomizing each child sprite's sorting order and/or local Z position.

## Why

When you scatter a lot of copies of the same sprite in a 2D scene, they tend to draw in a strict, uniform order — which reads as visually flat and repetitive, and can cause obvious sorting artifacts where overlapping sprites clip in an unnatural, identical way. Sprite Depth Randomizer gives each sprite under a parent a randomized sorting order (and a matching local Z offset) so overlaps look organic instead of mechanical.

## Use cases

- **Foliage / clutter scattering** — randomize depth for grass tufts, rocks, bushes, or props dropped into a scene so they don't all overlap identically.
- **Parallax / pseudo-3D layering** — nudge sprites along Z within a layer to fake subtle depth variation without a full 3D pipeline.
- **Auto-randomize on placement** — drop a new sprite into the hierarchy while level-designing and have it randomized automatically, without touching a button.
- **Batch re-randomization** — re-roll an entire group's sorting/depth in one click after adding, removing, or rearranging children.

## How it works

Attach the `SpriteDepthRandomizer` component to a parent GameObject. Every direct child with a `SpriteRenderer` is a candidate for randomization; `SpriteDepthRandomizer` does not recurse into grandchildren.

### Component fields (`SpriteDepthRandomizer`)

**Sorting Settings**
- `Min` — lower bound (inclusive) of the random sorting order range.
- `Max` — upper bound (inclusive) of the random sorting order range.

**Options**
- `Only Randomize New` — when enabled (default), only children whose local Z is still exactly `0` get randomized automatically as the hierarchy changes. Children you've already randomized (or manually positioned) are left alone. Turn this off if you want every child re-rolled whenever the hierarchy changes.
- `Randomize Sorting Order` — when enabled, the `SpriteRenderer.sortingOrder` of each candidate child is set to a random value in `[Min, Max]`.
- `Randomize Z Position` — when enabled, each candidate child's local Z position is set based on that same random value, so sorting order and depth stay visually consistent with each other.

You can enable either option independently — e.g. randomize only sorting order and leave Z position untouched, or vice versa. If both are off, randomization is skipped entirely.

### Automatic randomization

`SpriteDepthRandomizer` watches its own hierarchy while you're editing the scene. Any time a child is added, removed, or reordered under it, eligible children (per `Only Randomize New`) are automatically randomized.
Note: This only happens in **Edit Mode** — it's disabled during Play Mode, so runtime-spawned children (e.g. from a spawner) are never affected.

### Manual randomization

Two ways to force a full re-roll of every direct child, regardless of `Only Randomize New`:

- Click **Randomize Z** in the Inspector (via the custom `SpriteDepthRandomizerEditor`).
- Right-click the component header (or the ⋮ menu) and choose **Randomize All Children Z** from the context menu.

Both trigger the same `RandomizeAllChildren()` call and are fully undoable as a single step (Ctrl+Z / Cmd+Z reverts the whole batch at once, not one child at a time).

## Setup

1. Add the `SpriteDepthRandomizer` component to a parent GameObject.
2. Parent your sprites (each with a `SpriteRenderer`) under it.
3. Set `Min` / `Max` to the sorting order range you want.
4. Check/uncheck `Randomize Sorting Order` and `Randomize Z Position` depending on which you want affected.
5. New children are randomized automatically as you build the scene; use the **Randomize Z** button or context menu entry any time you want to re-roll everything.

## Notes / limitations

- Only direct children are considered — nested grandchildren are not recursed into.
- Children without a `SpriteRenderer` are still eligible for Z randomization but are skipped for sorting order.
- This is an editor-time authoring tool; it has no effect at runtime in a built game.

## License

MIT — see [LICENSE](LICENSE).
