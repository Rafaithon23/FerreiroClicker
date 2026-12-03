# Defesa da Forja — revisão v5

Projeto: `C:\Users\rafae\FerreiroClicker`.

## O que mudou

- Arte detalhada anterior restaurada nos seis personagens, na sala e nos retratos. As sprites simplificadas não são usadas pelo jogo.
- Protagonistas reduzidos de 1,55 para 1,12 unidades de altura, aproximadamente 28%. Martelos, sombras e nomes acompanham a escala.
- Martelo com preparação curta, aceleração no golpe, pausa no impacto, rebote e recuperação. A arma permanece ligada à empunhadura em cada direção. O rastro curto segue a trajetória real da cabeça do martelo e aparece apenas durante o golpe.
- Dash com compressão inicial, inclinação, mudança de pose, alongamento conforme a direção, ecos da silhueta e linhas curtas de velocidade. Recupera a postura ao terminar. O movimento não espera a animação e a distância de esquiva permanece a mesma.
- Brilhos do cenário usam um tom intermediário da própria paleta, reservando o tom mais claro para personagens, armas e avisos. A iluminação do piso é preservada.
- Forja com recorte pontilhado quando esconde um jogador vivo atrás dela. O recorte mantém a paleta de quatro cores.
- Avisos dos inimigos com contorno escuro e limite correspondente à área real do golpe; nomes e números de dano com contorno; instruções maiores e mais legíveis.
- Transição entre paletas e correções de estabilidade dos inimigos preservadas.

## Referências consultadas

[Slynyrd — Top Down Character Attack Animation](https://www.slynyrd.com/blog/2025/5/23/pixelblog-56-top-down-character-attack-animation): estudo de ataques em oito direções, com fases e tempos diferentes. A aplicação aqui usa preparação, aceleração, impacto sustentado, rebote e recuperação, adaptados ao tempo de dano que o jogo já usa. O rastro fica restrito ao trecho rápido do ataque.

[Saint11 — artigos de pixel art](https://saint11.art/pixel_art_articles/): catálogo de estudos de animação, agrupamento de pixels, cores e sombreamento. Referência adicional de fundamentos visuais.

## Arquivos principais

- `Assets/Scripts/ForgeDefense/ForgeCombatMotion.cs`: tempos visuais do martelo e fases do dash.
- `Assets/Scripts/ForgeDefense/ForgeDefenseView.cs`: escala, empunhadura, rastros, legibilidade, ocultação da forja e HUD.
- `Assets/Shaders/FourColor.shader`: cenário discreto e recorte pontilhado sem acrescentar cores.
- `Assets/Editor/ForgeArtPipeline.cs`: restaura a resolução original das animações detalhadas.
- `Assets/Editor/ForgeAnimationPreview.cs`: prévia usa novamente a arte detalhada.
- `Assets/Editor/ForgeGameplayTests.cs`: verificações de impacto do martelo, recuperação e deformação do dash.
- `Assets/Scripts/ForgeDefense/ForgeNetworkSmoke.cs`: capturas do dash para inspeção no executável de desenvolvimento.

## Para testar

Feche as janelas antigas e abra novamente `C:\Users\rafae\FerreiroClicker\Builds\ForgeDefense\FerreiroClicker.exe`. O rodapé identifica **v5**.

Use **Shift** ou botão direito para esquivar e **Espaço** ou botão esquerdo para atacar. Experimente atacar para frente, para os lados e de costas. Ande atrás da forja para conferir a visibilidade do personagem.

Para duas instâncias, crie uma sala em uma janela e entre pelo código na outra, marque pronto nas duas e inicie pelo host. Também funciona Editor + executável. Cada janela recebe teclado e mouse quando está em foco.


## Verificação

Build Windows concluído sem erros de compilação ou shader. Testes de combate, direções, serialização e animação aprovados: o martelo mantém a pose no instante de dano e retorna ao repouso; o dash comprime, alonga conforme a direção e recupera a escala normal. Partida Host/Client real pelo Relay terminou com vitória e 625 de recompensa nas duas instâncias, incluindo cliente com 100 ms de atraso e 5% de perda de mensagens simulados na aplicação. Foram inspecionadas capturas reais do martelo, dash e transição. O teste foi em duas instâncias do mesmo computador.
