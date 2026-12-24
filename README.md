<img src="docs/logo.png" width="96" alt="Logo do DearNotes">

# DearNotes

Aplicativo de notas para Windows desenvolvido em **C# com WPF**, para organizar lembretes e anotações com edição simples e salvamento automático.

O projeto faz parte do meu aprendizado em C#/.NET, com foco em interfaces desktop, binding de dados, separação de responsabilidades e persistência local.

> **Em desenvolvimento:** os modos Janela e Desk compartilham as mesmas notas e o salvamento automático. O Desk permite fixar notas, visualizar prévias, criar uma nota direto do baralho e abrir o editor em uma janela própria. O visual do leque e as animações foram redesenhados e ainda podem receber ajustes.

## Funcionalidades

- Criação, edição e exclusão de notas com título e conteúdo.
- Cores atribuídas automaticamente a partir de uma paleta compartilhada (`NotePalette`).
- Lista com título, prévia do conteúdo, barra de cor, tempo relativo e destaque da nota selecionada.
- Busca por título ou conteúdo, sem diferenciar maiúsculas e minúsculas, que acompanha a edição: notas alteradas em outra janela entram e saem do resultado na hora, e a nota em edição só é reavaliada quando outra é selecionada.
- Chips **Todas** e **No Desk** para filtrar a lista pelas notas fixadas, com contagem das notas visíveis.
- Exclusão pelo botão do editor ou pela tecla **Delete**, sempre com confirmação.
- Painel do editor com cartão na cor da nota, metadados de criação e atualização e ações de fixar no Desk e excluir.
- Ícone próprio no executável, nas janelas, na barra de tarefas e na barra de título da janela principal e do editor do Desk.
- Moldura personalizada com cantos arredondados, barra de título arrastável e botões de minimizar, maximizar e fechar; a janela maximizada respeita a área útil do monitor.
- Salvamento automático após um segundo sem digitar, em segundo plano: apenas o snapshot mais recente é enfileirado, sem bloquear a interface, com novas tentativas em intervalos crescentes (até 30 s) quando a gravação falha.
- Persistência local em JSON cifrado com formato versionado, identificador estável e datas de criação e atualização por nota.
- Criptografia em repouso com AES-GCM de 256 bits; a chave aleatória é protegida pelo DPAPI no escopo do usuário atual do Windows.
- Mensagens para estados sem seleção ou sem resultados.
- Validação dos dados carregados e preservação de uma cópia de arquivos inválidos.
- Aviso único de falha de gravação, com novas tentativas automáticas, e confirmação antes de fechar quando não é possível salvar.
- Registro de falhas inesperadas em `%LocalAppData%\DearNotes\logs\app.log`, sem registrar o conteúdo das notas.
- Execução em instância única: uma segunda abertura apenas informa que o aplicativo já está em execução.
- Migração automática das notas da instalação anterior (`SideNotes`) na primeira execução, preservando os arquivos originais.
- Fixação de quantas notas quiser no Desk, compartilhadas com o modo Janela. O leque mostra oito de cada vez; as demais ficam atrás do bloco **+N mais**, ao lado do botão **+**, e podem ser percorridas pela roda do mouse, pelo próprio bloco ou pelo teclado. A janela principal continua mostrando todas as notas.
- Baralho lateral discreto, com uma pílula na cor de cada uma das oito primeiras notas fixadas (e a contagem **+N** das demais logo abaixo), que abre o leque ao aproximar o ponteiro: as notas entram como telhas sobrepostas, uma 45 ms depois da outra, cada uma com sua cor e uma aba vertical com o nome. O nome, em Inter, caixa alta e peso 600, lido de baixo para cima, ocupa a parte da aba que não fica coberta pela carta seguinte, com 8 px de folga em cada ponta: começa em 10 px e diminui de 0,5 em 0,5 px, até 8 px, para que títulos curtos e médios caibam inteiros; títulos mais longos são cortados com um leve esmaecimento no fim. O encaixe é refeito quando o título muda, quando uma nota entra ou sai do Desk e quando o Desk muda de tamanho.
- Carta escolhida no leque desliza para fora do baralho em tamanho completo, com título e texto.
- Criação de nota direto do Desk: o botão **+** cria a nota já fixada, rola o leque até ela quando necessário e abre o editor.
- Editor do Desk em janela própria, com salvamento automático independente da seleção na janela principal.
- Janela do editor aberta no mesmo monitor do Desk, arrastável pela barra superior e fechada junto com o Desk. O rodapé mostra "Atualizada há X · Salva automaticamente" e, quando não cabe em uma linha, passa "Salva automaticamente" para a linha de baixo em vez de cortar o texto. Quando o texto da nota passa da altura do editor, os últimos 40 px esmaecem, para que a última linha visível não pareça cortada; o efeito some em notas curtas e ao rolar até o fim, e o seletor de cor e o rodapé ficam fora dele.
- Seletor de cor no rodapé dos editores da janela principal e do Desk: escolher uma das cores da paleta muda a cor do cartão e da nota em todas as telas; cada amostra é um quadrado de cantos arredondados, e a cor atual, a amostra sob o ponteiro e a que tem o foco do teclado ganham um contorno na própria cor, mais escura, que surge com uma transição suave. Notas criadas com cores de versões anteriores da paleta mantêm a cor salva, sem amostra destacada, até que outra cor seja escolhida.
- Itens de checklist no texto das notas, nos dois editores: **Ctrl+Shift+C** transforma a linha atual (ou as linhas selecionadas) em itens e, se todas já forem itens, volta ao texto normal; **Ctrl+Enter** ou um clique na caixa marca e desmarca o item; digitar `[] ` ou `[ ] ` no início da linha cria o item (`[x] ` cria marcado, e a forma markdown `- [ ] ` também vale). Enter num item cria outro item vazio logo abaixo (o texto depois do cursor vai junto); Enter num item vazio remove a caixa; Backspace logo depois da caixa a remove e mantém o texto. A caixa tem 16 px, cantos de 4 px e 8 px até o texto, com a borda na cor da nota escurecida; marcada, ganha um fundo um pouco mais escuro que a nota e um ✓ cinza-escuro, e o texto do item fica tachado e esmaecido (45% de opacidade), com transição de 150 ms. Os itens são gravados em markdown (`- [ ] texto` e `- [x] texto`), e copiar texto do editor também leva o markdown. Linhas longas de um item continuam na margem esquerda, sem recuo, porque o campo de texto não tem recuo deslocado; a prévia da lista e as cartas do Desk mostram o markdown.
- Lista de notas da janela principal e conteúdo dos editores da janela principal e do Desk sem barra de rolagem visível; a lista e o texto longo continuam rolando pela roda do mouse, pelo teclado e pelo cursor.
- Arraste do Desk com o botão direito, a partir de qualquer parte dele, entre monitores, encaixe nas laterais e restauração do monitor e da posição ao iniciar.
- Recuperação do Desk no monitor principal quando a tela utilizada é desconectada.
- Adaptação do tamanho e do posicionamento do Desk entre monitores com escalas de DPI diferentes.
- Navegação do Desk por teclado, com foco visível, abertura e recolhimento do leque e troca de notas.
- Tipografia em três camadas, centralizada em `Themes/Theme.xaml`: a interface (barra da janela, botões, abas, busca e rótulos) usa sempre a Inter, embutida no aplicativo, com Segoe UI Variable e Segoe UI como alternativas; os títulos das notas (na lista, no editor da janela principal, nas cartas e no editor do Desk) usam a fonte de títulos escolhida, Inter por padrão; o texto das notas, nos editores, na prévia da lista e nas cartas do Desk, usa a fonte manuscrita escolhida, Excalifont (a fonte do Excalidraw) por padrão, sempre no peso regular, sem itálico e na cor `#3A3A3A` (a prévia da lista fica em cinza). Tamanhos: corpo da nota de 22 px no editor da janela principal e de 19 px no Desk, ambos com altura de linha de 1,55; prévia da lista de 15 px, em uma linha com reticências; título da nota de 17 px; metadados de 12 px; botões e abas de 13 px; rótulos em caixa alta de 11 px. Kalam e Gochi Hand, mais largas, usam 95% desses tamanhos e alturas de linha. O texto usa suavização em tons de cinza.
- Botões circulares no topo da lista: **+** cria uma nota e a engrenagem abre as **Configurações**.
- Janela de **Configurações**, modal e centralizada sobre a janela principal, com as mudanças aplicadas e salvas na hora, sem botão de salvar:
  - **Desk:** "Mostrar a pílula por cima de outros aplicativos" mantém o Desk (faixa de pílulas e leque) e o editor aberto por ele acima das outras janelas.
  - **Fontes:** "Fonte dos títulos" (Inter, Nunito, DM Sans e Lora em SemiBold, ou Excalifont no peso regular) e "Fonte do texto" (Excalifont, Patrick Hand, Kalam, Gochi Hand e Shantell Sans), escolhidas de forma independente. Cada opção aparece escrita na própria fonte, com uma prévia curta abaixo ("Ideia de projeto" nos títulos, "- comprar pão e café" no texto). A troca aparece na hora em todas as janelas abertas.

