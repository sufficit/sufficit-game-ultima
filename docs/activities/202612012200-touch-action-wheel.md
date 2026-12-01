# Touch action wheel

## Investigation

Touch had three separate buttons above the movement stick (Dançar, Gesto, Pegar) and no way to crouch, sit,
lie down or crawl, which the keyboard has on C, F, Z and X. More buttons would not fit a phone.

Radial menus are the common answer in games and in the research on pie and marking menus. The points kept here:

- few slices, eight at most, in fixed positions so the direction can be learned
  ([pie menu](https://en.wikipedia.org/wiki/Pie_menu),
  [gesture-based radial menus](https://lmjabreu.com/post/gesture-based-radial-menus));
- an inactive centre that backs out without choosing ([pie menu](https://en.wikipedia.org/wiki/Pie_menu),
  [Steamworks radial menus](https://partner.steamgames.com/doc/features/steam_controller/radial_menus));
- selection by the direction of a straight drag, with the menu as a visual aid
  ([marking menu](https://www.wikiwand.com/en/Marking_menu)).

## Changes

- One **Ações** button replaces the three. Holding it opens a wheel of seven actions: Pegar at the top, then
  clockwise Dançar, Gesto, Sentar, Deitar, Rastejar and Agachar. Dragging toward an action highlights it and
  lifting the finger runs it. Lifting within 30 px of where the finger went down cancels.
- A tap shorter than 320 ms leaves the wheel open, so an action can be tapped; a tap outside or Esc closes it.
- The drag is measured from where the finger went down. The wheel is drawn pulled in from the screen edge, so
  measuring from its centre would pick an action before the finger moved.
- Each action sends the same key as the keyboard; the engine is unchanged. Touch gains the four postures.
- `touch-wheel.js` and `touch-wheel.css` hold the wheel; `game.js` stays under its line ceiling.

## Validation

- `tests/touch-wheel.test.mjs`: slice by direction, the dead zone, and the wheel kept whole on screen.
- Phone-sized pages, portrait 412×915 and landscape 915×412 with touch: nothing is selected on opening,
  dragging down and right picks Sentar, the avatar's head drops from 1.59 m to 0.92 m and the wheel closes.
- E2E `poses` (main and worker), now dancing through the wheel, and `mobile-layout` pass.
- RulesSmoke and `node --test tests/*.test.mjs` (36) pass.

## Limitations

- The button sits 47 px from the left edge in portrait, so the leftward actions (Rastejar, Agachar) have a
  short drag.
- Gesto still cycles through the gestures; each gesture is not its own slice.
- The gamepad has no wheel.
- Checked in an emulated phone, not on a device.
