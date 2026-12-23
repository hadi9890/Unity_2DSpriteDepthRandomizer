# Sprite Depth Randomizer

A small Unity editor tool that breaks up the "flat" look of tiled or repeated 2D sprites (grass, rocks, clutter, foliage, debris, etc.) by randomizing each child sprite's sorting order and/or local Z position.

**Unity versions:** developed on 2022.3 LTS, with support for Unity 6 (6000.3+).

## Why

When you scatter a lot of copies of the same sprite in a 2D scene, they tend to draw in a strict, uniform order — which reads as visually flat and repetitive, and can cause obvious sorting artifacts where overlapping sprites clip in an unnatural, identical way. Sprite Depth Randomizer gives each sprite under a parent a randomized sorting order (and a matching local Z offset) so overlaps look organic instead of mechanical.

## Use cases

- **Foliage / clutter scattering** — randomize depth for grass tufts, rocks, bushes, or props dropped into a scene so they don't all overlap identically.
- **Parallax / pseudo-3D layering** — nudge sprites along Z within a layer to fake subtle depth variation without a full 3D pipeline.
- **Auto-randomize on placement** — drop a new sprite into the hierarchy while level-designing and have it randomized automatically, without touching a button.
- **Batch re-randomization** — re-roll an entire group's sorting/depth in one click after adding, removing, or rearranging children.
- **Targeted re-rolls** — re-randomize only the children you have selected, leaving the rest as they are.

## How it works

Attach the `SpriteDepthRandomizer` component to a parent GameObject. Every direct child with a `SpriteRenderer` is a candidate for randomization; `SpriteDepthRandomizer` does not recurse into grandchildren.

### Component fields (`SpriteDepthRandomizer`)

**Sorting Settings**
- `Min` — lower bound (inclusive) of the random sorting order range.
- `Max` — upper bound (inclusive) of the random sorting order range.

**Options**
- `Randomize Sorting Order` — when enabled, the `SpriteRenderer.sortingOrder` of each candidate child is set to a random value in `[Min, Max]`.
- `Randomize Z Position` — when enabled, each candidate child's local Z position is derived from that same random value, so sorting order and depth stay visually consistent with each other. Higher orders get a lower (more negative) Z, and a small random offset keeps children that rolled the same order from sharing an identical depth.
- `Z Spacing` — world-space Z distance between two consecutive sorting orders (default `0.1`). The parent's Z scale is compensated for. Increase it if sprites still swap or clip when the camera moves. Only used when `Randomize Z Position` is enabled.

You can enable either option independently — e.g. randomize only sorting order and leave Z position untouched, or vice versa. If both are off, randomization is skipped entirely.

### Automatic randomization

`SpriteDepthRandomizer` watches its own hierarchy while you're editing the scene. Any time a child is added, removed, or reordered under it, newly added children are automatically randomized; children it has already seen (tracked internally by Transform reference) are left alone, including duplicates (Ctrl+D) which are recognized as new immediately since they get a distinct Transform.
Note: This only happens in **Edit Mode** — it's disabled during Play Mode, so runtime-spawned children (e.g. from a spawner) are never affected.

### Manual randomization

You can force a re-roll at any time, regardless of what's already been randomized. Each action is available as an Inspector button and in the component's context menu (right-click the component header, or use the ⋮ menu):

| Inspector button | Context menu entry | Affects |
| --- | --- | --- |
| **Randomize All Children** | **Randomize All Children Z** | Every direct child |
| **Randomize Selected Children** | **Randomize Selected Children Z** | Only the direct children currently selected |

If no direct children are selected, **Randomize Selected Children** changes nothing and logs a warning.

Both actions are fully undoable as a single step (Ctrl+Z / Cmd+Z reverts the whole batch at once, not one child at a time).

### Hierarchy padlock

Selecting children normally makes the Inspector switch away from the parent. To keep the parent's buttons in view, click the padlock on the right of its Hierarchy row (shown on every GameObject with a `SpriteDepthRandomizer`). This locks an Inspector on that object, so you can select its children and click **Randomize Selected Children**. Click the padlock again to unlock it.

If no Inspector is open, one is opened; if every open Inspector is already locked on something else, one of them is re-locked on this object.

## Setup

1. Add the `SpriteDepthRandomizer` component to a parent GameObject.
2. Parent your sprites (each with a `SpriteRenderer`) under it.
3. Set `Min` / `Max` to the sorting order range you want.
4. Check/uncheck `Randomize Sorting Order` and `Randomize Z Position` depending on which you want affected, and adjust `Z Spacing` if needed.
5. New children are randomized automatically as you build the scene; use the **Randomize All Children** button or context menu entry any time you want to re-roll everything.
6. To re-roll only some children, click the padlock on the parent's Hierarchy row, select the children, and click **Randomize Selected Children**.

## Notes / limitations

- Only direct children are considered — nested grandchildren are not recursed into.
- Children without a `SpriteRenderer` are still eligible for Z randomization but are skipped for sorting order.
- This is an editor-time authoring tool; it has no effect at runtime in a built game.

## License

MIT — see [LICENSE](LICENSE).
