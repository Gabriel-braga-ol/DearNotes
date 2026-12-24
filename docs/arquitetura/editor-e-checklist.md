# Editor, checklist e busca

Leia antes de mexer no campo de texto das notas, na checklist, no esmaecimento do texto ou na busca da lista.
Também vale ao criar ou alterar um conversor de `Views/Converters`.
As regras curtas ficam no [AGENTS.md](../../AGENTS.md); aqui estão os detalhes e os motivos.

## Checklist

- O editor continua sendo um `TextBox`.
- `Note.Content` guarda os itens em markdown (`- [ ] `/`- [x] `); `ChecklistTextConverter`, na ligação do texto, troca esse prefixo pelo marcador invisível de dois caracteres do editor (EM SPACE ou EM QUAD, que têm a mesma largura e guardam o estado, mais THIN SPACE) e o converte de volta ao gravar.
- As regras de texto (conversão, alternância, Enter, Backspace, Delete, `[] ` digitado e cursor fora do marcador) ficam em `ChecklistText`, no Core, com testes, e devolvem `TextEdit`s; `Views/Behaviors/ChecklistEditor` só liga teclas e colagem a elas e aplica as alterações entre `BeginChange`/`EndChange`, para um único desfazer.

### Camada visual

- `Views/Controls/ChecklistOverlay`, dentro do modelo do `TextBox` (`NoteContentTextBoxStyle`, em `Themes/NoteTextEditor.xaml`), desenha a caixa sobre o marcador e, nos itens marcados, um véu na cor da nota a 55% e a linha do tachado, com transição de 150 ms quando o estado de um único item muda.
- As posições vêm de `GetRectFromCharacterIndex`, caractere a caractere: `GetCharacterIndexFromLineIndex` e `GetLastVisibleLineIndex` dão índices errados com altura de linha fixa.
- As cores da caixa vêm de `ChecklistPalette`.
- Não troque o `TextBox` por `RichTextBox` para isso, não grave os marcadores no arquivo e não altere linhas que não são itens.

## Esmaecimento do texto

- `Views/Behaviors/OverflowFade` aplica um `OpacityMask` na base do campo de texto do editor do Desk somente enquanto há texto escondido abaixo da área visível (pelo `ScrollChanged`), com a altura do token `NoteOverflowFadeHeight`.
- Seletor de cor e rodapé ficam fora da máscara.
- É comportamento visual da View e não muda o texto da nota.

## Busca durante a edição

- O filtro da lista fica no `MainViewModel`, sobre um `ListCollectionView` da coleção do repositório.
- A nota selecionada (`noteKeptVisible`) não sai do resultado enquanto o próprio texto muda; ao trocar a seleção ela é reavaliada sozinha com `EditItem`/`CommitEdit`, que remove ou insere só aquele item.
- Notas editadas fora da seleção (no Desk) são reavaliadas do mesmo jeito a cada mudança de `Title` ou `Content`, se houver busca ativa.
- Uma busca nova vale para todas as notas, inclusive a selecionada, e, como o filtro **No Desk**, seleciona a primeira nota visível quando a atual não corresponde.
- Não use `Refresh` para mudanças de uma única nota, pois ele recria a lista e perde a rolagem, nem ative o live filtering do WPF, que reavalia de forma assíncrona e esconderia a nota no meio da digitação.

## Conversores

- Conversores de apresentação (tempo relativo, data curta, prévia de uma linha, rótulo da aba do Desk e estado dos chips) ficam em `Views/Converters`, sem regra de negócio e sem acessar arquivos.
- Textos gerados para a interface seguem o português.
