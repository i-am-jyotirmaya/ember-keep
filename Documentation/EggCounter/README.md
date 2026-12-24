# Pip’s egg counter

[Mouse aim](aim.jpg) · [Full basket](full.jpg) · [Empty basket](empty.jpg) · [Left tower](west.jpg) · [Right tower](east.jpg)

Pip’s cart carries a badge showing the next shell, the number of eggs remaining and the maximum capacity. The last two eggs turn the count coral. The aiming ring has one lit mark per remaining egg. At capacity the counter turns gold. **Eggs full** opens alongside the count when you fill the basket or try to catch another live hen. Shoot once to clear it. A roast can still heal Pip.

## Unity checks

The existing [SampleScene](../../Assets/Scenes/SampleScene.unity) uses uGUI and TextMesh Pro. [Hud.cs](../../Assets/Emberkeep/Runtime/Hud.cs) builds the badge from the battle panel at runtime. [Siege.cs](../../Assets/Emberkeep/Runtime/Siege.cs) owns the count and message timer. [Fireworks.cs](../../Assets/Emberkeep/Runtime/Fireworks.cs) draws the marks and moves the attack warning above the touch controls near the towers. No new packages or scene edits were needed.

- [Playtest.cs](../../Assets/Emberkeep/Tests/Playtest.cs) passed the combat checks, including a partial pickup at 11, expiry of the full notice, a refused catch at 12, firing, and collecting the retained hen.
- At 12 eggs, a roast took Pip from 4 to 4½ hearts. The next shot after a rejected live pickup cleared the message and showed 11/12.
- The first layout put the count under the hearts. Moving it to the cart kept it in view while aiming. A second review revealed the net overlapping the attack marker near the right tower. The final captures show both touch layouts with the warning above the buttons.
- Unity Game view captures were reviewed at 1920 × 1080 with simulated input and combat states. The 78 × 38 number field and 134 × 38 message field fit without text overflow. The scene had one EventSystem using InputSystemUIInputModule.

## References consulted

The UI workflow used `create-ui.md`, `ugui-skill.md`, `ui-visual-design.md` and `unity-cli-commands.md`. The installed uGUI pages were Canvas, Designing UI for Multiple Resolutions, Canvas Scaler, Basic Layout, Rect Transform, Safe Area, TextMesh Pro, Event System, Input Modules and Graphic Raycaster.

The Unity CLI and Pipeline workflow used `integration-advanced.md`, `playmode-verification-loop.md`, `connectivity.md`, `editor-lifecycle-and-observability.md`, `scripts.md`, `build-and-compilation.md`, `wait.md`, `runtime.md` and `capture.md`.
