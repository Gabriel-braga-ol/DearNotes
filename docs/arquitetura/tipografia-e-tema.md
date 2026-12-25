# Tipografia e tema

Leia antes de mexer em fontes, tamanhos de texto, cores, ícones, botões circulares ou no seletor de cor.
Também vale ao acrescentar uma fonte às Configurações ou criar uma janela nova.
As regras curtas ficam no [AGENTS.md](../../AGENTS.md); aqui estão os detalhes e os motivos.

## Tema

- Cores e brushes compartilhados ficam em `Themes/Theme.xaml` e são referenciados por `StaticResource`.
- A cor individual da nota continua vindo dos dados (`Note.Color`).

## Tipografia

- Famílias, pesos, tamanhos e alturas de linha são tokens em `Themes/Theme.xaml` (`*FontFamily`, `*FontWeight`, `*FontSize`, `*LineHeight`); as Views só os referenciam por `StaticResource` e não escrevem nomes de fonte nem tamanhos literais; a exceção são os tokens que mudam com as Configurações (`TitleFontFamily`, `TitleFontWeight`, `HandFontFamily`, `NoteBodyFontSize`, `NoteBodyLineHeight`, `DeskNoteBodyFontSize`, `DeskNoteBodyLineHeight` e `NotePreviewFontSize`), sempre referenciados por `DynamicResource`.
- `UiFontFamily` (Inter embutida, com Segoe UI Variable e Segoe UI como alternativas) é aplicada na raiz de cada janela e vale para a barra da janela, botões, abas, busca, rótulos e estados vazios, que usam `UiTitleFontWeight`; ela não muda com as Configurações.
- `TitleFontFamily` com `TitleFontWeight` vale só para os títulos das notas: a lista lateral, o campo e o marcador "Título" do editor principal, as cartas do leque e o editor do Desk ("Sem título", em itálico, continua na `UiFontFamily`, a única com itálico embutido).
- `HandFontFamily` vale apenas para o conteúdo das notas: os campos de texto dos editores, o marcador "Comece a escrever…" sobre eles, a prévia da lista e o texto das cartas do Desk, sempre com `HandFontWeight` e `HandFontStyle` (regular, sem itálico) e, fora a prévia cinza da lista, com `HandTextBrush` (`#3A3A3A`), porque as fontes manuscritas não têm outras variações.

### Tamanhos

| Texto | Tamanho |
| --- | --- |
| Corpo da nota na janela principal | 22 px, altura de linha de 1,55 |
| Corpo da nota no Desk | 19 px, altura de linha de 1,55 |
| Prévia da lista | 15 px, em uma linha com reticências |
| Título da nota | 17 px |
| Metadados | 12 px |
| Botões e abas | 13 px |
| Rótulos em caixa alta | 11 px |

### Fontes selecionáveis

- Nas Configurações, cada opção aparece escrita na própria fonte (`FontOptionFamilyConverter` e `FontOptionWeightConverter`), com uma prévia curta: "Ideia de projeto" nos títulos e "- comprar pão e café" no texto. Títulos e texto são escolhidos de forma independente.

- As fontes selecionáveis ficam numa lista só, `NoteFonts` (no Core: nome mostrado, família, peso e escala dos tamanhos do texto), usada pelos seletores, pela validação de `settings.json` e por `NoteFontThemeService`; para oferecer uma fonte nova, acrescente-a ali e embuta o arquivo, sem duplicar a lista em Views ou ViewModels.
- As manuscritas usam peso Normal (negrito seria sintetizado) e as demais fontes de título, SemiBold.
- `NoteFontThemeService` lê de `Theme.xaml` os tamanhos do texto uma única vez, como base, e grava em `Application.Resources` a família, o peso e os tamanhos multiplicados pela escala da fonte (tamanhos e alturas de linha, para manter a proporção de 1,55).

### Ícones das ações

- Os ícones das ações usam `IconFontFamily` (Segoe Fluent Icons, com Segoe MDL2 Assets como alternativa) ou `Path` vetorial, nunca imagens.

### Arquivos de fonte

- As fontes ficam em `Fonts/`, incluídas por `<Resource Include="Fonts\*.ttf" />` (as licenças também, por `Fonts\*-OFL.txt`), e são referenciadas por caminho relativo à pasta `Themes/` (`../Fonts/#Família`), já que o URI `pack://application:,,,` contém vírgulas e quebraria a lista de alternativas.
- Use arquivos estáticos, não fontes variáveis, que o WPF não interpreta por eixo, e só nos pesos usados; quando a fonte só é publicada como variável (Nunito, Shantell Sans), use a instância estática do Google Fonts e confira se a família resolvida tem o nome esperado.
- `ThemeFontsTests` confere que cada família do tema e de `NoteFonts` resolve para o arquivo embutido, no peso real e sem simulação, e que a licença OFL de cada uma está embutida, pois o WPF cai em silêncio na alternativa quando a fonte não carrega.