## Tecnologias

- C# e .NET 10 (`net10.0-windows`).
- WPF e XAML.
- Binding de dados e `INotifyPropertyChanged`.
- `ObservableCollection` e `ICollectionView`.
- `DispatcherTimer` para o atraso do salvamento automático.
- Gravação das notas em segundo plano a partir de snapshots imutáveis.
- Mutex nomeado para garantir instância única do aplicativo.
- `System.Text.Json` para leitura e gravação dos dados.
- Criptografia AES-GCM e DPAPI (`System.Security.Cryptography.ProtectedData`, incluído no .NET 10 para Windows) para proteger as notas em repouso.
- xUnit para os testes automatizados do núcleo.
- Fontes embutidas como recurso do aplicativo em `DearNotes/Fonts`, para que a aparência não dependa do que está instalado: Inter (Regular, Medium, SemiBold, Bold e Italic, em arquivos estáticos, porque o WPF não interpreta os eixos de fontes variáveis) as opções de título Nunito, DM Sans e Lora (só o arquivo SemiBold, o único peso usado) e as manuscritas Excalifont (a fonte do Excalidraw, convertida de WOFF2 para TTF sem alterações, já que o WPF não lê WOFF2), Patrick Hand, Gochi Hand, Kalam e Shantell Sans (só o Regular). DM Sans e Lora vêm dos arquivos estáticos dos repositórios de origem; Nunito e Shantell Sans, que só são publicadas como fontes variáveis, vêm das instâncias estáticas servidas pelo Google Fonts. Todas são distribuídas sob a SIL Open Font License 1.1, com a licença ao lado de cada arquivo (`<Família>-OFL.txt`), também embutida no aplicativo junto com as fontes. A SF Pro não foi usada porque sua licença restringe o uso a plataformas da Apple.
- APIs do Windows (Win32) via P/Invoke para consultar monitores, DPI efetivo, posicionar o Desk e ajustar a moldura da janela principal (cantos arredondados e maximização na área útil).
- `WindowChrome` para arraste, redimensionamento e botões da janela personalizada.
- Reconhecimento de DPI por monitor com `PerMonitorV2` no manifesto do aplicativo.

## Como executar

### Requisitos

- Windows.
- SDK do .NET 10.
- Para executar pelo Visual Studio: uma versão compatível com .NET 10 e a carga de trabalho **Desenvolvimento para desktop com .NET**.

### Pelo Visual Studio

1. Baixe ou clone este repositório.
2. Abra a solução `DearNotes.slnx`.
3. Defina `DearNotes` como projeto de inicialização, se necessário.
4. Execute com **F5**.

### Pelo terminal

Na pasta raiz do repositório, que contém `DearNotes.slnx`, execute:

```powershell
dotnet run --project ".\DearNotes\DearNotes.csproj"
```

### Testes e qualidade

Os testes automatizados cobrem a geometria do Desk, a criptografia, a leitura e a gravação dos arquivos JSON. Execute na raiz do repositório:

