# Defesa da Forja — visual 8-bit

Alterações aplicadas diretamente em `C:\Users\rafae\FerreiroClicker`.

- Ferreiro e aprendiz refeitos com formas simples e pixels maiores. Cada um mantém oito direções, incluindo costas, com 64 poses por atlas. Retratos da sala e da partida usam a nova arte.
- Martelo com faces metálicas claras, aro, detalhe central e cabo marcado; preso a um ponto de empunhadura que acompanha preparação, impacto e recuperação. O impacto visual coincide com o instante de dano.
- Animações dos inimigos importadas também com limite de 256×256 por atlas, sem compressão, para manter blocos de pixels simples e legíveis.
- Frames alinhados pelo apoio dos pés e pelo centro da cintura. Recortes respeitam as bordas de cada célula mesmo quando a imagem não é divisível por oito.
- Inimigos mantêm a direção durante pequenos movimentos e perto das fronteiras entre os oito ângulos. A caminhada não reinicia a cada mensagem de rede; a separação usa as posições do início do passo para evitar depender da ordem dos inimigos.
- Ordem de desenho com desempate e desenho dos corpos/câmera na grade de pixels, reduzindo sobreposição instável e cintilação.
- Transição de aproximadamente 0,82 s em faixas de blocos: fecha, troca a paleta com a tela coberta e revela a próxima. Começa no final do intervalo entre ondas. As quatro cores são trocadas juntas, sem interpolar uma paleta na outra.

## Arquivos principais

`Assets/Scripts/ForgeDefense/ForgeDefenseView.cs`: animação, martelo, retratos, desenho e transição.

`Assets/Scripts/ForgeDefense/ForgeDirectionalFrames.cs`: recorte e alinhamento das poses.

`Assets/Scripts/ForgeDefense/ForgeSimulation.cs`: separação estável dos inimigos.

`Assets/Resources/ForgeDefense/Animations8Bit/Blacksmith.png` e `Apprentice.png`: novos protagonistas e respectivas configurações de importação.

`Assets/Editor/ForgeArtPipeline.cs`, `ForgeGameplayTests.cs`, `ForgeAnimationPreview.cs`: importação, verificação e prévia atualizados.

`Assets/Scripts/ForgeDefense/ForgeNetworkSmoke.cs`: captura de sequência do combate e da transição, somente em desenvolvimento.

## Como experimentar

Feche as instâncias antigas e abra novamente `C:\Users\rafae\FerreiroClicker\Builds\ForgeDefense\FerreiroClicker.exe`. O rodapé da versão nova mostra **v4 / 8-BIT**. Uma janela já aberta continua executando a versão anterior.

Para duas pessoas no mesmo PC, rode uma instância no Editor e outra no executável, ou abra o executável duas vezes. Na primeira crie a sala; na segunda entre pelo código. Ambos marcam pronto e o host inicia. Cada janela recebe comandos quando está em foco; para jogar simultaneamente, use também um controle ou outro computador.

No Unity: **Tools > Defesa da Forja > Prévia das animações** permite selecionar oito direções e ver caminhada, preparação, impacto e dano.

## Verificação

Build Windows concluído sem erros de compilação. Testes de oito direções, costas distintas, atlas 8-bit, apoio dos frames, preparação antes do dano, combo, esquiva, reanimação e serialização aprovados. Partida real de Host/Client via Relay terminou em vitória com 625 de recompensa em ambas as instâncias; cliente com 100 ms de atraso e 5% de perda de mensagens simulados na aplicação. Capturas reais do jogo foram usadas para conferir combate e mudança de paleta.

O teste foi realizado em duas instâncias no mesmo computador. Redes de dois computadores físicos não foram testadas nesta revisão.


As sprites novas foram geradas com a ferramenta integrada Imagegen. O conjunto de prompts está em `Prompts-sprites-8bit-v4.md`, ao lado deste documento. Cópias dos atlases: `Ferreiro-8bit-v4.png` e `Aprendiz-8bit-v4.png`. A captura `Combate-8bit-v4.png` mostra o jogo recompilado; `Transicao-8bit-v4.png` mostra o fechamento em blocos.
