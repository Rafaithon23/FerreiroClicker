# Prompts das animações v3

Ferramenta: Imagegen integrado, com transparência solicitada. Novas folhas baseadas nas referências estáticas existentes; originais preservados.

## Prompt comum

PRODUCTION GAME SPRITE ATLAS. Use supplied image ONLY as reference for character identity and four-color pixel style. Create a new SQUARE atlas of EXACTLY 8 COLUMNS by 8 ROWS: 64 separate full-body sprites. Genuine transparent alpha background. Same size rectangular cells throughout, identical character scale and feet baseline in every cell, generous transparent padding, no contact across cell boundaries. EACH ROW IS A DIFFERENT FACING DIRECTION, in this EXACT order from top to bottom: row1 SOUTH, directly facing camera, face visible; row2 SOUTH-WEST, front three-quarter facing left; row3 WEST, strict left profile; row4 NORTH-WEST, back three-quarter facing left, back visible; row5 NORTH, DIRECT BACK VIEW, face completely invisible, back of head and back of clothing visible; row6 NORTH-EAST, back three-quarter facing right; row7 EAST, strict right profile; row8 SOUTH-EAST, front three-quarter facing right. The north-facing row MUST depict the BACK, absolutely no eyes or face. Across EVERY row the 8 columns are poses in this exact order: 1 neutral idle, 2 walking left foot forward, 3 walking passing pose, 4 walking right foot forward, 5 second walking passing pose, 6 attack WIND-UP lifting arms/weapon back, 7 attack IMPACT thrusting arms/weapon forward, 8 hurt recoil. Walking has genuinely different arm/leg poses, not copies of idle. Attack direction matches each row. All drawings crisp charming 16-bit pixel art with thick dark outline, flat clusters, no gradients, no shadows outside sprite, NO text, NO labels, NO drawn grid or frame. Strict colors #21152f #663978 #bb88bd #fff0cf. Preserve the reference character proportions and visual identity. No background scene, no UI. Prioritize accurate directional views and strict grid alignment. Output only the complete 8x8 square sprite atlas.

## Complementos por folha

- **Blacksmith** — SELECT ONLY the bearded blacksmith on the LEFT of the reference. Cream beard, topknot, dark apron, thick arms. No weapon: game attaches hammer separately. In BACK views show dark apron straps crossing his back and his topknot, no beard or face.
- **Apprentice** — SELECT ONLY the female apprentice in the MIDDLE of the reference. Ponytail, goggles on forehead, tunic and dark apron. No weapon: game attaches hammer separately. In BACK views show the back of her ponytail, tunic and apron straps, no face.
- **Goblin** — SELECT ONLY the FIRST goblin on the far LEFT of reference. Pointed ears, patched hood, hooked nose and cleaver. Include his cleaver, animate the weapon. Back views show back of hood and tunic, NO face. No other enemy.
- **Skeleton** — SELECT ONLY the SECOND enemy, the skeleton warrior with crested helmet, sword and round shield. Include sword/shield. Back views show back of helmet and spine and shield strap, NO face or eye sockets. No other enemy.
- **Orc** — SELECT ONLY the THIRD enemy, the massive ORC brute. Preserve tusks, mohawk, heavy spiked gauntlets and large club. Include his club in all poses and animate a heavy slam. Back views show his muscular back/armor and mohawk, NO face or tusks. No other character.
- **Knight** — SELECT ONLY the FOURTH enemy, the dark knight BOSS on the far RIGHT. Preserve horned helmet, ornate heavy armor, cream diamond symbols, flowing cape and huge sword. Include sword, use overhead slash in attack frames. Back views show back of horned helmet and long cape, NO front visor/face. No other character.

Para Goblin/Skeleton, o trecho ‘lifting arms/weapon back’ foi substituído por ‘lifting weapon back’, e ‘thrusting arms/weapon forward’ por ‘slashing weapon forward’.

Referências: `Assets/Resources/ForgeDefense/Heroes.png` para os dois jogadores; `Assets/Resources/ForgeDefense/Invaders.png` para os quatro inimigos. Saída: pasta `Assets/Resources/ForgeDefense/Animations` dentro do projeto.