```powershell
dotnet test ".\DearNotes.slnx"
```

O build aplica os analisadores oficiais do .NET no nível mais recente e trata qualquer aviso como erro. A formatação é verificada com:

```powershell
dotnet format ".\DearNotes.slnx" --verify-no-changes
```

Para corrigir a formatação automaticamente, execute o mesmo comando sem `--verify-no-changes`. A pipeline em `.github/workflows/ci.yml` roda restauração, verificação de formatação, build e testes em `windows-latest` a cada push e pull request.

## Como usar

1. Clique no botão circular **+**, no topo da lista, para criar uma anotação.
2. Edite o título e o conteúdo no painel à direita. As alterações são salvas automaticamente.
3. Use **Buscar notas** para localizar uma palavra no título ou no conteúdo. Se a nota aberta não corresponder à busca, a primeira nota encontrada é selecionada. Enquanto você edita uma nota, ela não sai da lista, mesmo que o texto deixe de corresponder; ao selecionar outra nota ou mudar a busca, ela é reavaliada. Limpe o campo para mostrar todas as notas novamente.
4. Use os chips **Todas** e **No Desk** para alternar entre a lista completa e apenas as notas fixadas. A contagem ao lado do título mostra quantas notas estão visíveis.
5. Para mudar a cor da nota, clique numa das amostras de cor no rodapé do editor; a cor atual fica destacada e a mudança é salva automaticamente.
6. Para criar uma lista de tarefas, digite `[] ` no início de uma linha ou use **Ctrl+Shift+C** nas linhas selecionadas. Marque os itens com um clique na caixa ou com **Ctrl+Enter**; Enter num item vazio encerra a lista.
7. Use **Fixar no Desk** no topo do editor para enviar a nota ao Desk; o mesmo botão a desafixa.
8. Para excluir, use **Excluir** no topo do editor ou selecione uma nota na lista e pressione **Delete** com o foco na lista. A exclusão sempre pede confirmação. Ao editar um texto, Delete mantém sua função normal de apagar caracteres.
9. Clique na engrenagem, ao lado do **+**, para abrir as **Configurações**. Ligue "Mostrar a pílula por cima de outros aplicativos" para manter o Desk sempre visível e escolha as fontes dos títulos e do texto; tudo vale na hora e é salvo automaticamente. Feche pelo **✕** ou com **Escape**.

Criar uma nota limpa a busca e o filtro **No Desk** para que a nova anotação fique visível. Ao excluir, a próxima seleção é escolhida entre as notas visíveis na lista. Também é possível arrastar a janela pela barra de título personalizada, usar duplo clique nela para maximizar ou restaurar e acessar o menu do sistema com **Alt+Espaço**.

### Modo Desk

1. Selecione uma nota na janela principal e use a ação de fixar no Desk, ou use o botão **+** do Desk para criar uma nota já fixada e abrir o editor. Não há limite de notas fixadas. O leque mostra até oito cartas de cada vez; com oito, elas ficam mais sobrepostas para caber na altura do Desk.
2. Recolhido, o Desk é uma faixa fina encostada na borda da tela, com uma pílula na cor de cada uma das oito primeiras notas fixadas; com mais notas, a faixa mostra **+N** abaixo das pílulas. Aproxime o ponteiro dela para abrir o leque: as notas entram como telhas sobrepostas, de cima para baixo, uma 45 ms depois da outra, mostrando apenas a aba vertical com o nome. O botão **+** aparece logo abaixo da última carta. Clicar na faixa também abre o leque. Sem notas fixadas, a faixa dá lugar ao botão **+**. O leque sempre abre a partir das primeiras notas.
3. Com mais de oito notas fixadas, o bloco **+N mais** aparece ao lado do botão **+** e indica quantas notas vêm depois da última carta. Clique nele para ver as próximas oito; depois da última, ele vira **Voltar ao início**. Com o leque aberto, a roda do mouse rola as cartas de uma em uma.
4. Passe o mouse sobre uma aba para escolher a nota: a carta desliza para fora do baralho em tamanho completo, com título e texto. Ela continua aberta enquanto o ponteiro estiver sobre ela; subir ou descer pela coluna de abas troca a carta escolhida, e sair do Desk a devolve ao lugar. Clique nela para abrir a janela do editor, que entra deslizando a partir do lado do Desk. Clicar na carta da nota já aberta traz o editor de volta à frente.
5. Edite o título e o conteúdo. Use as amostras de cor na parte inferior para mudar a cor da janela; a nova cor vale para a nota em todas as telas e é salva automaticamente. A janela abre centralizada no mesmo monitor do Desk, pode ser arrastada pela barra superior e salva automaticamente, mesmo quando outra nota está selecionada na janela principal.
6. Use o botão **✕** ou **Escape** para fechar o editor. O leque recolhe após uma pequena pausa ao retirar o mouse; a nota aberta permanece no editor.
7. Mantenha o botão direito pressionado sobre qualquer parte do Desk (faixa de pílulas, abas ou cartas) e arraste para ajustar a altura, mudar de lado ou levar o Desk para outro monitor. Ao soltar, ele se encaixa na lateral da tela onde está o cursor e salva o monitor e a posição.

Também é possível operar o Desk pelo teclado. Com o foco no baralho, **Enter** ou **Espaço** abre e recolhe o leque, e **Escape** o recolhe. Com o leque aberto, use **Tab** ou as setas para percorrer as cartas (a carta com o foco desliza para fora do baralho, como no hover; nas pontas do leque, as setas rolam para as notas seguintes ou anteriores e, depois da última nota fixada, voltam à primeira), **Enter** ou **Espaço** para abrir a nota e **Escape** para recolher o leque e devolver o foco ao baralho. O foco atual é indicado por um contorno no baralho e na carta.

Por padrão, o Desk e o editor se comportam como janelas comuns e podem ficar atrás de outros aplicativos. Com "Mostrar a pílula por cima de outros aplicativos" ligado nas Configurações, os dois ficam sempre acima das outras janelas; a mudança vale na hora e também ao iniciar, sem alterar o leque, o arraste nem a posição salva.

