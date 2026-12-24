# Desk, janelas e monitores

Leia antes de mexer no baralho, no leque, no editor do Desk ou no posicionamento de janelas.
Também vale para chamadas Win32, DPI, vários monitores e a moldura da janela principal.
As regras curtas ficam no [AGENTS.md](../../AGENTS.md); aqui estão os detalhes e os motivos.

## Layout

- O estado de posicionamento (monitor atual, lado, largura e posição vertical), o encaixe, o passo e a altura disponível das cartas do leque e a posição da faixa de pílulas e do rodapé do leque (`DeskFooter`, com o botão **+** encostado na borda e o bloco **+N mais** do lado de dentro) ficam em `DeskLayoutService`.
- O Desk encosta na borda lateral (`DeskGeometry.SideMargin`) e mantém folga vertical (`ScreenMargin`).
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

- `DeskLayoutService.PositionNoteCards` define em cada carta o comprimento visível da aba (`DeskGeometry.ComputeTabLabelLength`: o passo do leque, ou a altura inteira na última carta, menos `TabLabelEndPadding` em cada ponta), herdado pelo rótulo.
- `Views/Behaviors/TabLabelFit` mede o texto com `FormattedText`, escolhe o tamanho por `DeskGeometry.ComputeTabLabelFontSize` (de `TabLabelFontSize` a `TabLabelMinFontSize`, em passos de `TabLabelFontSizeStep`) e, se nem o mínimo cabe, corta o texto com esmaecimento no fim.
- Não use largura fixa no rótulo nem duplique esse cálculo; o espaçamento entre letras pedido no design não existe no WPF.

## Notas além do leque

- Fixar notas não tem limite; o leque mostra no máximo `DeskNoteWindow.MaxVisibleNotes` (8) de cada vez.
- As regras da janela de notas (limites da rolagem, notas restantes e avanço por página com volta ao início) ficam em `DeskNoteWindow`, no Core, e o estado (`FirstVisibleDeskNoteIndex`) fica no `DeskViewModel`.
- Ele expõe três visões sobre a mesma coleção do repositório, sem copiar notas: `DeskNotes` (todas as fixadas), `VisibleDeskNotes` (as cartas do leque) e `DeckPreviewNotes` (as oito primeiras, das pílulas), e só renova uma visão quando o conteúdo dela muda, para não recriar as cartas a cada nota solta criada.
- O leque sempre abre pelas primeiras notas.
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

- Comportamento novo em `DeskGeometry`, nos stores ou em regras do Core exige teste em `DearNotes.Tests`.
- Casos de monitores estreitos, margens maiores que a área útil e limites de DPI devem ser cobertos pela geometria pura.
