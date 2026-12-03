# Defesa da Forja — versão 2

Projeto: `C:\Users\rafae\FerreiroClicker` • Unity 6000.5.9f1.

## Como jogar online

Use a versão atualizada nos dois lados. O executável fica em `C:\Users\rafae\FerreiroClicker\Builds\ForgeDefense\FerreiroClicker.exe`.

1. Abra pelo menu do clicker, no botão **Defesa da Forja / Coop online**.
2. O host clica em **Criar sala** e compartilha o código exibido.
3. O parceiro cola esse código e clica em **Entrar**.
4. Os dois clicam em **Estou pronto**; o host clica em **Iniciar defesa**.
5. WASD/setas movem. Mouse mira. Espaço/clique atacam. Gamepad funciona no combate: analógico esquerdo move, direito mira, botão inferior/gatilho direito atacam. Os menus usam mouse.

Se a conexão falhar, use **Cancelar / Nova sala** e tente novamente. Um código pertence à sala atual: se o host recriar a sala, compartilhe o código novo. O campo aceita letras minúsculas/maiúsculas. Códigos malformados são recusados antes de chamar o serviço; códigos inexistentes/expirados recebem mensagem específica.

Se sua rede bloquear o caminho padrão, ative **Modo de compatibilidade de rede** nos dois lados antes de criar/entrar. O caminho padrão usa Relay/DTLS; a compatibilidade usa Relay/WebSocket seguro (WSS).

Para testar no mesmo computador, abra Editor + executável ou dois executáveis. A autenticação usa perfis independentes por instância, sem precisar configurar parâmetros. Para teste sem internet, há **Teste local**, com Host/Client em 127.0.0.1:7777. O progresso do clicker continua no save local do jogo; para testar recompensas individuais, prefira dois computadores.

## O que mudou

- Oficina completa em pixel art, dois ferreiros distintos, forja central e quatro tipos de inimigo com transparência real.
- Tela de sala própria, indicação de jogadores prontos, mensagens de conexão, HUD de vida, resultado e opção de jogar novamente.
- Martelo próprio com arco de ataque, pequenas animações de movimento, partículas de impacto, números de dano, tremor curto de câmera e sons da interface/ondas.
- Cinco paletas distintas: roxo/creme, verde/menta, azul/ciano, vermelho/laranja e magenta/rosa.
- Shader faz lookup pela cor de origem mais próxima, mantendo quatro cores nos sprites e cenário. O desenho não depende mais de faixas genéricas de luminância que apagavam detalhes.
- Mundo renderizado a 640×360, ampliado com filtro Point, com interface independente e ajuste de proporção.
- Mira independente da direção de movimento. Resposta visual local e suavização dos personagens remotos.

## Conexão e sincronização

Multiplayer Services 2.4.1 + Netcode for GameObjects 2.11.2, compatíveis com o Editor instalado. Autenticação anônima e Relay por código, sem abrir portas manualmente.

A conexão tem etapas claras, limite de espera, cancelamento e nova tentativa. Respostas de operações antigas são descartadas após cancelamento. A recriação do NetworkManager aguarda seu ciclo de vida real, sem depender de uma pausa fixa. Um handshake de versão impede misturar o executável antigo com esta revisão. O host só reserva jogadores efetivamente conectados, e os dois precisam confirmar prontidão para começar.

O host executa as regras a 30 Hz. Snapshots binários a 20 Hz substituem JSON confiável em sequência contínua. O teste com 32 inimigos produziu um snapshot de 589 bytes; as partidas normais usam menos. Atualizações comuns usam entrega sequenciada sem retransmissão; mudanças importantes de fase também usam entrega confiável. Números de sequência rejeitam atualizações atrasadas, inclusive de partidas anteriores.

Comandos de movimento são numerados e os quatro mais recentes são reenviados juntos para tolerar perda. O host limita movimento, mira e frequência de ataques; clientes não enviam dano, ouro ou desfecho. O jogador local antecipa o movimento e reconcilia com os comandos confirmados; os outros personagens são interpolados. A produção do clicker pausa ao trocar de cena, o tier do martelo é aproveitado, e a recompensa continua sendo entregue ao voltar.

