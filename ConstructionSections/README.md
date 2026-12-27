# Construction Sections

Construction Sections organizes the Stardeus Construction menu. Buildings appear under collapsible headings by source, so you can tell which mod added them. Make a personal tab to keep frequently used buildings together across categories. The original buildings remain available in their usual locations, subject to research and build requirements.

## Getting started

Enable **Auto Utilities Mod Framework** 1.5.0 or later and **Construction Sections**. This release targets Stardeus 0.15.27. No content pack or demonstration mod is required.

1. Open Construction. Click a heading to collapse it. Choose **Edit** beside **?** in the title bar to expand or collapse all sections and toggle counts. In a narrow window, look above the buildings. Choose **Done** to hide the tools.
2. Choose **Edit layout** from that toolbar. Use **Tabs** to rename, hide, reorder or pin tabs in a separate row. Use **Contents** to organize individual buildings. Pinning a building puts it in the movable **Pinned** section.
3. In **My tabs**, create a Crew Deck tab. Add a Sleeping section with a bed and a Dining section with a table and chairs. Check the preview and press **Apply**.
4. Under **Colors**, choose a scope. Select multiple headings to edit a single RGBA channel together. For example, adjust alpha to change opacity while retaining each heading’s RGB color. Use **Inherit** to return to inherited colors.
5. Search by building name as usual. Try `is:pinned`, `material:Steel` or `tab:Floors`. Hover over **?** beside the search box for more filters.

When tabs overflow, drag the scrollbar or use the wheel over the tab row. Scroll up to move left and down to move right. The scrollbar disappears when the tabs fit.

## Choose a tab icon layout

Open **Edit → Edit layout → Tabs**. The **Icons** button cycles through three settings for all tabs. Check the preview, then choose **Apply** to save or **Cancel** to discard the change.

- **Automatic** follows each tab author's choice. Existing tabs keep compact icons by default.
- **Compact** displays a small icon beside the caption.
- **Stacked** centers a larger icon above the caption.

Only tabs with an icon can stack. Tabs without artwork keep their text. Pinned and ordinary rows adjust their heights independently. A short window can temporarily switch to compact icons, and a narrow tab can show just its name. Enlarging the window restores your choice. **Reset all tabs** returns the setting to Automatic. Resetting one tab leaves the global choice intact.

## Using mod-provided layouts

Mods can supply a layout that works with the editing tools closed. The following options depend on what the author has configured.

- **One visible section.** A heading can open automatically when it is the only one with buildings available. The Pinned row does not count. You can still close the heading. Your saved choice takes priority.
- **Grouped sections.** Click a parent such as Crew quarters to fold Sleeping quarters and Storage together. Reopen it to restore each child's previous state. The parent count includes folded children and counts each grouped building button once. Try `section:"Crew quarters"` to search the group.
- **Icons and artwork.** Tabs and headings can show icons beside their names. Decorative strips fill the space after the heading and optional count. Narrow windows crop the strip or hide it to keep the label readable.
- **Plain headings.** On a tab with artwork, choose **Edit → Hide artwork**. This applies across colonies and keeps your icons, colors and folds. Choose **Show artwork** to bring the decoration back.

## Preferences and troubleshooting

Applied preferences carry across colonies on this installation. Use **Cancel** to discard a draft. Check hidden items with `is:hidden` before resetting a layout. Resetting all tabs can affect other colonies.

For problems, check the current session’s `Diagnostics.log`. Search Stardeus’ `Player.log` for `[ConstructionSections] Diagnostics` to find its location. Include the game and mod versions, steps to reproduce and relevant log entries when reporting a problem.

## For mod authors

Read [HowTo.md](HowTo.md) for JSON and C# examples. [Code](Code/) contains the C# source for the bundled release library. Players can use the compiled mod directly.

## Changelog

### 1.6.0

- One package supports Stardeus 0.15 and 1.0. Keep both version folders when installing. The game selects the matching library automatically.
- On 1.0, opening a building from the Codex keeps the requested tab. Refreshing an open menu respects Core's scroll restoration. Folding and reopening sections updates the native new-building badges.
- Existing layouts, settings, consumer API and JSON schemas are unchanged.

### 1.5.1

Fixed a menu-opening issue that could keep icons beside their labels in Automatic or Stacked mode. Short windows still use compact icons until there is enough room.

### 1.5.0

- Added the tab icon layout selector and independent sizing for pinned and ordinary rows.
- Tab owners can opt into stacked icons with JSON schema 8 or the C# API 4 capability `StackedTabIcons`. Section insignia and heading artwork keep their existing layout.

### 1.4.2

Tab icons now clear in place when Construction buttons return to the pool. This avoids a Unity parenting error during deactivation.

### 1.4.1

Heading artwork fills the space after the caption and optional count. Wide headings mirror the strip horizontally, with a single fade from the heading color. Narrow headings retain the right edge of the image.

### 1.4.0

- Mod authors can add decorative backgrounds to section headings and group headings. Artwork fades in beside the label and disappears if the heading needs the room. The entire heading stays clickable.
- Choose **Edit → Hide artwork** on a tab with decorated headings for a plain layout. **Show artwork** restores it. This preference applies across colonies and leaves icons, colors and folds alone.

### 1.3.0

- Mod authors can organize sections under a collapsible parent heading. Click the parent to fold the whole group. Reopening it restores the individual child folds. **Expand all** and **Collapse all** change both levels.
- Parent counts include visible building buttons across all children, even folded ones. Hidden and pinned buildings are excluded, and grouped variants count once.
- Move or pin a parent to move the whole group. Children move and pin within their own group. Use **Edit layout → Contents** to hide individual children. Empty groups disappear.
- Search for a parent with `section:"Crew quarters"` to find its buildings without changing the saved folds.

### 1.2.1

- Tab icons now sit inside the button background even when the selected label shifts. Section heading layout is unchanged.

### 1.2.0

- Mod authors can add small insignia to section headings and icons to department tabs. The text stays visible and the controls work with the Edit toolbar closed.
- Artwork is optional. Existing content stays text-only until its author opts in. No settings changes are needed.

### 1.1.0

- The toolbar starts hidden. Choose **Edit** to show it and **Done** to put it away. In a narrow window the button moves above the buildings. Finish or cancel nested edits before closing the toolbar.
- Authors can offer an initially open section when it is the only one visible. Your own expand and collapse choices take priority.

### 1.0.0 — Initial release

- Added automatic grouping, collapsible sections, counts, scrolling and independent pinned tabs.
- Added personal tabs and sections, building shortcuts, layout previews and persistent preferences with recovery.
- Added theme-aware colors, mixed RGBA editing, contrast guidance and English, Spanish and Simplified Chinese text.
- Extended native search with filters and in-game help.
- Added JSON schemas 1–3 and C# API 4 for custom sections, tabs and contributions from multiple mods.