Uma nota aberta permanece no editor ao retirar o mouse. Desafixar ou excluir essa nota pela janela principal fecha o editor. Ao fechar a janela principal, as janelas do Desk e do editor também são fechadas.

O posicionamento considera a área útil do **monitor escolhido**, descontando o espaço da barra de tarefas. O Desk fica encostado na borda lateral, para que as cartas pareçam sair de trás dela, e mantém uma pequena folga em relação ao topo e à base. A escala de DPI usada no cálculo vem do próprio monitor de destino, inclusive antes de a janela ser movida. O Desk acompanha as mudanças de escala de DPI entre telas e recalcula o encaixe quando a configuração dos monitores muda. Se o monitor utilizado for desconectado, o Desk recolhe e é reposicionado no principal. Reconectar a tela não o move automaticamente de volta.

A recuperação automática após uma desconexão não substitui a preferência salva; um novo arraste salva a nova posição.

## Armazenamento

As notas são armazenadas neste caminho do usuário do Windows:

```text
%LocalAppData%\DearNotes\notes.json
```

O conteúdo de cada nota é texto simples; os itens de checklist ficam no próprio texto, em markdown (`- [ ] texto` e `- [x] texto`), sem mudar o formato do arquivo.

O arquivo é um envelope JSON com o documento de notas **cifrado**. O envelope identifica o esquema de proteção e a versão do formato:

```json
{
  "Protection": "dpapi-aes-gcm",
  "FormatVersion": 1,
  "KeyId": "A1B2C3D4E5F60708",
  "Nonce": "…",
  "Tag": "…",
  "Ciphertext": "…"
}
```

A chave de 256 bits fica em `%LocalAppData%\DearNotes\notes.key`, protegida pelo DPAPI no escopo do usuário atual. O AES-GCM usa um nonce aleatório a cada gravação e uma tag de autenticação que detecta alterações no arquivo. Se a chave não corresponder ao envelope, ou se o conteúdo tiver sido adulterado, o aplicativo informa a falha e encerra **sem sobrescrever** as notas existentes.

Depois de decifrado, o conteúdo é o documento versionado. A versão atual é a **1**:

```json
{
  "SchemaVersion": 1,
  "Notes": [
    {
      "Id": "0f8fad5b-d9cb-469f-a165-70867728950e",
      "Title": "Compras",
      "Content": "Leite",
      "Color": "#A7E3CC",
      "IsPinnedToDesk": false,
      "CreatedAt": "2026-11-16T12:34:56+00:00",
      "UpdatedAt": "2026-11-16T12:40:00+00:00"
    }
  ]
}
```

Arquivos antigos que contêm apenas a lista de notas (sem `SchemaVersion`) ou o documento versionado em texto puro continuam sendo lidos. O formato legado é migrado automaticamente na leitura: o aplicativo gera um identificador para cada nota e usa a data atual como criação e atualização. Todo conteúdo é gravado cifrado no próximo salvamento. Versões de formato mais novas que a suportada são tratadas como dados inválidos, com cópia de segurança preservada.

Na gravação, o aplicativo escreve primeiro em `notes.json.tmp` e depois substitui o arquivo principal. O autosave grava em segundo plano uma cópia das notas e, ao fechar a janela principal, aguarda a fila terminar antes de encerrar. Ao detectar JSON ou dados inválidos, preserva uma cópia chamada `notes-invalid-<identificador>.json` e informa sua localização. São mantidas no máximo **5** cópias inválidas; as mais antigas são removidas. A cor é a exceção: uma nota sem cor ou com cor fora do formato `#RRGGBB` não invalida o arquivo; ela recebe a cor padrão da paleta, as demais notas carregam normalmente e a cor corrigida é gravada no próximo salvamento. A cópia preserva os bytes originais: arquivos cifrados continuam cifrados e arquivos legados em texto puro continuam em texto puro.

> [!IMPORTANT]
> Ao copiar as notas manualmente, copie `notes.json` e `notes.key` juntos. Sem a chave, o arquivo cifrado não pode ser recuperado. A recriação do perfil do Windows ou uma reinstalação do sistema também podem invalidar a proteção DPAPI da chave.


A indicação de quais notas estão fixadas no Desk também é salva em `notes.json`. O identificador do monitor, o lado e a posição vertical do baralho ficam em um arquivo separado:

```text
%LocalAppData%\DearNotes\desk_position.json
```

A posição vertical é armazenada proporcionalmente à área disponível e restaurada ao iniciar. Se o monitor salvo não estiver disponível, ou se o arquivo antigo não contiver seu identificador, o Desk usa o monitor principal. Se esse arquivo não existir ou contiver dados inválidos, o Desk usa a posição padrão: lado direito, centralizado no monitor principal. Falhas de leitura ou gravação da posição são registradas na saída de depuração.

As preferências da janela de Configurações ficam em texto puro, porque não contêm dados das notas:

```text
%LocalAppData%\DearNotes\settings.json
```

```json
{
  "DeskAlwaysOnTop": false,
  "TitleFont": "Inter",
  "BodyFont": "Excalifont"
}
```

O arquivo é gravado a cada mudança, primeiro em `settings.json.tmp` e depois no lugar do principal. Se ele não existir ou for inválido, o aplicativo usa os padrões acima; uma fonte que não está na lista volta à fonte padrão, mantendo os demais valores. Esses casos e as falhas de gravação são registrados em `app.log` e não interrompem o aplicativo.

Na primeira execução com o nome **DearNotes**, se existir a pasta antiga `%LocalAppData%\SideNotes`, o aplicativo copia `notes.json` e `desk_position.json` para a nova pasta. Os arquivos antigos não são apagados e permanecem como cópia de segurança; uma marca interna evita repetir a cópia. Se a migração falhar, o aplicativo é encerrado sem prosseguir.

Falhas inesperadas do aplicativo são registradas em:

```text
%LocalAppData%\DearNotes\logs\app.log
```

O arquivo é rotacionado ao atingir cerca de 1 MB e não contém o título nem o conteúdo das notas.

