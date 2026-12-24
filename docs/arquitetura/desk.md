# Desk, janelas e monitores

Leia antes de mexer no baralho, no leque, no editor do Desk ou no posicionamento de janelas.
Também vale para chamadas Win32, DPI, vários monitores e a moldura da janela principal.
As regras curtas ficam no [AGENTS.md](../../AGENTS.md); aqui estão os detalhes e os motivos.

## Comportamento

O uso básico e os atalhos estão no [README](../../README.md#como-usar). O que segue são os detalhes que o código precisa manter.

### Baralho recolhido

- A faixa tem uma pílula na cor de cada uma das oito primeiras notas fixadas e, com mais notas, a contagem **+N** abaixo delas. Sem notas fixadas, ela dá lugar ao botão **+**.
- Aproximar o ponteiro ou clicar na faixa abre o leque; ele recolhe após uma pequena pausa quando o ponteiro sai.

### Leque

- As cartas entram de cima para baixo, como telhas sobrepostas, mostrando só a aba vertical com o nome. Com oito, ficam mais sobrepostas para caber na altura do Desk.
- A carta escolhida desliza para fora em tamanho completo, com título e texto, e fica aberta enquanto o ponteiro estiver sobre ela. Percorrer a coluna de abas troca a carta; sair do Desk a devolve ao lugar.
- O **+** fica logo abaixo da última carta. O bloco **+N mais** conta as notas depois da última carta e avança oito de cada vez; no fim, vira **Voltar ao início**. A roda do mouse rola uma carta por vez.

### Editor do Desk

- Abre centralizado no monitor do Desk, deslizando a partir do lado dele, e pode ser arrastado pela barra superior. Clicar na carta da nota já aberta traz o editor de volta à frente.
- Continua aberto quando o leque recolhe e salva mesmo com outra nota selecionada na janela principal. Desafixar ou excluir a nota o fecha; fechar a janela principal fecha o Desk e o editor.
- O rodapé mostra "Atualizada há X · Salva automaticamente"; quando não cabe em uma linha, "Salva automaticamente" passa para a de baixo, em vez de cortar o texto.

### Monitores

- Ao soltar o arraste, o Desk se encaixa na lateral do monitor onde está o cursor e salva o monitor e a posição.
- Se o monitor usado for desconectado, o Desk recolhe e vai para o principal. Isso não substitui a preferência salva, e reconectar a tela não o move de volta; só um novo arraste salva outra posição.
- O encaixe é recalculado quando a escala de DPI ou a configuração dos monitores muda.

## Layout

- O estado de posicionamento (monitor atual, lado, largura e posição vertical), o encaixe, o passo e a altura disponível das cartas do leque e a posição da faixa de pílulas e do rodapé do leque (`DeskFooter`, com o botão **+** encostado na borda e o bloco **+N mais** do lado de dentro) ficam em `DeskLayoutService`.
- O Desk encosta na borda lateral (`DeskGeometry.SideMargin`) e mantém folga vertical (`ScreenMargin`), dentro da área útil do monitor, sem cobrir a barra de tarefas. Encostado na borda, as cartas parecem sair de trás dela.
- O code-behind da janela apenas encaminha eventos para esse serviço.

## Geometria

- Cálculos de encaixe, lado, posição normalizada, disposição do leque (aba visível, comprimento do rótulo da aba e escolha do tamanho da fonte dele, deslize da carta, escolha da carta pela posição do ponteiro e posição do botão **+**) e centralização do editor ficam em `DeskGeometry`, sem depender de janelas.
- Não duplique essa matemática no code-behind.

## Arraste

- O botão direito arrasta a partir de qualquer parte do Desk (a raiz da janela), já que a faixa de pílulas some quando o leque abre.
- `DeskDragController` conduz a captura do mouse, o deslocamento do baralho e a troca de monitor.
- A janela apenas conecta os eventos e mantém o estado visual.

## Animação

- `DeskFanAnimator` concentra a abertura e o recolhimento do leque, a entrada das telhas com 45 ms de intervalo, o deslize da carta escolhida (pelo ponteiro, conforme a geometria fixa das abas e nunca pelo `IsMouseOver` das cartas, que se movem; ou pelo foco do teclado; liberado só depois que as telhas assentam), as transições das cartas, do baralho e do rodapé (botão **+** e bloco **+N mais**), a largura da janela e o atraso de recolhimento.
- A janela não deve duplicar esses estados nem animar as cartas diretamente.
- Como o Desk é uma janela em camadas (`AllowsTransparency`), o Windows mostra o último quadro desenhado logo após um redimensionamento: a largura só muda com o baralho e as cartas transparentes (o baralho some antes de a janela alargar e reaparece depois de ela encolher), senão as pílulas aparecem deslocadas por um instante.

## Rótulo da aba do leque

- O nome aparece em Inter, caixa alta e peso 600, lido de baixo para cima, na parte da aba que a carta seguinte não cobre. Começa em 10 px e diminui de 0,5 em 0,5 px, até 8 px, com 8 px de folga em cada ponta.
- O encaixe é refeito quando o título muda, quando uma nota entra ou sai do Desk e quando o Desk muda de tamanho.
- `DeskLayoutService.PositionNoteCards` define em cada carta o comprimento visível da aba (`DeskGeometry.ComputeTabLabelLength`: o passo do leque, ou a altura inteira na última carta, menos `TabLabelEndPadding` em cada ponta), herdado pelo rótulo.
- `Views/Behaviors/TabLabelFit` mede o texto com `FormattedText`, escolhe o tamanho por `DeskGeometry.ComputeTabLabelFontSize` (de `TabLabelFontSize` a `TabLabelMinFontSize`, em passos de `TabLabelFontSizeStep`) e, se nem o mínimo cabe, corta o texto com esmaecimento no fim.
- Não use largura fixa no rótulo nem duplique esse cálculo; o espaçamento entre letras pedido no design não existe no WPF.

## Notas além do leque

- Fixar notas não tem limite; o leque mostra no máximo `DeskNoteWindow.MaxVisibleNotes` (8) de cada vez.
- As regras da janela de notas (limites da rolagem, notas restantes e avanço por página com volta ao início) ficam em `DeskNoteWindow`, no Core, e o estado (`FirstVisibleDeskNoteIndex`) fica no `DeskViewModel`.
- O repositório expõe o evento `NoteChanged`, que o Desk usa para acompanhar a fixação sem observar cada nota por conta própria.
- O `DeskViewModel` expõe três visões sobre a mesma coleção do repositório, sem copiar notas: `DeskNotes` (todas as fixadas), `VisibleDeskNotes` (as cartas do leque) e `DeckPreviewNotes` (as oito primeiras, das pílulas), e só renova uma visão quando o conteúdo dela muda, para não recriar as cartas a cada nota solta criada.
- O leque sempre abre pelas primeiras notas.
- `MoreNotesLabelConverter` monta o texto do bloco **+N mais**.
- O bloco **+N mais** usa `ShowMoreDeskNotesCommand`; a roda do mouse e o teclado chamam `ScrollDeskNotes`/`ScrollDeskNotesTo`.
- Quando o leque rola, as cartas são recriadas no lugar e `DeskFanAnimator.HandleVisibleNotesChanged` refaz a carta escolhida pelo ponteiro ou pelo foco.

## Criação pelo Desk

- O botão **+** do Desk usa `CreateNoteCommand` do `DeskViewModel`, que cria a nota já fixada, rola o leque até ela e abre o editor.
- A View apenas faz o binding do comando.

## Teclado e acessibilidade

- `DeskKeyboardNavigator` concentra os atalhos e a navegação por teclado.
- O baralho e as cartas do leque devem ser focáveis, responder a Enter/Espaço e Escape, percorrer as notas com Tab e as setas (que rolam o leque nas pontas e, depois da última nota fixada, voltam à primeira) e mostrar o foco atual; `AutomationProperties` descrevem as ações para leitores de tela.

## Desk por cima dos outros aplicativos (Topmost)

- `DeskWindow` e `NoteEditorWindow` ligam `Topmost` a `DeskViewModel.IsAlwaysOnTop`, que segue `AppSettings.DeskAlwaysOnTop`; não defina `Topmost` no code-behind.
- As chamadas de `SetWindowPos` de `DeskScreenService` usam `SwpNoZOrder` e devem continuar assim, para não desfazer o `Topmost`.

## Win32

- Chamadas nativas ficam em `DeskScreenService`, atrás de `IScreenService`, e em `WindowFrameService`, que ajusta a moldura personalizada da janela principal.
- Code-behind não deve importar `user32.dll` diretamente.
- Verifique o retorno das APIs, valide identificadores de janela e use `TryMoveWindow`/`TrySetWindowBounds` para posicionamento; falhas esperadas são registradas em log de depuração e não devem derrubar o aplicativo.
- Callbacks nativos não podem lançar exceções.

## DPI por monitor

- Use `DeskScreen.Dpi`, consultado via `GetDpiForMonitor`, nos cálculos de posicionamento.
- Não dependa da DPI atual da janela antes de ela estar no monitor de destino; atualize a geometria em `OnDpiChanged` e em mudanças de monitor.

## Moldura da janela principal

- A barra nativa é substituída por `WindowChrome` no XAML; o arraste, a maximização e o menu do sistema continuam funcionando.
- `WindowFrameService` aplica os cantos arredondados do DWM quando disponíveis e limita a janela maximizada à área útil do monitor em `WM_GETMINMAXINFO`, para não cobrir a barra de tarefas.
- Em versões anteriores do Windows, a falha do DWM degrada para cantos retos sem encerrar o aplicativo.
- Os botões minimizar, maximizar e fechar são comportamento visual da View; as demais ações continuam em `ICommand`.

## Testes

- Casos de monitores estreitos, margens maiores que a área útil e limites de DPI devem ser cobertos pela geometria pura.