Cada onda completa rende 75 ouro, mais 250 pela vitória (625 no total). Interrupção não concede prêmio; derrota concede somente pelas ondas completas. O recibo da partida evita crédito repetido pelos snapshots.

## Validação

- Compilação de Editor e executável Windows aprovadas na versão instalada do Unity.
- Testes de regras, mira independente e serialização binária aprovados.
- Partidas completas com Host/Client separados pelo Relay/DTLS e pelo caminho WSS: vitória e 625 ouro nos dois lados.
- Partida com 150 ms de atraso e 10% de perda simulados nas mensagens de jogo: vitória nos dois lados. Essa simulação de aplicação não reproduz todos os problemas possíveis de uma rede real.
- Entrada com código inexistente, mensagem de falha e nova tentativa com código válido testadas.
- Criação, cancelamento e recriação de sala testados pelos botões no Editor.
- Executável separado entrou na sala criada pela interface do Editor: `FORGE_HANDSHAKE_PASSED`.
- A apresentação foi conferida em capturas do jogo e ao vivo no Editor; foi corrigida uma diferença de renderização entre essas duas situações.
- Testes automáticos não gravam recompensas no progresso do usuário.

Ainda é recomendável uma partida humana em dois computadores/redes distintos: não tenho acesso a um segundo computador físico. Não há migração de host, servidor persistente nem retomada de uma partida após o host sair. O save continua local. O crédito de ouro pelo fluxo normal de retorno precisa de conferência manual em saves separados; os testes automáticos preservaram o save existente.

## Arquivos principais

`Assets/Scripts/ForgeDefense/ForgeDefenseSession.cs`: fluxo de conexão, aprovação, prontidão, comandos e sincronização.

`ForgeWire.cs`: protocolo binário. `ForgeSimulation.cs`: regras autoritativas e mira independente. `ForgeDefenseView.cs`: apresentação, câmera, interface e efeitos. `ForgeProgress.cs`: botão no clicker e integração do save. `ForgeNetworkSmoke.cs`: testes de desenvolvimento.

`Assets/Shaders/FourColor.shader`: palette lookup. `Assets/Editor/ForgeArtPipeline.cs`: importação da arte, testes do protocolo e preparação do build; possui opções em **Tools > Defesa da Forja**. `ForgeSetup.cs`: testes da simulação e geração do executável.

Arte salva dentro do projeto em:

- `Assets/Resources/ForgeDefense/Arena.png`
- `Assets/Resources/ForgeDefense/Heroes.png`
- `Assets/Resources/ForgeDefense/Invaders.png`

Fontes existentes do projeto foram reaproveitadas. A arte foi criada com o Imagegen integrado, sem API externa configurada pelo usuário. Os prompts usados estão em `Prompts-arte-da-forja.md`, entregue junto deste guia.

## Pesquisa aplicada

- [Unity: client anticipation](https://mp-docs.dl.it.unity3d.com/netcode/current/advanced-topics/client-anticipation/): resposta visual imediata com autoridade do host.
- [Unity: client-side interpolation](https://docs.unity.cn/Packages/com.unity.netcode.gameobjects@2.13/manual/learn/clientside-interpolation.html): suavização entre estados recebidos. A referência é conceitual; o projeto permanece em NGO 2.11.2.
- [Unity: testes com condições artificiais](https://mp-docs.dl.it.unity3d.com/netcode/current/tutorials/testing/testing_with_artificial_conditions/index.html): testar atraso, perda e variação de entrega.
- [Unity: Relay + NGO](https://docs.unity.com/en-us/mps-sdk/tutorials/relay-and-ngo): autenticação, criação de allocation, código e DTLS/WSS pelo SDK unificado.
- [SLYNYRD: top-down tiles](https://www.slynyrd.com/blog/2019/8/27/pixelblog-20-top-down-tiles): consistência, poucas cores e textura de fundo com baixo ruído para preservar a legibilidade.

Verificação final do executável: Host e Client em modo sem interface passaram pelo handshake; o Client tratou código inexistente e entrou com o código válido depois da nova tentativa. O modo sem interface não tenta renderizar a arena. A sala foi deixada aberta no Play Mode do Editor, com o cenário visível.
