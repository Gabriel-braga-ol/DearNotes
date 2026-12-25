# AGENTS.md

O **DearNotes** é um aplicativo de notas para Windows em **C# com WPF (.NET 10)**, com salvamento automático e um painel lateral, o **Desk**, onde as notas são fixadas.
As notas são compartilhadas em memória entre as janelas e gravadas em um JSON cifrado em `%LocalAppData%\DearNotes`.
O projeto segue MVVM, tem o Velopack (instalador e atualização) como única dependência externa do aplicativo e é mantido como aprendizado e portfólio.

## Antes de cada tarefa

1. Leia este arquivo (regras e limites) e o `README.md`, para a visão geral.
2. Leia o arquivo de `docs/arquitetura/` do assunto da tarefa (veja [Documentação detalhada](#documentação-detalhada)).
3. Consulte o código e os commits recentes (`git log`) para confirmar como a funcionalidade funciona hoje.
4. Se a documentação divergir do código, o código é a fonte da verdade: **corrija a documentação na mesma alteração**.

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
| Publicar o executável | `dotnet publish .\DearNotes\DearNotes.csproj -p:PublishProfile=win-x64` |
| Publicar os arquivos do instalador | `dotnet publish .\DearNotes\DearNotes.csproj -p:PublishProfile=win-x64-instalador` |
| Limpar artefatos | `dotnet clean .\DearNotes.slnx` |
| Restaurar dependências | `dotnet restore .\DearNotes.slnx` |

A solução tem três projetos: `DearNotes` (WPF), `DearNotes.Core` (modelos, persistência e geometria) e `DearNotes.Tests` (xUnit). Antes de considerar uma alteração concluída, o build deve terminar com **0 erros e 0 avisos** e os testes devem passar.

## Estrutura do repositório

- `DearNotes/`: aplicativo WPF, com ponto de entrada em `Program.cs` e inicialização em `App.xaml.cs`, `ViewModels/`, `Views/` (janelas, controles, conversores e behaviors), `Services/`, `Themes/`, `Fonts/` e `Assets/`.
- `DearNotes.Core/`: `Models/` e `Services/` com modelos, persistência, criptografia e geometria, sem WPF.
- `DearNotes.Tests/`: testes xUnit do Core, dos ViewModels e dos recursos do tema.
- `docs/`: logo, demonstração em GIF e, em `arquitetura/`, os detalhes de implementação.
- `site/`: landing page em HTML, CSS e JavaScript puros, sem build e com caminhos relativos.
- `.github/`: CI com formatação, build e testes, o workflow de release e a publicação do site. `.opencode/`: skills locais para agentes.

O papel de cada pasta está em [visao-geral.md](docs/arquitetura/visao-geral.md).

## Documentação detalhada

| Arquivo | Leia antes de mexer em |
| --- | --- |
| [visao-geral.md](docs/arquitetura/visao-geral.md) | Projetos, camadas, pastas, inicialização, dependências, ferramentas, instalador, atualização e release |
| [tipografia-e-tema.md](docs/arquitetura/tipografia-e-tema.md) | Fontes, tamanhos, cores, ícones, botões circulares e seletor de cor |
| [desk.md](docs/arquitetura/desk.md) | Baralho, leque, editor do Desk, moldura das janelas, Win32, monitores e DPI |
| [editor-e-checklist.md](docs/arquitetura/editor-e-checklist.md) | Lista e editor da janela principal, checklist, esmaecimento, busca e conversores |
| [persistencia.md](docs/arquitetura/persistencia.md) | Repositório, autosave, criptografia, formatos, backup, configurações, falhas e log |

## Regras de arquitetura

### Camadas

- **MVVM:** Models guardam dados; ViewModels, estado e ações; Views, só layout e comportamento visual; Services, IO, Win32 e infraestrutura.
- **Dependências para dentro:** ViewModels não conhecem janelas; Views não acessam arquivos nem APIs do Windows. Lógica de uma View pertence ao ViewModel ou a um Service.
- **Núcleo independente:** `DearNotes.Core` nunca referencia o projeto WPF, para ser testado sem janelas; o aplicativo e os testes é que referenciam o Core.
- **Ações e avisos:** botões usam `ICommand`, e mensagens passam por `IDialogService`, nunca `MessageBox`. Toda exclusão pede confirmação no ViewModel, inclusive por atalho.
- **Testes:** comportamento novo no Core exige teste. Testes de IO usam `TemporaryDirectory` e nunca tocam em `%LocalAppData%`.
- **Evolução:** dependência externa nova exige justificativa em `visao-geral.md`; hoje só há o Velopack, no aplicativo, e o xUnit, nos testes (fontes embutidas, DPAPI e AES-GCM não contam). Extraia interfaces quando um teste precisar, sem camadas cerimoniais.
- **Funcionalidade nova:** use as pastas e os namespaces existentes (`DearNotes.Models`, `.ViewModels`, `.Views`, `.Services`).

### Dados e segurança

- **Fonte única:** `NotesRepository` é a única coleção de notas e o único ponto de autosave; ViewModels dependem de `INotesRepository`.
- **`Note` por referência:** não clone notas para editar; as janelas compartilham os mesmos objetos.
- **Autosave:** grave em segundo plano, a partir de um snapshot imutável, nunca na thread da interface.
- **Persistência isolada:** só `Services` lê ou grava arquivos, com caminhos de `AppPaths`.
- **Criptografia:** nunca grave notas em texto puro, nem ignore a validação de integridade para "recuperar" um arquivo. Sem `notes.key`, só um backup com senha recupera as notas.
- **Falhas:** nunca ignore uma falha de IO. Se a chave ou a integridade falhar na abertura, encerre **sem sobrescrever** `notes.json`; se a gravação falhar, avise e preserve os dados em memória.
- **Log:** nunca registre título, conteúdo de notas, chaves ou nonces.
- **Formatos:** mudar o envelope ou o documento exige nova versão, migração, teste com o formato anterior e `persistencia.md` atualizado. Mudar nome ou pasta exige migração que preserve os originais.
- **Configurações:** `AppSettings` é uma instância compartilhada, lida e gravada só por `SettingsStore`; valor inválido volta ao padrão.
- **ID do instalador:** o `PACKAGE_ID` de `release.yml` nunca pode ser `DearNotes`, pois a desinstalação apaga a pasta `%LocalAppData%\<ID>` inteira, nem mudar, pois quem já instalou deixaria de receber atualizações.
- **Atualização:** só é aplicada depois que o aplicativo fecha com as notas salvas, nunca na abertura nem com ele em uso.
- **Instância única:** não contorne o `Mutex`; não pode haver duas instâncias sobre o mesmo armazenamento.

### Interface

- **Tema e tipografia:** cores, fontes e tamanhos são tokens de `Themes/Theme.xaml`, sem literais nas Views. Use `DynamicResource` só nos tokens que mudam com as Configurações.
- **Fontes:** as opções ficam só em `NoteFonts`; embuta arquivos estáticos, com licença que permita redistribuição.
- **Ícones e botões:** use `AppIcon`, `TitleBarIconStyle` e `CircleIconButtonStyle`; ícones de ação são fonte ou `Path`, nunca imagem.
- **Cor da nota:** só cores de `NotePalette`, trocadas por comando; ligação em duas vias pode gravar `null`.
- **Checklist:** o editor continua um `TextBox`, com as regras de texto em `ChecklistText`; os marcadores do editor nunca vão para o arquivo.
- **Busca:** a nota em edição não some da lista; não use `Refresh` para uma única nota, pois perde a rolagem.
- **Conversores e behaviors:** só apresentação, sem regra de negócio nem acesso a arquivos.

### Desk e janelas

- **Responsabilidades:** layout, arraste, animação e teclado têm classes próprias; o code-behind só encaminha eventos.
- **Geometria:** cálculos de posição ficam em `DeskGeometry` e as regras de rolagem em `DeskNoteWindow`, sem cópias nas Views.
- **Acessibilidade:** baralho e cartas do leque funcionam pelo teclado, com foco visível e `AutomationProperties`.
- **Topmost:** segue `DeskViewModel.IsAlwaysOnTop` por binding; não o defina no code-behind.
- **Win32:** chamadas nativas só em `DeskScreenService` e `WindowFrameService`, com retorno verificado; falhas esperadas não derrubam o aplicativo.
- **DPI:** calcule com a DPI do monitor de destino, não com a atual da janela.

## Convenções de código

- Siga **SOLID** e **Clean Code** no estilo existente: C# moderno, `Nullable` habilitado, tipos explícitos quando ajudam a leitura.
- **Cada método faz uma única coisa:** se a descrição precisa de "e", divida.
- **Comentários explicam o porquê** de uma decisão não óbvia; nunca repetem o código.
- **Nomes dizem o que armazenam**, sem abreviações confusas nem o tipo no nome.
- `PascalCase` para tipos, propriedades, métodos e eventos; `camelCase` para parâmetros, locais e campos, sem prefixo `_`; sufixo `Async` em métodos assíncronos.
- Identificadores em **inglês**; textos de interface e mensagens ao usuário em **português**.
- Uma classe por arquivo, com o mesmo nome. Sem `using` não utilizado nem código comentado.
- Evite números mágicos: nomeie constantes ou use configuração.
- **Estilo verificado por ferramenta:** `.editorconfig` e `Directory.Build.props` tratam avisos como erro. Testes usam `Metodo_Cenario_Resultado`; por isso `CA1707` está desativado só em `DearNotes.Tests/.editorconfig`.

## Documentação

Atualize a documentação no **mesmo commit** da alteração. Cada informação fica em um só lugar; os outros apontam com link:

- `README.md`: o que interessa a quem usa ou visita o projeto (funcionalidades, atalhos, requisitos, execução e arquivos de dados).
- `docs/arquitetura/`: comportamento detalhado, responsabilidades, formatos e motivos.
- Este arquivo: só regras, comandos e a estrutura geral.

## O que não fazer

- **Calar o compilador:** sem `#pragma warning disable`, `[SuppressMessage]` sem justificativa real, `dynamic`, `object` para evitar o tipo correto ou `!` sem garantia documentada.
- **Código morto ou placeholders:** sem `// TODO: implementar aqui`, `throw new NotImplementedException()` ou métodos vazios simulando comportamento.
- **Engolir exceções:** sem `catch` vazio ou de `Exception` sem log ou tratamento. Prefira exceções específicas com `when`; para falha esperada, retorne um resultado explícito.
- **Valores fixos sensíveis ou de ambiente:** sem URLs, portas, credenciais, chaves ou caminhos absolutos no código. Chaves fixas só em `FixedKeyProvider`, nos testes.
- **Enfraquecer a criptografia:** não remova a autenticação AES-GCM, não reutilize nonces, não grave a chave em texto puro e não trate falha de descriptografia como arquivo vazio.
- **Versionar dados do usuário:** nada de `%LocalAppData%\DearNotes` entra no repositório.

## Git

- **Não commite direto na `master`:** confira com `git branch --show-current` e crie uma branch de feature ou fix.
- **Antes de commitar:** rode `dotnet format` e confirme que `dotnet format --verify-no-changes` passa; a CI repete formatação, build e testes.
- **Não faça `git push` sem confirmação:** o desenvolvedor revisa o `git diff` e autoriza o envio.
- **Mensagens de commit:** siga a skill local `conventional-commit-review`.