## Organização do código

O repositório é dividido em três projetos: `DearNotes` (aplicativo WPF), `DearNotes.Core` (modelos, persistência e geometria do Desk, sem dependência das janelas) e `DearNotes.Tests` (testes automatizados com xUnit). A interface segue uma organização baseada em MVVM, com namespaces correspondentes (`DearNotes.Models`, `DearNotes.ViewModels`, `DearNotes.Views` e `DearNotes.Services`). As dependências apontam para o núcleo: o aplicativo e os testes referenciam `DearNotes.Core`, nunca o contrário.

| Arquivo | Responsabilidade |
| --- | --- |
| `DearNotes/App.xaml` e `DearNotes/App.xaml.cs` | Inicialização da criptografia, do repositório compartilhado, das Configurações (leitura de `settings.json` e aplicação das fontes antes da primeira janela) e dos ViewModels, garantia de instância única, tratamento global de falhas, criação das janelas e encerramento dos serviços. |
| `DearNotes.Core/Models/Note.cs` | Dados da nota, incluindo identificador, datas, fixação no Desk e notificações de alteração. |
| `DearNotes.Core/Models/NotePalette.cs` | Paleta de cores das notas, usada na atribuição automática e nos seletores de cor dos editores, que só aceitam cores dela, e frações de escurecimento do contorno das amostras. |
| `DearNotes.Core/Models/ChecklistText.cs` | Regras de texto da checklist: conversão entre o markdown gravado (`- [ ] `/`- [x] `) e o marcador invisível do editor (EM SPACE ou EM QUAD, que guarda o estado, seguido de THIN SPACE), e as edições de cada atalho (alternar linhas, marcar, Enter, Backspace, Delete, conversão de `[] ` digitado e posição do cursor). |
| `DearNotes.Core/Models/ChecklistPalette.cs` | Cores da caixa de seleção derivadas da cor da nota: borda, borda sob o ponteiro e fundo marcado. |
| `DearNotes.Core/Models/ChecklistState.cs`, `ChecklistEdit.cs` e `TextEdit.cs` | Estado de uma linha da checklist, alterações de uma operação e posição do cursor depois delas. |
| `DearNotes.Core/Models/ColorShading.cs` | Escurece uma cor `#RRGGBB` reduzindo luminosidade e saturação e mantendo a matiz; usado no contorno das amostras do seletor. |
| `DearNotes.Core/Models/NotesDocument.cs` | Documento versionado que envolve a lista de notas em `notes.json`. |
| `DearNotes.Core/Models/NoteDocument.cs` | Representação persistida de uma nota, com identificador, conteúdo, cor, fixação e datas. |
| `DearNotes.Core/Models/DeskPosition.cs` | Identificador do monitor, lado e posição vertical do Desk. |
| `DearNotes.Core/Models/AppSettings.cs` | Preferências das Configurações (Desk por cima dos outros aplicativos, fonte dos títulos e fonte do texto), com notificações de alteração; a mesma instância é compartilhada pelo Desk, pelo tema e pela janela de Configurações. |
| `DearNotes.Core/Models/NoteFontOption.cs` e `NoteFonts.cs` | Lista única das fontes selecionáveis (nome mostrado, família do arquivo, peso e escala dos tamanhos do texto), padrões e busca por nome, usada pelos seletores, pela validação de `settings.json` e pela aplicação do tema. |
| `DearNotes.Core/Services/ISettingsStore.cs` e `SettingsStore.cs` | Contrato e implementação da leitura, validação e gravação de `settings.json`, com volta aos padrões e registro em log quando o arquivo falta, é inválido ou traz uma fonte desconhecida. |
| `DearNotes/ViewModels/SettingsViewModel.cs` | Estado da janela de Configurações: aplica cada escolha às configurações compartilhadas e as grava na hora, aceitando só fontes da lista. |
| `DearNotes/Views/SettingsWindow.xaml` e `DearNotes/Views/SettingsWindow.xaml.cs` | Janela modal de Configurações, centralizada sobre a janela principal, com o interruptor do Desk e os seletores de fonte; o code-behind cuida só do arraste e do fechamento. |
| `DearNotes/Views/Converters/FontOptionFamilyConverter.cs` e `FontOptionWeightConverter.cs` | Família e peso de uma opção de fonte, para escrever cada opção do seletor na própria fonte. |
| `DearNotes/Services/NoteFontResources.cs` | Converte uma opção de `NoteFonts` em `FontFamily` e `FontWeight` do WPF, a partir do caminho relativo usado pelo tema. |
| `DearNotes/Services/NoteFontThemeService.cs` | Substitui em `Application.Resources` as fontes dos títulos e do texto e os tamanhos do texto (com a escala da fonte), na inicialização e a cada mudança das Configurações. |
| `DearNotes/ViewModels/MainViewModel.cs` | Seleção, busca, filtro do Desk, contagem de notas visíveis e ações da janela principal, incluindo a confirmação de exclusão, a delegação da criação e do salvamento ao repositório e o pedido de abertura das Configurações. |
| `DearNotes/ViewModels/DeskViewModel.cs` | Visões das notas fixadas (todas, as do leque a partir da posição rolada e as primeiras, representadas pelas pílulas), rolagem do leque, estado do Desk, criação de nota direto do Desk, transições de abertura, fechamento, expansão e mudança de lado e a preferência de ficar por cima dos outros aplicativos. |
| `DearNotes/Views/MainWindow.xaml` | Layout, estilos e bindings da interface, incluindo a moldura personalizada, a lista lateral com os botões circulares de nova nota e de Configurações, os chips de filtro e o editor em cartão. |
| `DearNotes/Views/MainWindow.xaml.cs` | Interações visuais, foco, atalhos, abertura modal das Configurações e botões de minimizar, maximizar e fechar da janela principal. |
| `DearNotes/Views/Converters/RelativeTimeConverter.cs`, `ShortDateConverter.cs` e `PreviewTextConverter.cs` | Conversores de apresentação da lista e do editor: tempo relativo, data curta e prévia do conteúdo em uma linha. |
| `DearNotes/Views/Converters/TabLabelConverter.cs` | Título da nota em maiúsculas e em uma linha para a aba vertical das cartas do Desk. |
| `DearNotes/Views/Converters/MoreNotesLabelConverter.cs` | Texto do bloco **+N mais** do leque, ou **Voltar ao início** quando não há notas depois da última carta. |
| `DearNotes/Views/Converters/DeskFilterConverter.cs` | Liga os chips **Todas** e **No Desk** ao estado de filtro do ViewModel. |
| `DearNotes/Views/Converters/ColorMatchConverter.cs` | Indica qual amostra do seletor corresponde à cor atual da nota. |
| `DearNotes/Views/Converters/SwatchOutlineConverter.cs` | Pincel do contorno de uma amostra do seletor: a cor da amostra escurecida por `ColorShading`. |
| `DearNotes/Views/Behaviors/TabLabelFit.cs` | Encaixa o nome na aba vertical das cartas do leque: mede o texto, diminui a fonte até caber e corta com esmaecimento quando nem o mínimo cabe. |
| `DearNotes/Views/Converters/ChecklistTextConverter.cs` | Converte o conteúdo da nota entre o markdown gravado e o texto do editor, com os marcadores da checklist. |
| `DearNotes/Views/Behaviors/ChecklistEditor.cs` | Atalhos e edição da checklist no campo de texto (Ctrl+Shift+C, Ctrl+Enter, Enter, Backspace, Delete, `[] ` digitado, cursor fora do marcador, cópia e colagem em markdown), aplicados como uma única ação de desfazer. |
| `DearNotes/Views/Controls/ChecklistOverlay.cs` | Camada sobre o texto que desenha as caixas, o véu e o tachado dos itens marcados, com transição de 150 ms; só as caixas recebem o mouse. |
| `DearNotes/Views/Behaviors/OverflowFade.cs` | Esmaece a base do campo de texto do editor do Desk enquanto houver texto escondido abaixo da área visível. |
| `DearNotes/Views/DeskWindow.xaml` e `DearNotes/Views/DeskWindow.xaml.cs` | Baralho lateral, cartas do leque, eventos de mouse, mensagens do Windows, posicionamento do editor e ciclo de vida da janela. |
| `DearNotes/Views/DeskLayoutService.cs` | Estado de posicionamento do Desk: monitor atual, lado, largura, posição vertical, encaixe, passo e altura disponível das cartas do leque, posição da faixa de pílulas e do rodapé do leque (botão **+** e bloco **+N mais**, encaixados do lado da borda), e persistência da posição. |
| `DearNotes/Views/DeskDragController.cs` | Arraste do Desk com o botão direito, a partir de qualquer parte dele: captura do mouse, deslocamento, escolha do monitor, lado e recuperação de falhas do Win32. |
| `DearNotes/Views/DeskFanAnimator.cs` | Abertura e recolhimento do leque, entrada das telhas com 45 ms de intervalo, deslize da carta escolhida, transições do baralho e do botão **+**, largura da janela e atraso de recolhimento ao sair do Desk. |
| `DearNotes/Views/DeskKeyboardNavigator.cs` | Atalhos e navegação por teclado do Desk: abertura e recolhimento do leque, abertura de notas e retorno do foco ao baralho. |
| `DearNotes/Views/NoteEditorWindow.xaml` e `DearNotes/Views/NoteEditorWindow.xaml.cs` | Janela do editor aberta pelo Desk, com entrada animada na direção do baralho, posicionada no monitor atual e arrastável pela barra superior. |
| `DearNotes.Core/Services/DeskNoteWindow.cs` | Regras puras da janela de notas do leque: oito notas visíveis, limites da rolagem, notas restantes e avanço por página com volta ao início. |
| `DearNotes.Core/Services/DeskGeometry.cs` | Cálculos puros de encaixe, posição vertical normalizada, escolha de lado, disposição do leque (aba visível, deslize da carta, escolha da carta pela posição do ponteiro e posição do botão **+**), centralização do editor e posição do arraste. |
| `DearNotes.Core/Services/NotesAutoSaver.cs` | Fila de gravação em segundo plano: mantém uma escrita por vez e substitui o snapshot pendente pelo mais recente. |
| `DearNotes.Core/Services/INoteStore.cs` e `NoteStorage.cs` | Contrato e implementação da leitura, validação, migração do formato antigo, criptografia do envelope e gravação do arquivo de notas. |
| `DearNotes.Core/Services/INoteEncryption.cs`, `IKeyProvider.cs`, `EncryptedNotePayload.cs` e `AesGcmNoteEncryption.cs` | Contratos de criptografia e de fornecimento da chave, payload cifrado e implementação AES-GCM com nonce, tag e identificador da chave. |
| `DearNotes.Core/Services/ProtectedNotesFile.cs` | Envelope JSON interno que envolve o documento cifrado de `notes.json`. |
| `DearNotes/Services/DpapiKeyProvider.cs` | Criação e leitura de `notes.key`, com a chave protegida pelo DPAPI no escopo do usuário atual. |
| `DearNotes.Core/Services/IDeskPositionStore.cs` e `DeskPositionStore.cs` | Contrato e implementação da leitura, validação e gravação de `desk_position.json`. |
| `DearNotes.Core/Services/AppPaths.cs` | Centralização dos caminhos de armazenamento e de log. |
| `DearNotes/Services/INotesRepository.cs` | Contrato da coleção compartilhada e do autosave consumido pelos ViewModels. |
| `DearNotes/Services/NotesRepository.cs` | Coleção compartilhada, acompanhamento das alterações, autosave e comunicação de falhas de salvamento. |
| `DearNotes/Services/IDialogService.cs` e `MessageBoxDialogService.cs` | Contrato e implementação dos avisos e confirmações exibidos ao usuário, sem `MessageBox` nas Views. |
| `DearNotes/ViewModels/RelayCommand.cs` | Implementação de `ICommand` usada pelas ações dos ViewModels. |
| `DearNotes/ViewModels/RelayCommand{T}.cs` | `ICommand` com parâmetro tipado, usada pelo seletor de cor. |
| `DearNotes/Themes/Theme.xaml` | Paleta de brushes, tipografia compartilhada pelas janelas (famílias `UiFontFamily`, `TitleFontFamily`, `HandFontFamily` e `IconFontFamily`, pesos, tamanhos e alturas de linha) e o estilo `CircleIconButtonStyle` dos botões circulares. As fontes dos títulos e do texto e os tamanhos do texto são os padrões que `NoteFontThemeService` substitui conforme as Configurações. Carregada em `App.xaml`. |
| `DearNotes/Assets/app.ico` | Ícone do aplicativo (16, 24, 32, 48, 64 e 256 px), usado no executável e embutido como recurso para as janelas (`AppIcon`, no tema). |
| `docs/logo.png` e `docs/logo.svg` | Logo do DearNotes para a documentação. |
| `DearNotes/Views/Converters/LargestIconFrameConverter.cs` | Maior tamanho do ícone para a barra de título, nítido em telas com escala de DPI. |
| `DearNotes/Fonts/` | Fontes embutidas (Inter, Nunito, DM Sans, Lora, Excalifont, Patrick Hand, Gochi Hand, Kalam e Shantell Sans) e suas licenças, também embutidas. |
| `DearNotes/Themes/NoteTextEditor.xaml` | Estilo do campo de texto das notas nos dois editores: o modelo do `TextBox` com a camada da checklist e o conversor do conteúdo. |
| `DearNotes/Themes/NoteColorPicker.xaml` | Estilo do seletor de cor compartilhado pelos dois editores (amostras de 16 px com cantos de 5 px, 6 px de espaço e contorno animado em 120 ms), carregado em `App.xaml`. |
| `DearNotes/Services/IScreenService.cs` e `DeskScreenService.cs` | Contrato e implementação da consulta dos monitores, área útil, DPI efetivo, posição do cursor e dimensões e posicionamento tolerante a falhas da janela via Win32. |
| `DearNotes/Services/StorageMigration.cs` | Cópia única dos dados da instalação anterior (`SideNotes`) para a pasta atual. |
| `DearNotes/Services/WindowFrameService.cs` | Cantos arredondados da janela via DWM e limites de maximização na área útil do monitor via `WM_GETMINMAXINFO`, com degradação silenciosa em versões anteriores do Windows. |
| `DearNotes/Services/AppLogger.cs` | Registro de falhas inesperadas em arquivo, com rotação por tamanho. |
| `DearNotes.Tests/DeskGeometryTests.cs` | Casos de encaixe, DPI, posição relativa, escolha de lado, disposição do leque, deslize e escolha da carta, botão **+**, editor e arraste. |
| `DearNotes.Tests/NoteStorageTests.cs` e `DeskPositionStoreTests.cs` | Gravação, leitura, validação, migração, criptografia, limites e preservação de arquivos inválidos. |
| `DearNotes.Tests/AesGcmNoteEncryptionTests.cs` | Ida e volta da criptografia, nonces únicos, adulteração de conteúdo e tag, chave incorreta e tamanhos inválidos. |
| `DearNotes.Tests/TemporaryDirectory.cs` | Pasta temporária descartável para os testes de leitura e gravação de arquivos. |
| `DearNotes.Tests/FixedKeyProvider.cs` | Chave fixa usada apenas nos testes para tornar a criptografia determinística e isolada do DPAPI. |
| `DearNotes.Tests/NotesAutoSaverTests.cs` | Gravação em segundo plano, coalescência de snapshots, falhas e gravação síncrona de emergência. |
| `DearNotes.Tests/NoteTests.cs` | Identidade, datas, notificação de atualização e independência das cópias usadas pelo autosave. |
| `DearNotes.Tests/NotePaletteTests.cs` | Cores distintas, cor padrão da nota, comparação sem diferenciar maiúsculas e repetição cíclica da paleta. |
| `DearNotes.Tests/ChecklistTextTests.cs` | Conversão entre markdown e editor, alternância de linhas, marcação, Enter, Backspace, Delete, `[] ` digitado, posição do cursor e deslocamento da seleção. |
| `DearNotes.Tests/ChecklistPaletteTests.cs` | Cores da caixa de seleção: par de referência do design, ordem de escurecimento e cores inválidas. |
| `DearNotes.Tests/ColorShadingTests.cs` | Escurecimento das cores: par de referência do design, cinza, limites e cores inválidas. |
| `DearNotes.Tests/AppIconTests.cs` | Ícone embutido como recurso, com todos os tamanhos, carregado pelo tema e com o maior tamanho escolhido para a barra de título. |
| `DearNotes.Tests/ThemeFontsTests.cs` | Fontes do tema carregadas dos arquivos embutidos, sem cair na alternativa do sistema: Inter com pesos reais, a fonte padrão dos títulos e a do texto, cada opção das Configurações no peso real, sem negrito sintetizado, e a licença OFL embutida de cada família. |
| `DearNotes.Tests/NoteFontsTests.cs` e `NoteFontThemeServiceTests.cs` | Lista de fontes (padrões, pesos, escalas e nomes desconhecidos) e aplicação das fontes e dos tamanhos com escala aos recursos do tema. |
| `DearNotes.Tests/SettingsStoreTests.cs` e `SettingsViewModelTests.cs` | Ida e volta de `settings.json`, arquivo ausente, JSON inválido, fonte desconhecida, falha de gravação e as mudanças das Configurações aplicadas e gravadas na hora. |
| `DearNotes.Tests/MainViewModelTests.cs` e `DeskViewModelTests.cs` | Busca (inclusive durante a edição), filtros, seleção, fixação no Desk, exclusão confirmada, confirmação de fechamento, avisos, pedido das Configurações, estado do leque, rolagem das notas fixadas além das oito visíveis e preferência de ficar por cima dos outros aplicativos. |
| `DearNotes.Tests/DeskNoteWindowTests.cs` | Limites da janela de notas do leque, contagem das notas restantes e avanço por página. |
| `DearNotes.Tests/FakeNotesRepository.cs`, `RecordingDialogService.cs` e `RecordingSettingsStore.cs` | Dublês de `INotesRepository`, `IDialogService` e `ISettingsStore` usados nos testes de ViewModel. |
| `DearNotes/app.manifest` | Configuração de reconhecimento de DPI por monitor (`PerMonitorV2`). |
| `AGENTS.md` | Regras curtas de arquitetura, convenções de código, comandos e restrições; deve ser consultado antes de alterar o projeto. |
| `docs/arquitetura/` | Detalhes de implementação, lidos conforme a tarefa: [tipografia e tema](docs/arquitetura/tipografia-e-tema.md), [Desk e janelas](docs/arquitetura/desk.md), [editor, checklist e busca](docs/arquitetura/editor-e-checklist.md) e [persistência](docs/arquitetura/persistencia.md). |
| `.editorconfig` e `Directory.Build.props` | Estilo de código compartilhado, analisadores no nível mais recente e avisos tratados como erro. |
| `.gitattributes` | Normalização de fim de linha entre o índice e a cópia de trabalho no Windows. |
| `.github/workflows/ci.yml` | Pipeline de integração contínua: formatação, build e testes em `windows-latest`. |

