# Marteladas desenhadas — v6

Aplicado diretamente em `C:\Users\rafae\FerreiroClicker`.

Os protagonistas agora usam sprites completas com o martelo desenhado nas mãos. A caminhada, a esquiva, o dano e as poses de repouso também incluem a arma. O ataque troca desenhos próprios de corpo, braços, mãos e martelo; a arma separada e o arco de ataque foram removidos.

Cada personagem tem duas folhas com oito direções e oito poses: 64 frames de movimento e 64 de martelada, totalizando 256 frames armados para os dois protagonistas. A arte mantém o estilo detalhado e os protagonistas continuam com a escala menor da v5.

## Sequência de ataque

1. Repouso com martelo no ombro.
2. Preparação com joelhos flexionados.
3. Martelo erguido acima da cabeça.
4. Descida do golpe.
5. Impacto com o corpo acompanhando o peso.
6. Pequeno rebote.
7. Recuperação da arma.
8. Retorno ao repouso.

O frame de impacto coincide com o instante de dano do combate. As vistas de costas e diagonais de costas têm desenhos próprios, com golpes dirigidos para longe da câmera.

Os recortes são calculados pela transparência das sprites, incluindo a cabeça do martelo elevada, e usam o apoio de cada linha para evitar cortar a arma ou deslocar os pés durante a martelada.

## Onde estão os arquivos

`Assets/Resources/ForgeDefense/Armed/BlacksmithMove.png`

`Assets/Resources/ForgeDefense/Armed/BlacksmithAttack.png`

`Assets/Resources/ForgeDefense/Armed/ApprenticeMove.png`

`Assets/Resources/ForgeDefense/Armed/ApprenticeAttack.png`

Integração: `ForgeDefenseView.cs`, `ForgeDirectionalFrames.cs`, `ForgeCombatMotion.cs` e os utilitários de importação, testes, prévia e exportação em `Assets/Editor`.

## Conferir frame por frame

No Unity, abra **Tools > Defesa da Forja > Prévia das animações**. Selecione **Martelada completa** para reproduzir ou **Frame de ataque** para escolher um dos oito desenhos. Desative **Girar direções** e escolha a direção desejada.

O arquivo `Marteladas-frame-a-frame-v6.png` mostra os frames reais renderizados pelo Unity. Linhas: Ferreiro de frente, Aprendiz de frente, Ferreiro de costas, Aprendiz de costas. Colunas seguem a sequência de oito poses acima.

Feche as instâncias anteriores e reabra `C:\Users\rafae\FerreiroClicker\Builds\ForgeDefense\FerreiroClicker.exe`. O rodapé da versão nova mostra **v6**. Espaço/clique esquerdo ataca; Shift/clique direito esquiva.

## Validação

Build Windows concluído. Foram verificados os 256 frames armados, recortes não vazios, pontos de apoio válidos, escolha de frames e alinhamento do impacto com o dano. Uma partida real Host/Client via Relay terminou com vitória e 625 de recompensa nas duas instâncias, com 100 ms de atraso e 5% de perda de mensagens simulados na aplicação do cliente. As capturas de combate e dash foram inspecionadas.

As imagens foram criadas com a ferramenta integrada Imagegen. O conjunto de prompts e as correções de direção estão em `Prompts-martelos-desenhados-v6.md`.