### Renderização e limites do WPF

- As janelas usam `TextOptions.TextFormattingMode="Ideal"` e `TextRenderingMode="Grayscale"`, para suavização em tons de cinza.
- O WPF não tem espaçamento entre letras; não o simule com transformações.
- A SF Pro não pode ser embutida, pois sua licença restringe o uso a plataformas da Apple; novas fontes precisam de licença que permita redistribuição, com o arquivo de licença ao lado.
- O espaço das linhas vazias não pode ser reduzido sozinho: o `TextBox` usa uma altura única para todas as linhas, e mudar isso exigiria trocar os editores por `RichTextBox`, o que foi descartado por enquanto.

### Fontes embutidas

| Arquivo em `DearNotes/Fonts/` | Uso |
| --- | --- |
| `Inter-*.ttf` | Interface: Regular, Medium, SemiBold, Bold e Italic (estáticas). Também é a fonte padrão dos títulos. |
| `Excalifont-Regular.ttf` | Texto das notas por padrão e opção de título (fonte do Excalidraw). |
| `PatrickHand-Regular.ttf` | Opção manuscrita do texto. |
| `GochiHand-Regular.ttf` | Opção manuscrita do texto (escala 0,95). |
| `Kalam-Regular.ttf` | Opção manuscrita do texto (escala 0,95). |
| `ShantellSans-Regular.ttf` | Opção manuscrita do texto. |
| `Nunito-SemiBold.ttf` | Opção de título (só SemiBold). |
| `DMSans-SemiBold.ttf` | Opção de título (só SemiBold). |
| `Lora-SemiBold.ttf` | Opção de título (só SemiBold). |

Origem dos arquivos:

- A Excalifont foi convertida de WOFF2 para TTF sem alterações, porque o WPF não lê WOFF2.
- DM Sans e Lora vêm dos arquivos estáticos dos repositórios de origem.
- Nunito e Shantell Sans vêm das instâncias estáticas servidas pelo Google Fonts.

Todas usam a SIL Open Font License 1.1, com a licença ao lado, em `<Família>-OFL.txt`. São embutidas para que a aparência não dependa do que está instalado.

## Ícone do aplicativo

- `Assets/app.ico` é o `ApplicationIcon` do executável e também um `Resource`, exposto uma única vez como `AppIcon` em `Themes/Theme.xaml`; as janelas usam `Icon="{StaticResource AppIcon}"`.
- Na barra de título, use `TitleBarIconStyle`, que escolhe o maior tamanho com `LargestIconFrameConverter`, pois o `Image` do WPF desenha sempre o primeiro quadro do arquivo e o de 16 px ficaria borrado em telas com escala de DPI.
- Os ícones das ações continuam em fonte ou `Path`.

## Botões circulares

- `CircleIconButtonStyle` (`Themes/Theme.xaml`) é o botão de 32 px só com ícone, com o mesmo fundo, hover e pressionado do botão em pílula e um anel de foco do teclado; o ícone vem como conteúdo (`Path` vetorial ou glifo de `IconFontFamily`) e herda o `Foreground`.
- O topo da lista usa **+** (`CreateNoteCommand`) e a engrenagem (`OpenSettingsCommand`), a 8 px um do outro.

## Botões em pílula

- `PillButtonStyle` (`Themes/Theme.xaml`) é o botão de 30 px com texto, usado na janela principal, nas Configurações e na senha do backup.

## Cor da nota e seletor de cor

- Notas novas recebem uma cor da paleta automaticamente. Uma nota com cor de uma paleta anterior a mantém, sem amostra destacada, até que outra seja escolhida.
- As cores disponíveis vêm de `NotePalette`, no Core, usada pelo `NotesRepository` na criação e exposta pelos dois ViewModels (`NoteColors`).
- Os editores usam o estilo `NoteColorPickerStyle` (`Themes/NoteColorPicker.xaml`): cada amostra é um botão que executa `ChangeNoteColorCommand`, e o ViewModel só aceita cores da paleta.
- Não ligue o seletor a `Note.Color` por `SelectedItem` em duas vias, que pode gravar `null` quando a cor da nota não está na paleta, e não duplique a paleta em Views ou ViewModels.

### Aparência das amostras

- Cada amostra é um quadrado de 16 px com cantos de 5 px, sem borda, a 6 px da seguinte; ao passar o ponteiro, com o foco do teclado e na cor atual, um contorno de 2 px que acompanha os cantos aparece em 120 ms (opacidade de 0 a 1).
- A cor do contorno é a da amostra escurecida por `ColorShading`, com as frações de `NotePalette.SwatchOutlineLightnessReduction` e `SwatchOutlineSaturationReduction`, aplicada por `SwatchOutlineConverter`; cada estado tem a própria camada de contorno, para que o fim de um não apague outro ainda ativo.
- Não escreva cores de contorno à mão.
