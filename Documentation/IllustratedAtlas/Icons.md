# Keeper icons

The built-in image generation tool produced a [transparent sheet of 16 icons](../../Assets/Emberkeep/Resources/Emberkeep/KeeperIcons.png). [KeeperIcons.cs](../../Assets/Emberkeep/Runtime/KeeperIcons.cs) defines the region for each painted silhouette. The importer enables mipmaps on this sheet so it works at both card and counter sizes.

## Generation prompt

```text
Use case: stylized-concept. Create a single square video game inventory sprite atlas, 4 columns and 4 rows, exactly 16 separate isolated icons on a transparent background, equal size cells with no visible grid, no frames or tiles. Each object centered in its own square with generous clear margins on ALL sides, no overlap, nothing cropped. Glossy, gorgeously painted whimsical storybook fantasy game UI art. Charming boldly simplified shapes, dark indigo outlines, saturated luminous colors, warm amber edge highlights, glinting gold trim, sculpted dimension with crisp shadows. Objects must read well even at 36px. No text, no letters, no numbers, no stickers or shadows outside icons. 
Row 1 from left to right: single round thick bright gold coin with embossed four point glint; cluster of jagged indigo iron ore rocks with silvery blue facets and bright amber veins; ruby red heart medallion with small white wings edged in gold for revival; bright turquoise cut diamond jewel.
Row 2: chunky upward-pointing short brass egg cannon on a dark wooden base; cobalt kite shield with gold wings and cyan gem; plump woven basket of three white eggs; fast little wooden wheeled cart with gold fittings and speed marks.
Row 3: adorable plump cream-colored hen with red comb and yellow beak; deep turquoise fish-scale breastplate edged with gold; treasure chest spilling gold coins and purple ore chunks; royal purple ticket with a golden bell emblem and gold edges.
Row 4: gleaming plump gold five-point star; closed brass padlock with big keyhole; a guardian bundle of golden knight helm grouped with small blue shield and cannon; open illustrated antique storybook with red ribbon bookmark. Perfectly aligned 4 x 4 sprite sheet.
```

## Star guide

The [four-symbol sheet](../../Assets/Emberkeep/Resources/Emberkeep/AtlasSymbols.png) supplies the trophy, target, heart and information emblem. The gold [inline divider](../../Assets/Emberkeep/Resources/Sprite%20Assets/StarDivider.asset) uses the same [spark](../../Assets/Emberkeep/Interface/spark.asset) as the footer.

### Generation prompt

```text
Draw a square transparent 2 by 2 sprite sheet of exactly FOUR separate premium hand-painted colorful fantasy mobile game UI icons. Each icon in the center of its own equal-sized quadrant, precisely centered at .25/.25, .75/.25, .25/.75, .75/.75, all four at equal apparent size. Each icon spans 78 percent of its invisible quadrant, leaving visible transparent padding all around. No grid, no frame, no ground, no text except the single info letter. Rich warm polished gold bevels, enamel, vibrant clear saturated colors, bold dark navy outlines and shadows confined within the object. Hand-painted fairytale action adventure style, very readable as small 40-pixel HUD icons. Strong simple silhouettes, big glossy highlights.
TOP LEFT: A gleaming GOLDEN WINNER'S TROPHY CUP viewed head-on, chunky double curved handles, golden star embossed on bowl, a small dark blue enamel pedestal base. Top right: ROUND ARCHERY TARGET with ivory and bright red concentric rings, thin gold rim and a short arrow with bright cyan feathers lodged in the very center from top right. No stand. Bottom left: a single RED glossy ruby HEART LIFE icon with a thin gold rim and bright highlight. Strong simple heart silhouette, no wings, no crown, no decorations. Bottom right: blue enamel round INFORMATION medallion with bright royal blue center, thin gold rim, very clear and large LOWERCASE ivory white “i” information symbol centered. These four items only, on fully transparent alpha, no backdrop.
```
