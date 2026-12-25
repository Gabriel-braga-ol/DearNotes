# Visão geral da arquitetura

Leia no primeiro contato com o código, ou antes de criar um arquivo, um serviço ou uma dependência.
Mostra os três projetos, as camadas e o papel de cada pasta; o detalhe de cada assunto está nos outros documentos desta pasta.
As regras curtas ficam no [AGENTS.md](../../AGENTS.md).

## Projetos

| Projeto | Papel | Referencia |
| --- | --- | --- |
| `DearNotes` | Aplicativo WPF: janelas, ViewModels e serviços que dependem do Windows | `DearNotes.Core` |
| `DearNotes.Core` | Modelos, persistência, criptografia e geometria do Desk, sem janelas | Nenhum |
| `DearNotes.Tests` | Testes com xUnit | `DearNotes.Core` e, para ViewModels e tema, `DearNotes` |

## Camadas MVVM

| Camada | Namespace | Guarda |
| --- | --- | --- |
| Models | `DearNotes.Models` | Dados e regras puras |
| ViewModels | `DearNotes.ViewModels` | Estado e ações, expostas como `ICommand` (`RelayCommand` e `RelayCommand<T>`) |
| Views | `DearNotes.Views` | Layout, bindings e comportamento visual |
| Services | `DearNotes.Services` | Arquivos, criptografia, Win32 e recursos do tema |

- `MainViewModel` cuida da lista, da busca, do filtro e da seleção; `DeskViewModel`, das notas fixadas, do leque e da nota aberta no editor do Desk; `SettingsViewModel`, das Configurações; `BackupViewModel`, da exportação e da restauração; `UpdateViewModel`, do download e da aplicação de versões novas.
- A janela do editor usa o `DeskViewModel` já existente, sem cópia própria das notas. Cada janela mantém só o próprio estado de interface.

## Papel de cada pasta

| Pasta | Conteúdo |
| --- | --- |
| `DearNotes/` (raiz) | Ponto de entrada (`Program.cs`), inicialização (`App.xaml`, `App.xaml.cs`), `AssemblyInfo.cs` e `app.manifest` (`asInvoker` e DPI por monitor, `PerMonitorV2`) |
| `DearNotes/ViewModels/` | ViewModels e comandos |
| `DearNotes/Views/` | Janelas e as classes que conduzem o Desk: layout, arraste, animação e teclado |
| `DearNotes/Views/Controls/` | Controles próprios, como a camada da checklist |
| `DearNotes/Views/Converters/` | Conversores de apresentação |
| `DearNotes/Views/Behaviors/` | Comportamentos visuais anexados aos controles |
| `DearNotes/Services/` | Repositório compartilhado, DPAPI, diálogos, monitores, moldura, fontes, atualização, migração e log |
| `DearNotes/Themes/` | Tokens e estilos compartilhados, carregados em `App.xaml` |
| `DearNotes/Fonts/` e `DearNotes/Assets/` | Fontes, com as licenças, e o ícone, embutidos como `Resource` |
| `DearNotes.Core/Models/` | Nota, documentos persistidos, configurações, paleta, fontes selecionáveis e regras da checklist |
| `DearNotes.Core/Services/` | Stores, criptografia, fila de autosave, caminhos e geometria |
| `docs/` | Logo, demonstração em GIF e estes documentos |

## Inicialização e dependências injetadas

`Program.Main` chama o Velopack antes de tudo, porque o instalador executa o aplicativo com argumentos próprios e espera que ele encerre logo, e só depois inicia o WPF. `App.xaml.cs` é o composition root. Ele garante a instância única, trata as falhas globais, monta a criptografia, o repositório, as configurações e os ViewModels, cria as janelas e encerra os serviços.

- O acesso a arquivos, telas e avisos é injetado por `INoteStore`, `IDeskPositionStore`, `ISettingsStore`, `INotesBackupStore`, `IScreenService`, `IDialogService` (`MessageBoxDialogService` no aplicativo), `IBackupDialogService` (arquivo e senha do backup) e `IAppUpdater` (versões novas). `DialogOwner` escolhe a janela dona dos diálogos.
- A criptografia também: o Core define `INoteEncryption` e `IKeyProvider`, e o aplicativo fornece a chave por `DpapiKeyProvider`. Assim, os testes usam uma chave fixa e não dependem do DPAPI nem do perfil do Windows.
- `NotesRepository` recebe a fila `NotesAutoSaver` e a forma de postar ações na interface, em vez de criá-las.

## Tecnologias

