# AGENTS.md

O **DearNotes** é um aplicativo de notas para Windows feito em **C# com WPF (.NET 10)**. Ele permite criar, editar, buscar e excluir notas com salvamento automático, além de fixar notas em um painel lateral chamado **Desk** (o leque mostra oito de cada vez), que pode ser arrastado entre monitores. As notas são compartilhadas entre as janelas em memória e persistidas localmente em um JSON cifrado em `%LocalAppData%\DearNotes`, com a chave protegida pelo DPAPI. Uma janela de Configurações permite manter o Desk por cima dos outros aplicativos e escolher as fontes dos títulos e do texto das notas. O projeto segue uma organização MVVM (Models, ViewModels, Views e Services), sem dependências externas, e é mantido como projeto de aprendizado e portfólio.

## Antes de cada tarefa

1. Leia o `README.md` — ele descreve o comportamento atual do aplicativo.
2. Leia este `AGENTS.md` — ele descreve as regras de arquitetura, convenções e limites.
3. Só então consulte o código e os commits recentes (`git log`) para confirmar como a funcionalidade funciona hoje.
4. Se a documentação divergir do código, trate o código como a fonte da verdade e **corrija a documentação na mesma alteração**.

## Comandos

> [!IMPORTANT]
> O projeto usa WPF e `net10.0-windows`: **só compila e executa no Windows**. Não é possível validar build ou execução em Linux/macOS.

Execute a partir da raiz do repositório (onde está `DearNotes.slnx`):

| Objetivo | Comando |
| --- | --- |
| Compilar a solução | `dotnet build .\DearNotes.slnx` |
| Executar o aplicativo | `dotnet run --project .\DearNotes\DearNotes.csproj` |
| Executar os testes | `dotnet test .\DearNotes.slnx` |
| Verificar a formatação | `dotnet format .\DearNotes.slnx --verify-no-changes` |
| Corrigir a formatação | `dotnet format .\DearNotes.slnx` |
| Limpar artefatos | `dotnet clean .\DearNotes.slnx` |
| Restaurar dependências | `dotnet restore .\DearNotes.slnx` |

A solução tem três projetos: `DearNotes` (WPF), `DearNotes.Core` (modelos, persistência e geometria) e `DearNotes.Tests` (xUnit). Antes de considerar uma alteração concluída, o build deve terminar com **0 erros e 0 avisos** e os testes devem passar.

## Estrutura do repositório

