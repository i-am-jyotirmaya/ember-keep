# Home, Campaign and Daily Missions

[Current Home and resource display](../shop/README.md) · [Current Campaign with flock escorts](../campaign-escorts/README.md). The earlier captures below predate the shortcut details and the removal of the separate bonus picker.

**27 December 2026 · Layout A** · [Local Android Test Shop APK](../../../../Builds/Android/EK-Home/Emberkeep-Home-TestShop.apk) · [Verification log](../../implementation-progress.md#layout-a-and-home) · [Earlier comparison](../navigation/README.md)

**Play** opens Home. Tap the picture, text or padding anywhere in a row. The icon and label share one button and move together. The original artwork is in [KeepLandmarks.png](../../../../Assets/Emberkeep/Resources/Emberkeep/KeepLandmarks.png).

![Home on a 1600 × 720 Android emulator with four illustrated rows and Start Campaign](phone-home.jpg)

## Campaign

Select a book to see its chapters. Browse unlocked stages or read without starting a fight. **Close** returns to the same selection and scroll position. **Back** on a chapter returns to Books. **Home** leaves Campaign.

| Android · 1600 × 720 | Android · 1280 × 720 |
| --- | --- |
| ![Book selection with reading options](phone-books.jpg) | ![Frostglass Sea finale with three locked stages](narrow-boss.jpg) |
| ![First chapter and story preview](phone-chapters.jpg) | [Unlocked Stage 2 in Unity at 1280 × 720](chapters.jpg) |

The [returning player’s Home](home.jpg), [Book 3](books.jpg) and [Chapter 7, Stage 2](chapters.jpg) show a progressed Unity profile at 1280 × 720. The gold Home action changes to **Continue**.

## Daily Missions

Before the first clear, [View Chapter 1](phone-daily.jpg) opens a [fight preview](phone-preview.jpg). Android Back returns to the sticker book. [Reminders](phone-reminders.jpg) opens the Android settings for Pip’s reminders. No alerts were enabled for this check.

| Two hits remaining | Fifth stamp earned |
| --- | --- |
| ![Daily mission with six hits in eight and four stamps](progress.jpg) | ![Completed mission with the Fire decal unlocked](complete.jpg) |

These Unity captures use a temporary profile. Five more qualifying hits from 6 of 8 stopped at 8 and awarded one stamp. A simulated new local day reset the goal and preserved the five stamps and Fire decal.

## Verification notes

- The Android screenshots came from the local APK on an API 37 emulator. Both the label and icon opened each of the four destinations. A 960 × 720 resize kept the Campaign selection and controls visible. Physical touch comfort, cutouts and real notification delivery still need device checks.
- The Unity 6000.7.1f1 Game view check forced TextMesh Pro to lay out nine book views and 167 stage previews across 88 chapters. No text overflow was reported. The smallest story and objective type sizes at the equivalent of 1280 × 720 were approximately 15 and 16 pixels. Player reading speed remains untested.
- The Editor checks used the Unity CLI and the existing uGUI implementation. References included Canvas layout and scaling, Rect Transform, Scroll Rect, RectMask2D, Event System, Graphic Raycaster, TextMesh Pro and Screen.safeArea. The Unity CLI and pipeline guides covered connection, compilation, Play Mode, script evaluation and captures.
