# Defesa da Forja — animação e combate v3

## Animações

Os dois ferreiros, goblin, esqueleto, orc e cavaleiro receberam folhas próprias com **64 frames cada: 384 frames ao todo**. Cada folha tem oito orientações: frente, costas, dois perfis e quatro diagonais.

Cada orientação possui repouso, quatro poses de caminhada, preparação do golpe, impacto e reação a dano. O jogo escolhe a orientação do deslocamento ao andar; durante o ataque, usa a orientação da mira. As vistas de costas mostram a nuca, as tiras do avental, o cabelo ou a capa do personagem. Os frames não dependem de espelhar uma única vista.

Os pés usam uma referência comum de alinhamento e a escala é calibrada pela área opaca da primeira pose. As quatro cores continuam sendo trocadas pelo shader a cada onda. A queda usa o frame de dano com rotação e encolhimento; não é uma animação de morte com vários desenhos exclusivos.

Para conferir no Unity, abra **Tools > Defesa da Forja > Prévia das animações**. É possível selecionar a direção, ativar o giro automático e alternar caminhada, descanso, preparação, impacto e dano. A prévia foi deixada aberta mostrando a caminhada de costas.

## Combate

- A martelada agora tem preparação, impacto e recuperação. O dano só é aplicado no impacto.
- A sequência de três golpes termina com um golpe mais forte, maior alcance e maior empurrão. Uma pausa reinicia a sequência.
- Os inimigos reagem ao impacto. O orc resiste à interrupção dos golpes comuns; o terceiro golpe pode interrompê-lo. O boss mantém o peso de seus ataques.
- Os ataques inimigos mostram um círculo de preparação no chão. O alvo fica marcado naquela posição, permitindo sair da área antes do impacto.
- **Shift ou botão direito do mouse:** esquiva na direção do movimento, com recarga de 1,5 segundo e proteção durante a esquiva.
- **Segurar E perto do parceiro caído:** reanimação em 1,5 segundo, retornando com 40 HP. Se os dois caírem, a defesa termina.
- As ondas misturam tipos de inimigo; o boss chama dois reforços quando chega à metade da vida.
- Os inimigos se afastam levemente uns dos outros para reduzir empilhamento. Impactos têm som, partículas, números de dano e tremor curto de câmera.

WASD/setas continuam movendo; mouse mira; Espaço/clique atacam. No gamepad, botão leste esquiva e botão oeste reanima. Os menus usam mouse.

## Multiplayer e testes

O host continua calculando dano, esquiva, recarga, preparação de ataques e reanimação. Os novos estados são enviados no protocolo binário. A previsão de movimento do Client usa a mesma função de deslocamento da esquiva usada pelo host.

O protocolo foi atualizado: **use o executável novo nas duas instâncias**, copiando a pasta completa `C:\Users\rafae\FerreiroClicker\Builds\ForgeDefense` para outro computador.

Foram aprovados os testes de oito direções, preparação/impacto, sequência de três golpes, empurrão, recarga/distância/proteção da esquiva, saída da área marcada, reanimação e serialização dos estados de combate. O snapshot com 32 inimigos ficou em 1075 bytes.

Partidas com dois processos, incluindo esquiva transmitida pelo host, terminaram com vitória e 625 ouro nos dois lados. Foram testados Relay e conexão local com atraso/perda simulados. Esses testes não gravam recompensas no save do usuário. A prévia e uma captura da arena também foram inspecionadas visualmente. Ainda não foi realizada uma partida humana em dois computadores físicos distintos.

## Arquivos

Folhas de animação em `C:\Users\rafae\FerreiroClicker\Assets\Resources\ForgeDefense\Animations`:

- `Blacksmith.png`
- `Apprentice.png`
- `Goblin.png`
- `Skeleton.png`
- `Orc.png`
- `Knight.png`

As referências estáticas originais foram preservadas. As novas folhas foram criadas com o **Imagegen integrado**, usando as imagens existentes como referência de identidade. A especificação e os prompts estão no arquivo `Prompts-animacoes-v3.md` entregue junto deste guia.

Código principal alterado: `ForgeSimulation.cs`, `ForgeDefenseSession.cs`, `ForgeWire.cs`, `ForgeDefenseView.cs`, `ForgeNetworkSmoke.cs` e o novo `ForgeDirectionalFrames.cs`. No Editor: `ForgeAnimationPreview.cs`, `ForgeGameplayTests.cs`, `ForgeArtPipeline.cs` e `ForgeSetup.cs`.