```text
DearNotes.slnx              # Solução (formato .slnx)
README.md                   # Comportamento, armazenamento e organização do código
AGENTS.md                   # Este arquivo: regras para pessoas e agentes
.editorconfig               # Estilo, nomenclatura e severidade dos analisadores
Directory.Build.props       # Analisadores no nível mais recente e avisos como erro
.gitattributes              # Normalização de fim de linha (CRLF na cópia de trabalho)
.github/
  workflows/ci.yml          # Formatação, build e testes no Windows
docs/
  logo.png                  # Logo (512 px) mostrado no topo do README
  logo.svg                  # Logo vetorial
.opencode/
  skills/                   # Skills locais do OpenCode (instruções para agentes)
DearNotes/
  App.xaml, App.xaml.cs     # Composition root: criptografia, repositório, configurações, VMs e janelas
  app.manifest              # asInvoker + reconhecimento de DPI por monitor (PerMonitorV2)
  AssemblyInfo.cs
  ViewModels/
    MainViewModel.cs        # Seleção, busca, filtro do Desk e ações da janela principal
    DeskViewModel.cs        # Notas fixadas, rolagem do leque, criação e estado do Desk
    SettingsViewModel.cs    # Configurações: Desk por cima e fontes, aplicadas e gravadas na hora
    RelayCommand.cs         # ICommand usada pelas ações dos ViewModels
    RelayCommand{T}.cs      # ICommand com parâmetro tipado (seletor de cor)
  Assets/
    app.ico                 # Ícone do executável e das janelas (16 a 256 px), embutido como Resource
  Fonts/                    # Fontes embutidas como Resource, cada uma com <Família>-OFL.txt
    Inter-*.ttf             # Interface: Regular, Medium, SemiBold, Bold e Italic (estáticas)
    Excalifont-Regular.ttf  # Texto das notas por padrão e opção de título (fonte do Excalidraw)
    PatrickHand-Regular.ttf # Opção manuscrita do texto
    GochiHand-Regular.ttf   # Opção manuscrita do texto (escala 0,95)
    Kalam-Regular.ttf       # Opção manuscrita do texto (escala 0,95)
    ShantellSans-Regular.ttf # Opção manuscrita do texto
    Nunito-SemiBold.ttf     # Opção de título (só SemiBold)
    DMSans-SemiBold.ttf     # Opção de título (só SemiBold)
    Lora-SemiBold.ttf       # Opção de título (só SemiBold)
  Themes/
    Theme.xaml              # Paleta, tokens de tipografia e CircleIconButtonStyle, carregada em App.xaml
    NoteColorPicker.xaml    # Estilo do seletor de cor dos dois editores
    NoteTextEditor.xaml     # Campo de texto das notas com a camada da checklist
  Views/
    MainWindow.xaml(.cs)    # Moldura, lista, busca, filtros e editor da janela principal
    DeskWindow.xaml(.cs)    # Baralho lateral, cartas do leque e ciclo de vida
    DeskLayoutService.cs    # Posicionamento, baralho e disposição do leque
    DeskDragController.cs   # Arraste do baralho, captura do mouse e monitores
    DeskFanAnimator.cs      # Leque em telhas, deslize da carta escolhida e recolhimento
    DeskKeyboardNavigator.cs # Foco, atalhos e navegação por teclado do Desk
    NoteEditorWindow.xaml(.cs) # Editor do Desk com entrada animada e seletor de cor
    SettingsWindow.xaml(.cs) # Configurações (modal): Desk por cima e fontes
    Controls/
      ChecklistOverlay.cs    # Caixas, véu e tachado dos itens da checklist sobre o texto
    Converters/
      RelativeTimeConverter.cs # Data de atualização como texto relativo
      ShortDateConverter.cs  # Data local no formato curto do rodapé
      PreviewTextConverter.cs # Prévia do conteúdo em uma única linha
      DeskFilterConverter.cs # Estado dos chips "Todas" e "No Desk"
      TabLabelConverter.cs   # Título em maiúsculas na aba vertical do Desk
      MoreNotesLabelConverter.cs # Texto do bloco "+N mais" do leque
      LargestIconFrameConverter.cs # Maior tamanho do ícone para a barra de título
      ColorMatchConverter.cs # Destaque da cor atual no seletor
      SwatchOutlineConverter.cs # Contorno da amostra: a própria cor, mais escura
      ChecklistTextConverter.cs # Conteúdo da nota entre markdown e marcadores do editor
      FontOptionFamilyConverter.cs # Família de uma opção de fonte (seletor das Configurações)
      FontOptionWeightConverter.cs # Peso de uma opção de fonte (seletor das Configurações)
    Behaviors/
      ChecklistEditor.cs     # Atalhos e edição da checklist no campo de texto
      OverflowFade.cs        # Esmaecimento da base do texto que passa da área visível
      TabLabelFit.cs         # Encaixe do nome na parte visível da aba das cartas do leque
  Services/
    INotesRepository.cs     # Contrato da coleção compartilhada e do autosave
    NotesRepository.cs      # Coleção compartilhada, autosave e eventos
    DpapiKeyProvider.cs     # Cria/abre notes.key com DPAPI CurrentUser
    DeskScreenService.cs    # Monitores, DPI e posicionamento via Win32
    IScreenService.cs       # Contrato de acesso a monitores e janelas
    WindowFrameService.cs   # Cantos arredondados (DWM) e maximização na área útil
    StorageMigration.cs     # Cópia única dos dados da instalação anterior
    AppLogger.cs            # Registro de falhas inesperadas em arquivo
    NoteFontResources.cs    # Opção de NoteFonts em FontFamily/FontWeight do WPF
    NoteFontThemeService.cs # Troca fontes e tamanhos do texto em Application.Resources
DearNotes.Core/
  Models/
    Note.cs                 # Dados da nota, fixação no Desk e notificações
    NotePalette.cs          # Paleta de cores das notas (atribuição e seletor)
    ColorShading.cs         # Escurecimento de cores #RRGGBB (contorno do seletor)
    ChecklistText.cs        # Regras de texto da checklist (markdown, marcador e atalhos)
    ChecklistPalette.cs     # Cores da caixa de seleção a partir da cor da nota
    ChecklistState.cs       # Estado de uma linha (sem item, desmarcado, marcado)
    ChecklistEdit.cs        # Alterações de uma operação da checklist e cursor
    TextEdit.cs             # Substituição de um trecho do texto
    NoteDocument.cs         # Representação persistida de uma nota
    NotesDocument.cs        # Documento versionado de notes.json
    DeskPosition.cs         # Monitor, lado e posição vertical do Desk
    AppSettings.cs          # Preferências de settings.json, compartilhadas por referência
    NoteFontOption.cs       # Fonte selecionável: nome, família, peso e escala do texto
    NoteFonts.cs            # Lista única das fontes de título e de texto e seus padrões
  Services/
    AppPaths.cs             # Caminhos de armazenamento e de log
    NoteStorage.cs          # Leitura, validação, cifragem e gravação de notes.json
    INoteStore.cs           # Contrato de persistência das notas
    IKeyProvider.cs         # Contrato de fornecimento da chave de criptografia
    INoteEncryption.cs      # Contrato de criptografia das notas
    EncryptedNotePayload.cs # Nonce, tag, texto cifrado e identificador da chave
    AesGcmNoteEncryption.cs # Implementação AES-GCM de 256 bits
    ProtectedNotesFile.cs   # Envelope JSON que envolve o documento cifrado
    DeskPositionStore.cs    # Leitura e gravação de desk_position.json
    IDeskPositionStore.cs   # Contrato de persistência da posição do Desk
    SettingsStore.cs        # Leitura, validação e gravação de settings.json
    ISettingsStore.cs       # Contrato de persistência das configurações
    DeskGeometry.cs         # Cálculos puros de encaixe, lado e posicionamento
    DeskNoteWindow.cs       # Janela de oito notas do leque, rolagem e notas restantes
    NotesAutoSaver.cs       # Fila de gravação em segundo plano com snapshots
DearNotes.Tests/
  TemporaryDirectory.cs     # Pasta temporária descartável para testes de IO
  FixedKeyProvider.cs       # Chave fixa para testes, sem DPAPI
  DeskGeometryTests.cs      # Testes da geometria do Desk e do editor
  DeskNoteWindowTests.cs    # Limites, rolagem e notas restantes do leque
  NoteStorageTests.cs       # Testes de notes.json, criptografia e backups
  AesGcmNoteEncryptionTests.cs # Testes de AES-GCM, adulteração e chave errada
  DeskPositionStoreTests.cs # Testes de desk_position.json
  SettingsStoreTests.cs     # Testes de settings.json: ida e volta, ausente, inválido e fonte desconhecida
  SettingsViewModelTests.cs # Mudanças das Configurações aplicadas e gravadas
  NoteFontsTests.cs         # Lista de fontes, pesos, escalas e padrões
  NoteFontThemeServiceTests.cs # Fontes e tamanhos com escala aplicados aos recursos
  NotesAutoSaverTests.cs    # Testes da fila de autosave
  NoteTests.cs              # Identidade, metadados e cópia para o autosave
  NotePaletteTests.cs       # Paleta de cores das notas
  ColorShadingTests.cs      # Escurecimento de cores do contorno do seletor
  ChecklistTextTests.cs     # Regras de texto e atalhos da checklist
  ChecklistPaletteTests.cs  # Cores da caixa de seleção da checklist
  AppIconTests.cs           # Ícone embutido, com todos os tamanhos, e carregado pelo tema
  ThemeFontsTests.cs        # Fontes do tema e das Configurações embutidas, no peso real e com licença
  MainViewModelTests.cs     # Busca, filtros, fixação, exclusão, fechamento e avisos
  DeskViewModelTests.cs     # Notas fixadas, criação, abertura, rolagem e estado do leque
  FakeNotesRepository.cs    # Repositório falso para os testes de ViewModel
  RecordingDialogService.cs # Diálogos falsos para os testes de ViewModel
  RecordingSettingsStore.cs # Store de configurações falso que registra as gravações
```