`App.xaml`, `App.xaml.cs`, `AssemblyInfo.cs` e `app.manifest` permanecem na raiz do projeto WPF. O `README.md` e o `AGENTS.md` ficam na raiz do repositório.

Os dois ViewModels utilizam a mesma instância de `NotesRepository` por meio de `INotesRepository` e compartilham os mesmos objetos `Note`. A janela do editor usa o `DeskViewModel` já existente, sem manter cópia própria das notas. O autosave fica centralizado no repositório; cada janela mantém seu próprio estado de interface. O repositório expõe o evento `NoteChanged`, usado pelo Desk para acompanhar alterações de fixação sem duplicar o acompanhamento individual das notas. A geometria do Desk vive em `DeskGeometry`, permitindo testar o posicionamento sem abrir janelas. O `DeskLayoutService` mantém o monitor atual, a largura, a posição vertical e o encaixe, aplicando essa geometria à janela, ao baralho e às cartas do leque. O `DeskDragController` cuida do arraste do baralho, da captura do mouse e da troca de monitor. O `DeskFanAnimator` centraliza a abertura e o recolhimento do leque, as animações escalonadas das cartas, o deslize da carta escolhida, as transições do baralho e do botão **+** e o atraso de recolhimento. O `DeskKeyboardNavigator` concentra os atalhos e a movimentação de foco entre o baralho e as cartas. O `DeskViewModel` também cria a nota do botão **+**, aplicando o limite de notas fixadas e abrindo o editor. O acesso a arquivos e telas é injetado por `INoteStore`, `IDeskPositionStore`, `ISettingsStore` e `IScreenService`. As Configurações vivem numa única instância de `AppSettings`: o `SettingsViewModel` a altera e grava, o `DeskViewModel` expõe dela o `IsAlwaysOnTop` ligado ao `Topmost` do Desk e do editor, e o `NoteFontThemeService` troca as fontes nos recursos do aplicativo. O `NotesRepository` recebe a fila `NotesAutoSaver` e a forma de postar ações na interface em vez de criá-las internamente; a fila recebe cópias das notas, executa a gravação em segundo plano e descarta snapshots intermediários quando já existe um mais recente; ao fechar, a janela principal aguarda a fila terminar antes de encerrar.

