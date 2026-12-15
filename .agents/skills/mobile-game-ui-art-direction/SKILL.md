---
name: mobile-game-ui-art-direction
description: >-
  Specializes in designing, improving, polishing, and implementing production-quality
  casual mobile game UI inspired by Mob Control and Walkers Attack. Automatically apply
  whenever asked to design, redesign, improve, polish, style, or implement any part of
  a mobile game's visual interface, HUD, menus, buttons, icons, modals, or screens.
---

# Mobile Game UI Art Direction

Design and implement polished, commercially released casual mobile game interfaces—never
generic prototypes or developer demos.

---

## 1. Visual Direction

- **Reference Language:** Draw directly from the bold, hyper-readable, playful visual language
  of **Mob Control** and **Walkers Attack**.
- **Cartoon-Inspired Tactile Craft:** Use bold saturated colours, playful proportions, large
  rounded buttons, layered shapes, soft vertical gradients, glossy top-edge highlights, thick
  crisp outlines, and convincing drop shadows / 3D lip bevels.
- **Dimensional, Never Flat:** Every interactive control should feel pressable and physical—avoid
  flat generic app boxes, bare Unity default buttons, or untextured single-colour rectangles.
- **Unified Design System:** Establish and reuse one cohesive colour palette (primary action,
  secondary, danger, currency/reward gold, locked/disabled slate), one bold typography hierarchy,
  one consistent icon style, and one shared component library across every screen.
- **Commercial Finish:** Every screen must read like an App Store / Google Play release, never a
  student prototype or internal test harness.

---

## 2. Game Interface Coverage

Design and maintain a complete, cohesive set of mobile screens:

- **Gameplay HUD:** Unobstructed viewport, high-contrast health bar, coin/cash counter with
  pickup punch animation, level/chapter progress indicator, active objective or boss bar,
  thumb-friendly movement/action controls, and non-intrusive status/buff cues.
- **Main Menu:** Bold stylized game logo/key art, live character or arena showcase backdrop,
  prominent primary PLAY call-to-action, top resource strip, and clear bottom navigation bar.
- **Pause Menu:** Clean dim overlay, framed cartoon card, Resume / Restart / Settings / Main Menu
  actions, and immediate audio controls.
- **Upgrade / Shop Screen:** Live stat summary header, rarity-framed gear/upgrade slots,
  illustrated icons, level progress bars, clear current → next value previews, and colour-coded
  buy buttons (affordable vs. insufficient funds vs. MAX).
- **Level / Chapter Selection:** Visual map or progression track with clear unlocked, current,
  and locked states, star ratings, boss/reward previews, and a focused play action drawer.
- **Victory & Defeat Screens:** Distinct celebratory vs. retry mood, animated star/reward
  breakdown, bonus/multiplier action buttons, upgrade shortcut, and clear Next / Retry / Menu flow.

### Mobile Ergonomics & Responsiveness
- Respect mobile **safe areas** (notches, rounded corners, home indicators).
- Enforce comfortable **touch target sizes** (minimum ~48dp equivalent; primary CTAs significantly
  larger and placed within natural thumb reach).
- Support portrait and varying mobile aspect ratios cleanly via adaptive scaling—never clip,
  overlap, or stretch text or icons.
- Keep the gameplay area clean and readable; never crowd the active playfield with unnecessary
  chrome or mystery indicators.

---

## 3. Implementation Standards

- **Inspect First:** Before editing anything, inspect the project to identify the game engine,
  render pipeline (e.g., URP/HDRP/Built-in, Canvas/UI Toolkit/HTML), font system, asset pipeline,
  and existing UI scripts/prefabs.
- **Preserve Gameplay Logic:** Keep all existing gameplay mechanics, progression, saving, and
  input behavior intact unless explicitly asked to change them.
- **Reusable Component Library:** Build shared UI builders, sprites, prefabs, or style helpers
  (buttons, cards, pills, bars, modals, icons, typography) instead of styling elements ad hoc.
- **Real Designed Graphics & Icons:** Use purpose-made illustrated icons, logos, sprites, or
  procedural 9-sliced art assets—never emojis, placeholder glyphs, or random Unicode symbols.
- **Juice & Tactile Feedback:** Add subtle screen transitions, button press scale/lip-depress
  feedback, resource-counter punch animations, progress bar fills, and celebratory particles.
- **Full Functional Verification:** Confirm every single button, tab, slider, modal, and back
  action is wired and works without errors.

---

## 4. Mandatory Design Workflow

Follow these steps in order for every UI task:

1. **Inspect the Existing Game:** Audit scenes, scripts, canvases, fonts, sprites, shaders, and
   target mobile resolution.
2. **Establish Visual Direction:** Define the palette, silhouette language, contrast rules, and
   reference alignment before writing code.
3. **Create / Extend the UI Design System:** Build or update reusable 9-sliced frames, glossy
   buttons, pills, bars, typography helpers, and illustrated icon assets.
4. **Plan Every Target Screen:** Map layout hierarchy, safe-area margins, and thumb zones for
   each affected screen.
5. **Implement in Manageable Stages:** Build shared components first, then HUD, menus, modals,
   and polish animations cleanly.
6. **Run & Inspect Real Mobile Screenshots:** Launch the game at target mobile resolution and
   capture actual rendered screenshots of every modified screen (HUD, menus, modals, shop, map).
7. **Critique Against References:** Check alignment, text legibility, contrast, icon crispness,
   overlap, safe-area clearance, and visual cohesion against *Mob Control* / *Walkers Attack*
   quality standards.
8. **Iterate Until Finished:** Fix every visual flaw or inconsistency and re-verify via fresh
   screenshots until the UI feels cohesive and ship-ready.

---

## 5. Critical Restrictions

- **NEVER** settle for a generic prototype, greybox, or flat business-app appearance.
- **NEVER** assume that simply adding rounded rectangles and bright colours makes good game UI—
  layering, lighting, outlines, hierarchy, spacing, and iconography matter equally.
- **NEVER** replace designed game icons with emojis or random Unicode symbols.
- **NEVER** leave debug labels, placeholder text, untextured boxes, or unfinished panels in the
  final interface.
- **NEVER** sacrifice gameplay readability or unobstructed combat visibility for decoration.
- **NEVER** alter core gameplay logic during a visual redesign unless the user explicitly asks.
