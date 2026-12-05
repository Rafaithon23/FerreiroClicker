# Ferreiro Clicker

Jogo 2D de oficina medieval: golpeie a bigorna, melhore a produção e defenda a forja em encontros solo ou cooperativos locais para dois jogadores.

![Menu](docs/screenshots/menu.png)
![Clicker](docs/screenshots/clicker.png)
![Loja](docs/screenshots/loja.png)
![Defesa local](docs/screenshots/coop.png)

## Executar

Windows: extraia **todo** o ZIP da versão e abra `FerreiroClicker.exe`. Mantenha a pasta `FerreiroClicker_Data`, as DLLs e os demais arquivos ao lado do executável. Internet não é necessária para jogar o modo local.

## Abrir e compilar o código

Requisitos: Unity Hub, **Unity 6000.5.9f1**, módulo Windows Build Support, Git e Git LFS.

```sh
git lfs install
git clone https://github.com/Rafaithon23/FerreiroClicker.git
cd FerreiroClicker
git lfs pull
```

Adicione a pasta no Unity Hub e abra com a versão indicada. Aguarde a importação dos pacotes. Abra `Assets/Scenes/MainMenu.unity` e pressione Play. Para gerar uma versão Windows, use File > Build Profiles, selecione Windows e inclua MainMenu, SampleScene e ForgeDefense, com MainMenu primeiro. O método de editor `ReleaseBuilder.Public` gera a versão Windows sem ferramentas de QA em `Builds/Public`, verificando referências das cenas antes de compilar.

O menu **Opções** oferece volume geral, tela cheia e ajuda de controles.

## Como jogar

No clicker, pegue o martelo no suporte e clique na bigorna. Golpes rendem ouro e consomem resistência, que se recupera. Devolva o martelo para abrir a loja e adquirir melhorias. Marcos de **ouro acumulado** iniciam a Defesa da Forja automaticamente: **100, 250, 500, 1.000, 5.000, 10.000, 20.000 e 40.000**. O indicador abaixo do ouro mostra o próximo marco e quanto falta; gastar na loja não reduz esse progresso. Saves já acima do próximo marco são verificados ao entrar no clicker. Vença as cinco ondas, proteja a forja e escolha uma recompensa ao retornar. O tutorial inicial tem cinco etapas; use F1 para repeti-lo. A primeira defesa apresenta um tutorial pausado de três páginas, inclusive solo. A ajuda permite revê-lo. Ao obter o Martelo Lendário e vencer os Cavaleiros Negros, a campanha oferece retorno ao menu ou novo jogo.

| Ação | Jogador 1 | Jogador 2 no teclado |
|---|---|---|
| Entrar na defesa | Automático | F2 |
| Mover | WASD | Setas |
| Atacar | Espaço ou clique esquerdo | Enter |
| Dash | Shift esquerdo ou clique direito | Shift direito |
| Reanimar | E | Ctrl direito |

No controle, Start permite entrar como segundo jogador; analógico esquerdo/direcional move, botão inferior ataca, botão direito faz dash e botão esquerdo reanima. ESC ou Select abre a ajuda e pausa a defesa. A tela de ajuda mostra os controles. O coop é local, na mesma máquina, sem salas online.

## Estrutura

- `Assets/Scripts`: economia, interface, progressão e entrada.
- `Assets/Scripts/ForgeDefense`: simulação e apresentação da defesa local; arquivos legados de rede permanecem no código.
- `Assets/Scenes`: menu, clicker e arena.
- `Assets/Resources`, `Assets/Sprites`: arte e recursos.
- `Assets/Editor`: ferramentas de montagem e testes de regressão.
- `Packages`: dependências versionadas; `ProjectSettings`: configuração do Unity.

Tecnologias: C#, Unity, URP 2D, Input System e uGUI. Os pacotes de rede presentes no projeto pertencem a uma implementação anterior; o fluxo atual de coop funciona localmente.

## Testes

Em uma cópia do projeto e fora do Play, execute os métodos de editor `ReviewRegressionTests.Run`, `ForgeSetup.SmokeTests`, `ForgeGameplayTests.Run` e `LocalHordeTests.Run`. O último também gera uma compilação. Não confundir os testes antigos do modo online com os requisitos do coop local.

Gere o executável de testes com `ReleaseBuilder.QACapture` em `Builds/QARelease`. Ele usa `QA_CAPTURE` e exige `-reviewProfile NOME` para isolar os dados. A versão pública exclui esses atalhos de teste. Execute os testes em uma cópia do projeto. Exemplo: `FerreiroClicker.exe -reviewProfile qa-local -localHordeSmoke resultado.txt -logFile qa.log`.

Não versione `Library`, `Temp`, `Logs` ou `Builds`. Não substitua os arquivos `.meta`: eles preservam referências entre cenas e assets. A configuração de Git LFS é necessária para recuperar as imagens completas.

## Autores

Rafael Bernardes Mota, Luiz Felipe de Faria e Yuri Ogrizio Medeiros.

Projeto acadêmico. **[Página pública do jogo no Itch.io](https://rafaithon.itch.io/ferreiro-clicker)**, publicada em 04/12/2026. O acesso sem login foi confirmado e o ZIP Windows está listado para download. A transferência completa do arquivo pelo site ainda não foi confirmada pela ferramenta de validação. Consulte os créditos e licenças dos recursos antes de redistribuí-los separadamente.

## Documentação da entrega

- [PDF do jogo](docs/entrega/Documentacao_FerreiroClicker.pdf)
- [Roteiro de cinco minutos para um apresentador - PDF](docs/entrega/Roteiro_Apresentador_FerreiroClicker.pdf)
- [Falas e instruções editáveis - TXT](docs/entrega/Apresentacao-e-publicacao.txt)
- [Links e situação da entrega](docs/entrega/Links-e-entrega.txt)
- [Resultados de QA e limites](docs/entrega/QA-e-pendencias.txt)

A pasta `docs/historico` registra etapas anteriores e decisões antigas, incluindo o modo online substituído pelo coop local. Para jogar a versão atual, use as instruções deste README.