A criptografia também é injetada: o Core define `INoteEncryption` e `IKeyProvider`, `AesGcmNoteEncryption` implementa o envelope AES-GCM e o aplicativo WPF fornece a chave por meio de `DpapiKeyProvider`. Assim, os testes usam uma chave fixa e não dependem do DPAPI nem do perfil do Windows. A chave nunca é gravada em texto puro e é zerada da memória após cada operação de criptografia ou descriptografia.

A janela principal combina o `WindowChrome` declarado no XAML, responsável por arraste, redimensionamento e botões da janela, com o `WindowFrameService`, que concentra os ajustes nativos de cantos arredondados e maximização. Os conversores de `Views/Converters` apenas formatam os dados para exibição e não alteram as notas.

## Próximas etapas

- [ ] Exportar as notas e criar um backup protegido por senha que possa ser restaurado em outro computador, já que a chave atual (DPAPI) só abre no mesmo usuário do Windows.
- [ ] Preparar a distribuição pública pela landing page: publicação `self-contained`, instalador com atualização e executável assinado.
- [ ] Avaliar a troca do `notes.json` por SQLite quando surgirem histórico de versões, anexos, busca em grande volume ou sincronização, sem perder a criptografia em repouso.
- [x] Refinar o comportamento da busca durante a edição de notas.
- [x] Adicionar itens de checklist ao texto das notas.
- [x] Melhorar o design do modo Janela.
- [x] Compartilhar as mesmas notas entre os modos **Desk** e Janela.
- [x] Fixar quantas notas quiser no Desk, com oito visíveis no leque de cada vez e o bloco **+N mais** para as demais.
- [x] Permitir arrastar o Desk entre monitores e os lados esquerdo e direito da tela.
- [x] Respeitar a área útil do monitor escolhido e o espaço ocupado pela barra de tarefas.
- [x] Recuperar o Desk no monitor principal quando a tela utilizada for desconectada.
- [x] Adaptar o Desk a monitores com escalas de DPI diferentes.
- [x] Salvar as preferências do Desk, incluindo monitor, posição e notas escolhidas.
- [x] Gravar as notas em segundo plano sem bloquear a interface.
- [x] Versionar o formato de `notes.json` e migrar automaticamente o formato antigo.
- [x] Cifrar as notas em repouso com chave protegida pelo DPAPI.
- [x] Consultar o DPI efetivo de cada monitor e sobreviver a falhas de posicionamento.
- [x] Refinar o visual do leque do Desk.
- [x] Suavizar as animações de abertura e recolhimento.

## Autor

Desenvolvido por **Gabriel Braga** como projeto de aprendizado e portfólio.