- C# e WPF sobre `net10.0-windows`, com `INotifyPropertyChanged`, `ObservableCollection` e `ICollectionView`.
- `System.Text.Json` para os arquivos; `AesGcm` e DPAPI (`ProtectedData`, incluído no .NET 10 para Windows) para a criptografia.
- `DispatcherTimer` para o atraso do autosave e `Mutex` nomeado para a instância única.
- Win32 por P/Invoke para monitores, DPI, posicionamento e moldura.

A única dependência externa do aplicativo é o **Velopack** (MIT, sem dependências próprias no .NET 10). Instalar, atualizar por diferenças, trocar arquivos em uso e desinstalar com segurança exigiriam muito código próprio, difícil de testar. Nos testes há só o xUnit.

## Ferramentas e qualidade

- `.editorconfig` define o estilo; `Directory.Build.props` liga os analisadores do .NET no nível mais recente e trata avisos como erro.
- `.gitattributes` normaliza o fim de linha entre o índice e a cópia de trabalho no Windows.
- `.github/workflows/ci.yml` roda restauração, formatação, build e testes em `windows-latest` a cada push e pull request.

## Instalador e atualização

- O instalador copia o aplicativo para `%LocalAppData%\GabrielBraga.DearNotes`, sem administrador, e a desinstalação **apaga essa pasta inteira**. Por isso o ID do pacote é diferente de `DearNotes`, a pasta das notas, que nunca é tocada.
- `VelopackAppUpdater` lê o endereço do repositório nos metadados do assembly (`RepositoryUrl`, no `DearNotes.csproj`) e procura versões novas no GitHub Releases, uma vez a cada abertura. O executável avulso não está instalado e, por isso, não acessa a rede.
- `UpdateViewModel` baixa a versão em segundo plano e só então mostra **Reiniciar e atualizar** abaixo da lista de notas. Falhas de rede vão para o log, sem aviso: o aplicativo tenta de novo na próxima abertura.
- A troca dos arquivos acontece em `App.OnExit`, depois de as notas serem salvas: o atualizador espera o processo terminar e só reabre o aplicativo se o usuário clicou no botão. No encerramento do Windows ela é adiada, para não ser interrompida no meio.
- A aplicação automática na abertura, padrão do Velopack, fica desligada em `Program.cs`: abrir o aplicativo pela segunda vez encerraria à força a instância em uso, com risco de perder o que ainda não foi gravado.
- A versão do pacote `Velopack` e a do `vpk`, em `.config/dotnet-tools.json`, devem ser iguais.

## Release

- A versão fica só em `Version`, no `DearNotes.csproj`, e segue o versionamento semântico.
- `Properties/PublishProfiles/win-x64.pubxml` gera o executável avulso, um arquivo único com o .NET incluído, em `artifacts/publish/` (fora do Git). O WPF não aceita trimming, por isso o arquivo tem cerca de 65 MB.
- `win-x64-instalador.pubxml` gera uma pasta com arquivos separados, em `artifacts/instalador/`. Assim a atualização baixa só as diferenças, em geral bem menores que o pacote completo de cerca de 70 MB.
- `.github/workflows/release.yml` roda ao enviar uma tag `v*`: confere se ela corresponde à versão do projeto, roda os testes, publica as duas formas, cria o instalador com o `vpk` e monta um **rascunho** de release com tudo e um `.sha256` para cada download.
- Os arquivos `.nupkg`, `RELEASES` e `releases.win.json` da release são lidos pela atualização: não os apague nem renomeie.

Para lançar uma versão:

1. Altere `Version` em uma branch e mescle na `master`.
2. Na `master` atualizada, crie e envie a tag: `git tag v1.0.0` e `git push origin v1.0.0`.
3. Baixe o instalador e o executável do rascunho, teste os dois, revise o texto e publique a release no GitHub.

## Site

- `site/` é a landing page, sem framework nem build. `.github/workflows/pages.yml` a publica no GitHub Pages quando a pasta muda na `master`.
- As fontes em `site/assets/fonts` são subconjuntos em WOFF2 das de `DearNotes/Fonts`, com as licenças ao lado.
- A versão aparece na chamada final e na dúvida sobre qual arquivo baixar: atualize-a a cada release.
- Os recursos descritos no site devem seguir o README.

## Testes

- Cada arquivo de `DearNotes.Tests` leva o nome da classe ou do recurso que cobre: geometria, stores, criptografia, autosave, regras da checklist, ViewModels, fontes e ícone.
- `FixedKeyProvider` substitui o DPAPI, e `TemporaryDirectory` isola os testes de arquivos.
- `FakeNotesRepository`, `FakeNotesBackupStore`, `FakeBackupDialogService`, `FakeAppUpdater`, `RecordingDialogService` e `RecordingSettingsStore` são os dublês usados nos testes de ViewModel.