Dados persistidos (nunca versione esses arquivos nem os trate como código):

- `%LocalAppData%\DearNotes\notes.json` — envelope JSON com o documento de notas cifrado (AES-GCM), identificadores, datas e estado de fixação no Desk.
- `%LocalAppData%\DearNotes\notes.key` — chave de 256 bits protegida pelo DPAPI no escopo do usuário atual. Sem ela, `notes.json` não pode ser recuperado.
- `%LocalAppData%\DearNotes\desk_position.json` — monitor, lado e posição do Desk.
- `%LocalAppData%\DearNotes\settings.json` — Configurações em texto puro (`DeskAlwaysOnTop`, `TitleFont`, `BodyFont`), sem dados das notas.
- `%LocalAppData%\DearNotes\notes-invalid-<id>.json` — cópia preservada quando o arquivo principal é inválido, mantendo no máximo as **5** mais recentes.
- `%LocalAppData%\SideNotes\...` — instalação anterior; origem da migração automática, mantida como cópia de segurança.

Limites conhecidos: o leque do Desk mostra no máximo **8 notas** de cada vez (não há limite de notas fixadas), **5 cópias inválidas** preservadas e autosave **1 segundo após a última alteração**. A gravação ocorre em segundo plano, com apenas o snapshot mais recente pendente, e novas tentativas em intervalos crescentes (até 30 s) quando falha.

## Regras de arquitetura

- **MVVM:** Models guardam dados; ViewModels guardam estado e ações; Views contêm apenas layout, bindings e comportamento visual; Services concentram IO, Win32 e regras de infraestrutura.
- **Ações e avisos:** botões disparam `ICommand` expostos pelo ViewModel, não `Click` no code-behind. Mensagens e confirmações ao usuário passam por `IDialogService`; ViewModels e Views não chamam `MessageBox` diretamente. Exclusões pedem confirmação no ViewModel, inclusive quando disparadas por atalho.
- **Tema:** cores e brushes compartilhados ficam em `Themes/Theme.xaml` e são referenciados por `StaticResource`. A cor individual da nota continua vindo dos dados (`Note.Color`).
- **Ícone do aplicativo:** `Assets/app.ico` é o `ApplicationIcon` do executável e também um `Resource`, exposto uma única vez como `AppIcon` em `Themes/Theme.xaml`; as janelas usam `Icon="{StaticResource AppIcon}"`. Na barra de título, use `TitleBarIconStyle`, que escolhe o maior tamanho com `LargestIconFrameConverter`, pois o `Image` do WPF desenha sempre o primeiro quadro do arquivo e o de 16 px ficaria borrado em telas com escala de DPI. Os ícones das ações continuam em fonte ou `Path`.
- **Tipografia:** famílias, pesos, tamanhos e alturas de linha são tokens em `Themes/Theme.xaml` (`*FontFamily`, `*FontWeight`, `*FontSize`, `*LineHeight`); as Views só os referenciam por `StaticResource` e não escrevem nomes de fonte nem tamanhos literais; a exceção são os tokens que mudam com as Configurações (`TitleFontFamily`, `TitleFontWeight`, `HandFontFamily`, `NoteBodyFontSize`, `NoteBodyLineHeight`, `DeskNoteBodyFontSize`, `DeskNoteBodyLineHeight` e `NotePreviewFontSize`), sempre referenciados por `DynamicResource`. `UiFontFamily` (Inter embutida, com Segoe UI Variable e Segoe UI como alternativas) é aplicada na raiz de cada janela e vale para a barra da janela, botões, abas, busca, rótulos e estados vazios, que usam `UiTitleFontWeight`; ela não muda com as Configurações. `TitleFontFamily` com `TitleFontWeight` vale só para os títulos das notas: a lista lateral, o campo e o marcador "Título" do editor principal, as cartas do leque e o editor do Desk ("Sem título", em itálico, continua na `UiFontFamily`, a única com itálico embutido). `HandFontFamily` vale apenas para o conteúdo das notas: os campos de texto dos editores, o marcador "Comece a escrever…" sobre eles, a prévia da lista e o texto das cartas do Desk, sempre com `HandFontWeight` e `HandFontStyle` (regular, sem itálico) e, fora a prévia cinza da lista, com `HandTextBrush` (`#3A3A3A`), porque as fontes manuscritas não têm outras variações. As fontes selecionáveis ficam numa lista só, `NoteFonts` (no Core: nome mostrado, família, peso e escala dos tamanhos do texto), usada pelos seletores, pela validação de `settings.json` e por `NoteFontThemeService`; para oferecer uma fonte nova, acrescente-a ali e embuta o arquivo, sem duplicar a lista em Views ou ViewModels. As manuscritas usam peso Normal (negrito seria sintetizado) e as demais fontes de título, SemiBold. `NoteFontThemeService` lê de `Theme.xaml` os tamanhos do texto uma única vez, como base, e grava em `Application.Resources` a família, o peso e os tamanhos multiplicados pela escala da fonte (tamanhos e alturas de linha, para manter a proporção de 1,55). Os ícones das ações usam `IconFontFamily` (Segoe Fluent Icons, com Segoe MDL2 Assets como alternativa) ou `Path` vetorial, nunca imagens. As fontes ficam em `Fonts/`, incluídas por `<Resource Include="Fonts\*.ttf" />` (as licenças também, por `Fonts\*-OFL.txt`), e são referenciadas por caminho relativo à pasta `Themes/` (`../Fonts/#Família`), já que o URI `pack://application:,,,` contém vírgulas e quebraria a lista de alternativas. Use arquivos estáticos, não fontes variáveis, que o WPF não interpreta por eixo, e só nos pesos usados; quando a fonte só é publicada como variável (Nunito, Shantell Sans), use a instância estática do Google Fonts e confira se a família resolvida tem o nome esperado. `ThemeFontsTests` confere que cada família do tema e de `NoteFonts` resolve para o arquivo embutido, no peso real e sem simulação, e que a licença OFL de cada uma está embutida, pois o WPF cai em silêncio na alternativa quando a fonte não carrega. As janelas usam `TextOptions.TextFormattingMode="Ideal"` e `TextRenderingMode="Grayscale"`, para suavização em tons de cinza. O WPF não tem espaçamento entre letras; não o simule com transformações. A SF Pro não pode ser embutida, pois sua licença restringe o uso a plataformas da Apple; novas fontes precisam de licença que permita redistribuição, com o arquivo de licença ao lado. O espaço das linhas vazias não pode ser reduzido sozinho: o `TextBox` usa uma altura única para todas as linhas, e mudar isso exigiria trocar os editores por `RichTextBox`, o que foi descartado por enquanto.
- **Configurações:** `AppSettings` (Core) é uma única instância compartilhada por referência, como `Note`: o `SettingsViewModel` a altera e chama `ISettingsStore.Save` a cada mudança (sem botão de salvar), o `DeskViewModel` expõe `IsAlwaysOnTop` e o `NoteFontThemeService` aplica as fontes, ambos por `PropertyChanged`. Não crie cópias das configurações nem leia `settings.json` fora de `SettingsStore`. O arquivo fica em `AppPaths.SettingsFilePath`, em texto puro (não contém dados das notas), e é gravado por um `.tmp` trocado pelo principal. Arquivo ausente, JSON inválido ou fonte fora de `NoteFonts` resultam nos padrões (`DeskAlwaysOnTop = false`, `TitleFont = "Inter"`, `BodyFont = "Excalifont"`; só o campo inválido volta ao padrão) e são registrados pelo log recebido no construtor (`AppLogger.LogWarning` no aplicativo), sem exceção; falhas de gravação também. O composition root lê as configurações e aplica as fontes antes de criar a primeira janela. A janela de Configurações (`Views/SettingsWindow`) é modal, aberta pela `MainWindow` com `Owner` definido quando o `MainViewModel` dispara `SettingsRequested` (a partir de `OpenSettingsCommand`), no mesmo padrão de `NoteCreated`; arraste, **✕** e **Escape** são comportamento visual da View. Os seletores usam `SelectedItem` em duas vias, e o ViewModel ignora `null` e opções fora da lista certa.
- **Desk por cima dos outros aplicativos:** `DeskWindow` e `NoteEditorWindow` ligam `Topmost` a `DeskViewModel.IsAlwaysOnTop`, que segue `AppSettings.DeskAlwaysOnTop`; não defina `Topmost` no code-behind. As chamadas de `SetWindowPos` de `DeskScreenService` usam `SwpNoZOrder` e devem continuar assim, para não desfazer o `Topmost`.
- **Botões circulares:** `CircleIconButtonStyle` (`Themes/Theme.xaml`) é o botão de 32 px só com ícone, com o mesmo fundo, hover e pressionado do botão em pílula e um anel de foco do teclado; o ícone vem como conteúdo (`Path` vetorial ou glifo de `IconFontFamily`) e herda o `Foreground`. O topo da lista usa **+** (`CreateNoteCommand`) e a engrenagem (`OpenSettingsCommand`), a 8 px um do outro.
- **Checklist:** o editor continua sendo um `TextBox`. `Note.Content` guarda os itens em markdown (`- [ ] `/`- [x] `); `ChecklistTextConverter`, na ligação do texto, troca esse prefixo pelo marcador invisível de dois caracteres do editor (EM SPACE ou EM QUAD, que têm a mesma largura e guardam o estado, mais THIN SPACE) e o converte de volta ao gravar. As regras de texto (conversão, alternância, Enter, Backspace, Delete, `[] ` digitado e cursor fora do marcador) ficam em `ChecklistText`, no Core, com testes, e devolvem `TextEdit`s; `Views/Behaviors/ChecklistEditor` só liga teclas e colagem a elas e aplica as alterações entre `BeginChange`/`EndChange`, para um único desfazer. `Views/Controls/ChecklistOverlay`, dentro do modelo do `TextBox` (`NoteContentTextBoxStyle`, em `Themes/NoteTextEditor.xaml`), desenha a caixa sobre o marcador e, nos itens marcados, um véu na cor da nota a 55% e a linha do tachado, com transição de 150 ms quando o estado de um único item muda. As posições vêm de `GetRectFromCharacterIndex`, caractere a caractere: `GetCharacterIndexFromLineIndex` e `GetLastVisibleLineIndex` dão índices errados com altura de linha fixa. As cores da caixa vêm de `ChecklistPalette`. Não troque o `TextBox` por `RichTextBox` para isso, não grave os marcadores no arquivo e não altere linhas que não são itens.
- **Esmaecimento do texto:** `Views/Behaviors/OverflowFade` aplica um `OpacityMask` na base do campo de texto do editor do Desk somente enquanto há texto escondido abaixo da área visível (pelo `ScrollChanged`), com a altura do token `NoteOverflowFadeHeight`. Seletor de cor e rodapé ficam fora da máscara. É comportamento visual da View e não muda o texto da nota.
- **Rótulo da aba do leque:** `DeskLayoutService.PositionNoteCards` define em cada carta o comprimento visível da aba (`DeskGeometry.ComputeTabLabelLength`: o passo do leque, ou a altura inteira na última carta, menos `TabLabelEndPadding` em cada ponta), herdado pelo rótulo. `Views/Behaviors/TabLabelFit` mede o texto com `FormattedText`, escolhe o tamanho por `DeskGeometry.ComputeTabLabelFontSize` (de `TabLabelFontSize` a `TabLabelMinFontSize`, em passos de `TabLabelFontSizeStep`) e, se nem o mínimo cabe, corta o texto com esmaecimento no fim. Não use largura fixa no rótulo nem duplique esse cálculo; o espaçamento entre letras pedido no design não existe no WPF.
- **Núcleo independente:** `DearNotes.Core` concentra modelos, persistência e geometria pura e **não referencia** o projeto WPF nem janelas. O aplicativo referencia o Core; os testes referenciam o Core e, para os testes de ViewModel, o projeto WPF — nunca o contrário.
- **Dependências apontam para dentro:** ViewModels não conhecem janelas nem `MessageBox`; Views não acessam arquivos nem APIs do Windows. Se uma View precisar de lógica, ela pertence ao ViewModel ou a um Service.
- **Fonte única de verdade:** `NotesRepository` é a coleção compartilhada e o único ponto de autosave. Os ViewModels dependem de `INotesRepository`, não da implementação. `NotesAutoSaver` apenas executa as gravações em segundo plano; não crie timers de salvamento nem cópias da lista em ViewModels ou Views.
- **Autosave em segundo plano:** a serialização e a escrita recebem um snapshot imutável das notas e nunca rodam na thread da interface. Uma única gravação pode estar em andamento; snapshots pendentes são substituídos pelo mais recente. Uma falha inesperada libera a fila e é comunicada como falha de gravação, para que o encerramento nunca fique esperando. Não grave notas diretamente na thread de UI.
- **Persistência isolada:** somente `Services` grava ou lê arquivos. Caminhos vêm de `AppPaths`; nunca hardcode caminhos de dados no código.
- **Criptografia em repouso:** `notes.json` é sempre gravado como envelope cifrado por `AesGcmNoteEncryption`, com chave fornecida por `IKeyProvider` e protegida pelo DPAPI. Não grave notas em texto puro no disco, não registre chaves, nonces ou conteúdo em log e não desative a validação da tag para "recuperar" um arquivo. A chave (`notes.key`) deve ser copiada junto de qualquer backup manual; sem ela, as notas cifradas são irrecuperáveis.
- **Envelope versionado:** mudanças no envelope exigem incremento de `ProtectedNotesFile.CurrentFormatVersion`, migração dos arquivos existentes (incluindo os cifrados), testes com o formato anterior e atualização do README. O `SchemaVersion` interno continua versionando o documento de notas.
- **`Note` é compartilhada por referência:** os objetos são os mesmos entre MainWindow e Desk. Não clone notas para editar; alterações disparam `PropertyChanged` e o autosave.
- **Geometria testável:** cálculos de encaixe, lado, posição normalizada, disposição do leque (aba visível, comprimento do rótulo da aba e escolha do tamanho da fonte dele, deslize da carta, escolha da carta pela posição do ponteiro e posição do botão **+**) e centralização do editor ficam em `DeskGeometry`, sem depender de janelas. Não duplique essa matemática no code-behind.
- **Layout do Desk:** o estado de posicionamento (monitor atual, lado, largura e posição vertical), o encaixe, o passo e a altura disponível das cartas do leque e a posição da faixa de pílulas e do rodapé do leque (`DeskFooter`, com o botão **+** encostado na borda e o bloco **+N mais** do lado de dentro) ficam em `DeskLayoutService`. O Desk encosta na borda lateral (`DeskGeometry.SideMargin`) e mantém folga vertical (`ScreenMargin`). O code-behind da janela apenas encaminha eventos para esse serviço.
- **Arraste do Desk:** o botão direito arrasta a partir de qualquer parte do Desk (a raiz da janela), já que a faixa de pílulas some quando o leque abre. `DeskDragController` conduz a captura do mouse, o deslocamento do baralho e a troca de monitor. A janela apenas conecta os eventos e mantém o estado visual.
- **Animação do Desk:** `DeskFanAnimator` concentra a abertura e o recolhimento do leque, a entrada das telhas com 45 ms de intervalo, o deslize da carta escolhida (pelo ponteiro, conforme a geometria fixa das abas e nunca pelo `IsMouseOver` das cartas, que se movem; ou pelo foco do teclado; liberado só depois que as telhas assentam), as transições das cartas, do baralho e do rodapé (botão **+** e bloco **+N mais**), a largura da janela e o atraso de recolhimento. A janela não deve duplicar esses estados nem animar as cartas diretamente. Como o Desk é uma janela em camadas (`AllowsTransparency`), o Windows mostra o último quadro desenhado logo após um redimensionamento: a largura só muda com o baralho e as cartas transparentes (o baralho some antes de a janela alargar e reaparece depois de ela encolher), senão as pílulas aparecem deslocadas por um instante.
- **Acessibilidade do Desk:** `DeskKeyboardNavigator` concentra os atalhos e a navegação por teclado. O baralho e as cartas do leque devem ser focáveis, responder a Enter/Espaço e Escape, percorrer as notas com Tab e as setas (que rolam o leque nas pontas e, depois da última nota fixada, voltam à primeira) e mostrar o foco atual; `AutomationProperties` descrevem as ações para leitores de tela.
- **Criação pelo Desk:** o botão **+** do Desk usa `CreateNoteCommand` do `DeskViewModel`, que cria a nota já fixada, rola o leque até ela e abre o editor. A View apenas faz o binding do comando.
- **Notas além do leque:** fixar notas não tem limite; o leque mostra no máximo `DeskNoteWindow.MaxVisibleNotes` (8) de cada vez. As regras da janela de notas (limites da rolagem, notas restantes e avanço por página com volta ao início) ficam em `DeskNoteWindow`, no Core, e o estado (`FirstVisibleDeskNoteIndex`) fica no `DeskViewModel`. Ele expõe três visões sobre a mesma coleção do repositório, sem copiar notas: `DeskNotes` (todas as fixadas), `VisibleDeskNotes` (as cartas do leque) e `DeckPreviewNotes` (as oito primeiras, das pílulas), e só renova uma visão quando o conteúdo dela muda, para não recriar as cartas a cada nota solta criada. O leque sempre abre pelas primeiras notas. O bloco **+N mais** usa `ShowMoreDeskNotesCommand`; a roda do mouse e o teclado chamam `ScrollDeskNotes`/`ScrollDeskNotesTo`. Quando o leque rola, as cartas são recriadas no lugar e `DeskFanAnimator.HandleVisibleNotesChanged` refaz a carta escolhida pelo ponteiro ou pelo foco.
- **Win32 isolado:** chamadas nativas ficam em `DeskScreenService`, atrás de `IScreenService`, e em `WindowFrameService`, que ajusta a moldura personalizada da janela principal. Code-behind não deve importar `user32.dll` diretamente. Verifique o retorno das APIs, valide identificadores de janela e use `TryMoveWindow`/`TrySetWindowBounds` para posicionamento; falhas esperadas são registradas em log de depuração e não devem derrubar o aplicativo. Callbacks nativos não podem lançar exceções.
- **Moldura da janela principal:** a barra nativa é substituída por `WindowChrome` no XAML; o arraste, a maximização e o menu do sistema continuam funcionando. `WindowFrameService` aplica os cantos arredondados do DWM quando disponíveis e limita a janela maximizada à área útil do monitor em `WM_GETMINMAXINFO`, para não cobrir a barra de tarefas. Em versões anteriores do Windows, a falha do DWM degrada para cantos retos sem encerrar o aplicativo. Os botões minimizar, maximizar e fechar são comportamento visual da View; as demais ações continuam em `ICommand`.
- **Cor da nota:** as cores disponíveis vêm de `NotePalette`, no Core, usada pelo `NotesRepository` na criação e exposta pelos dois ViewModels (`NoteColors`). Os editores usam o estilo `NoteColorPickerStyle` (`Themes/NoteColorPicker.xaml`): cada amostra é um botão que executa `ChangeNoteColorCommand`, e o ViewModel só aceita cores da paleta. Não ligue o seletor a `Note.Color` por `SelectedItem` em duas vias, que pode gravar `null` quando a cor da nota não está na paleta, e não duplique a paleta em Views ou ViewModels. Cada amostra é um quadrado de 16 px com cantos de 5 px, sem borda, a 6 px da seguinte; ao passar o ponteiro, com o foco do teclado e na cor atual, um contorno de 2 px que acompanha os cantos aparece em 120 ms (opacidade de 0 a 1). A cor do contorno é a da amostra escurecida por `ColorShading`, com as frações de `NotePalette.SwatchOutlineLightnessReduction` e `SwatchOutlineSaturationReduction`, aplicada por `SwatchOutlineConverter`; cada estado tem a própria camada de contorno, para que o fim de um não apague outro ainda ativo. Não escreva cores de contorno à mão.
- **Busca durante a edição:** o filtro da lista fica no `MainViewModel`, sobre um `ListCollectionView` da coleção do repositório. A nota selecionada (`noteKeptVisible`) não sai do resultado enquanto o próprio texto muda; ao trocar a seleção ela é reavaliada sozinha com `EditItem`/`CommitEdit`, que remove ou insere só aquele item. Notas editadas fora da seleção (no Desk) são reavaliadas do mesmo jeito a cada mudança de `Title` ou `Content`, se houver busca ativa. Uma busca nova vale para todas as notas, inclusive a selecionada, e, como o filtro **No Desk**, seleciona a primeira nota visível quando a atual não corresponde. Não use `Refresh` para mudanças de uma única nota, pois ele recria a lista e perde a rolagem, nem ative o live filtering do WPF, que reavalia de forma assíncrona e esconderia a nota no meio da digitação.
- **Formatação na View:** conversores de apresentação (tempo relativo, data curta, prévia de uma linha, rótulo da aba do Desk e estado dos chips) ficam em `Views/Converters`, sem regra de negócio e sem acessar arquivos. Textos gerados para a interface seguem o português.
- **DPI por monitor:** use `DeskScreen.Dpi`, consultado via `GetDpiForMonitor`, nos cálculos de posicionamento. Não dependa da DPI atual da janela antes de ela estar no monitor de destino; atualize a geometria em `OnDpiChanged` e em mudanças de monitor.
- **Testes:** comportamento novo em `DeskGeometry`, nos stores ou em regras do Core exige teste em `DearNotes.Tests`. Testes de IO usam `TemporaryDirectory` e nunca tocam em `%LocalAppData%`. Casos de monitores estreitos, margens maiores que a área útil e limites de DPI devem ser cobertos pela geometria pura.
- **Falhas explícitas:** erros de leitura/gravação de notas devem ser informados ao usuário e preservar os dados em memória; falhas de posição do Desk usam o padrão e são registradas em log de depuração; falhas de `settings.json` usam os padrões e são registradas em `app.log`, sem aviso ao usuário. Nunca ignore uma falha de IO silenciosamente. Falhas de criptografia ou de integridade na abertura (chave ausente, chave incorreta ou envelope adulterado) devem encerrar o aplicativo **sem sobrescrever** `notes.json`. Falhas de gravação, inclusive de criptografia, geram um único aviso e novas tentativas com atraso crescente, sem substituir o arquivo válido; ao fechar, aguarde a fila terminar e ofereça a opção de fechar mesmo assim se a gravação falhar.
- **Log sem dados sensíveis:** falhas inesperadas são registradas em `%LocalAppData%\DearNotes\logs\app.log`; nunca registre título ou conteúdo de notas no log.
- **Instância única:** o aplicativo usa um `Mutex` nomeado. Não contorne essa proteção nem abra duas instâncias sobre o mesmo armazenamento.
- **Evolução:** novas dependências externas exigem justificativa no README; hoje a única dependência externa é o xUnit, restrito ao projeto de testes. As fontes em `DearNotes/Fonts` são recursos embutidos sob a SIL Open Font License, não pacotes. DPAPI e AES-GCM são APIs do próprio .NET para Windows e não contam como dependências externas. Prefira extrair interfaces quando o código precisar ser testado, sem criar camadas cerimoniais.
- **Compatibilidade de dados:** `notes.json` é um envelope cifrado com `Protection` e `FormatVersion` (atualmente **1**). O documento decifrado usa `SchemaVersion` (atualmente **1**) e contém a lista de notas. Mudanças de formato exigem incremento da versão, migração dos dados existentes, testes com o formato anterior e atualização do README. Os formatos legados — lista simples de notas e documento versionado em texto puro — continuam sendo lidos e são cifrados no próximo salvamento. Uma cor ausente ou fora do formato `#RRGGBB` não invalida o arquivo: `NoteStorage` substitui só essa cor por `NotePalette.DefaultColor`. Versões futuras são tratadas como dados inválidos, com cópia de segurança preservada; são mantidas no máximo **5** cópias `notes-invalid-*`. Mudanças de nome ou de pasta de armazenamento exigem migração automática e preservação dos arquivos antigos.
- **Cada funcionalidade nova:** crie os arquivos nas pastas e namespaces corretos (`DearNotes.Models`, `DearNotes.ViewModels`, `DearNotes.Views`, `DearNotes.Services`) e atualize o README e este arquivo.

## Convenções de código

- O código deve seguir os princípios **SOLID** e **Clean Code**, mantendo o estilo já existente no projeto (C# moderno, `Nullable` habilitado, tipos explícitos quando ajudam a leitura).
- **Métodos não devem acumular funções:** cada método faz uma única coisa; se a descrição precisa de "e", divida.
- **Comentários explicam o porquê** de uma decisão não óbvia (transação, cópia histórica, tolerância de relógio); nunca repetem o que o código já diz.
- **Nomes de variáveis dizem o que armazenam**, sem abreviações confusas e sem o tipo no nome.
- Use `PascalCase` para tipos, propriedades, métodos e eventos; `camelCase` para parâmetros, locais e campos (seguindo o existente, sem prefixo `_`). Sufixe métodos assíncronos com `Async`.
- Identificadores e código em **inglês**; textos de interface e mensagens ao usuário em **português**.
- Uma classe por arquivo, nome do arquivo igual ao da classe. Evite `using` não utilizado e código comentado.
- Evite números mágicos: nomeie constantes ou use configuração quando o valor tiver significado de domínio.
- **Estilo verificado por ferramenta:** `.editorconfig` define formatação, nomenclatura e severidade; `Directory.Build.props` liga os analisadores e trata avisos como erro. Não desative uma regra nem use `#pragma` para passar o build — corrija o código. Nomes de teste usam `Metodo_Cenario_Resultado` e por isso `CA1707` está desativado apenas em `DearNotes.Tests/.editorconfig`.
- **Antes de commitar:** rode `dotnet format` e confirme que `dotnet format --verify-no-changes` termina com sucesso. A CI repete a verificação, o build e os testes.

## Documentação

Atualize o **README.md** e este **AGENTS.md** no **mesmo commit** sempre que uma alteração mudar:

- comportamento visível ao usuário (fluxos, atalhos, mensagens, limites);
- arquivos, pastas ou responsabilidades de classes;
- formato ou local dos dados persistidos;
- comandos de build, execução ou teste;
- dependências, requisitos de sistema ou plataforma suportada.

## O que não fazer

### Código

- **Não usar tipos genéricos/inseguros para "calar" erros:** proibido usar `any`, `@ts-ignore`, `# type: ignore`, `dynamic` ou suprimir warnings do linter/compilador para fazer o código passar. Em C#, isso inclui `#pragma warning disable`, `[SuppressMessage]` sem justificativa real, o operador `!` (null-forgiving) sem garantia documentada e `object` para evitar tipagem correta.
- **Não deixar código morto ou placeholders:** nunca entregue respostas com `// TODO: implementar aqui`, `pass`, `NotImplementedError`, `throw new NotImplementedException()` ou funções vazias simulando comportamento.
- **Não engolir exceções:** proibido usar blocos `try/catch` vazios ou capturar exceções genéricas (`Exception`, `catch (e) { }`) sem logar ou tratar adequadamente. Prefira exceções específicas com filtro `when`; quando a falha for esperada, retorne um resultado explícito.
- **Não hardcodar valores sensíveis ou de ambiente:** nunca insira URLs, chaves de API, credenciais, portas ou caminhos absolutos locais diretamente no código. Use `AppPaths`/`Environment` para caminhos. Chaves de criptografia nunca devem ser fixas no código de produção; nos testes, use apenas as chaves fixas isoladas em `FixedKeyProvider`.
- **Não enfraquecer a criptografia:** não remova a autenticação AES-GCM, não reutilize nonces, não grave a chave em texto puro e não trate falhas de descriptografia como arquivo vazio para forçar a abertura do aplicativo.

### Git

- **Não commitar direto na `main`/`master`:** antes de commitar, confirme que está em uma branch de feature/fix (`git branch --show-current`). Se não estiver, crie uma antes.
- **Não fazer `git push` sem confirmação:** alterações ficam apenas locais até o desenvolvedor revisar o `git diff` e autorizar o envio ao remoto.
- **Mensagens de commit:** seguem a skill local `conventional-commit-review`, que define tipo, escopo e tamanho a partir do histórico do repositório.
