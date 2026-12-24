# Persistência, criptografia e configurações

Leia antes de mexer em gravação, leitura, criptografia, formato dos arquivos, configurações, log ou encerramento.
Um erro aqui pode tornar as notas do usuário irrecuperáveis: confira também os testes dos stores e da criptografia.
As regras curtas ficam no [AGENTS.md](../../AGENTS.md); aqui estão os detalhes e os motivos.

## Arquivos de dados

Nunca versione esses arquivos nem os trate como código:

- `%LocalAppData%\DearNotes\notes.json` — envelope JSON com o documento de notas cifrado (AES-GCM), identificadores, datas e estado de fixação no Desk.
- `%LocalAppData%\DearNotes\notes.key` — chave de 256 bits protegida pelo DPAPI no escopo do usuário atual. Sem ela, `notes.json` não pode ser recuperado.
- `%LocalAppData%\DearNotes\desk_position.json` — monitor, lado e posição do Desk.
- `%LocalAppData%\DearNotes\settings.json` — Configurações em texto puro (`DeskAlwaysOnTop`, `TitleFont`, `BodyFont`), sem dados das notas.
- `%LocalAppData%\DearNotes\notes-invalid-<id>.json` — cópia preservada quando o arquivo principal é inválido, mantendo no máximo as **5** mais recentes.
- `%LocalAppData%\SideNotes\...` — instalação anterior; origem da migração automática, mantida como cópia de segurança.

## Limites

- O leque do Desk mostra no máximo **8 notas** de cada vez (não há limite de notas fixadas), **5 cópias inválidas** preservadas e autosave **1 segundo após a última alteração**.
- A gravação ocorre em segundo plano, com apenas o snapshot mais recente pendente, e novas tentativas em intervalos crescentes (até 30 s) quando falha.

## Repositório: fonte única de verdade

- `NotesRepository` é a coleção compartilhada e o único ponto de autosave.
- Os ViewModels dependem de `INotesRepository`, não da implementação.
- `NotesAutoSaver` apenas executa as gravações em segundo plano; não crie timers de salvamento nem cópias da lista em ViewModels ou Views.

## `Note` é compartilhada por referência

- Os objetos são os mesmos entre MainWindow e Desk.
- Não clone notas para editar; alterações disparam `PropertyChanged` e o autosave.

## Autosave em segundo plano

- A serialização e a escrita recebem um snapshot imutável das notas e nunca rodam na thread da interface.
- Uma única gravação pode estar em andamento; snapshots pendentes são substituídos pelo mais recente.
- Uma falha inesperada libera a fila e é comunicada como falha de gravação, para que o encerramento nunca fique esperando.
- Não grave notas diretamente na thread de UI.

## Persistência isolada

- Somente `Services` grava ou lê arquivos.
- Caminhos vêm de `AppPaths`; nunca hardcode caminhos de dados no código.

## Criptografia em repouso

- `notes.json` é sempre gravado como envelope cifrado por `AesGcmNoteEncryption`, com chave fornecida por `IKeyProvider` e protegida pelo DPAPI.
- Não grave notas em texto puro no disco, não registre chaves, nonces ou conteúdo em log e não desative a validação da tag para "recuperar" um arquivo.
- A chave (`notes.key`) deve ser copiada junto de qualquer backup manual; sem ela, as notas cifradas são irrecuperáveis.

## Envelope versionado

- Mudanças no envelope exigem incremento de `ProtectedNotesFile.CurrentFormatVersion`, migração dos arquivos existentes (incluindo os cifrados), testes com o formato anterior e atualização do README.
- O `SchemaVersion` interno continua versionando o documento de notas.

## Compatibilidade de dados

- `notes.json` é um envelope cifrado com `Protection` e `FormatVersion` (atualmente **1**).
- O documento decifrado usa `SchemaVersion` (atualmente **1**) e contém a lista de notas.
- Mudanças de formato exigem incremento da versão, migração dos dados existentes, testes com o formato anterior e atualização do README.
- Os formatos legados — lista simples de notas e documento versionado em texto puro — continuam sendo lidos e são cifrados no próximo salvamento.
- Uma cor ausente ou fora do formato `#RRGGBB` não invalida o arquivo: `NoteStorage` substitui só essa cor por `NotePalette.DefaultColor`.
- Versões futuras são tratadas como dados inválidos, com cópia de segurança preservada; são mantidas no máximo **5** cópias `notes-invalid-*`.
- Mudanças de nome ou de pasta de armazenamento exigem migração automática e preservação dos arquivos antigos.

## Configurações

- `AppSettings` (Core) é uma única instância compartilhada por referência, como `Note`: o `SettingsViewModel` a altera e chama `ISettingsStore.Save` a cada mudança (sem botão de salvar), o `DeskViewModel` expõe `IsAlwaysOnTop` e o `NoteFontThemeService` aplica as fontes, ambos por `PropertyChanged`.
- Não crie cópias das configurações nem leia `settings.json` fora de `SettingsStore`.
- O arquivo fica em `AppPaths.SettingsFilePath`, em texto puro (não contém dados das notas), e é gravado por um `.tmp` trocado pelo principal.
- Arquivo ausente, JSON inválido ou fonte fora de `NoteFonts` resultam nos padrões (`DeskAlwaysOnTop = false`, `TitleFont = "Inter"`, `BodyFont = "Excalifont"`; só o campo inválido volta ao padrão) e são registrados pelo log recebido no construtor (`AppLogger.LogWarning` no aplicativo), sem exceção; falhas de gravação também.
- O composition root lê as configurações e aplica as fontes antes de criar a primeira janela.

### Janela de Configurações

- A janela de Configurações (`Views/SettingsWindow`) é modal, aberta pela `MainWindow` com `Owner` definido quando o `MainViewModel` dispara `SettingsRequested` (a partir de `OpenSettingsCommand`), no mesmo padrão de `NoteCreated`; arraste, **✕** e **Escape** são comportamento visual da View.
- Os seletores usam `SelectedItem` em duas vias, e o ViewModel ignora `null` e opções fora da lista certa.

## Falhas explícitas

- Erros de leitura/gravação de notas devem ser informados ao usuário e preservar os dados em memória; falhas de posição do Desk usam o padrão e são registradas em log de depuração; falhas de `settings.json` usam os padrões e são registradas em `app.log`, sem aviso ao usuário.
- Nunca ignore uma falha de IO silenciosamente.
- Falhas de criptografia ou de integridade na abertura (chave ausente, chave incorreta ou envelope adulterado) devem encerrar o aplicativo **sem sobrescrever** `notes.json`.
- Falhas de gravação, inclusive de criptografia, geram um único aviso e novas tentativas com atraso crescente, sem substituir o arquivo válido; ao fechar, aguarde a fila terminar e ofereça a opção de fechar mesmo assim se a gravação falhar.

## Log sem dados sensíveis

- Falhas inesperadas são registradas em `%LocalAppData%\DearNotes\logs\app.log`; nunca registre título ou conteúdo de notas no log.

## Instância única

- O aplicativo usa um `Mutex` nomeado.
- Não contorne essa proteção nem abra duas instâncias sobre o mesmo armazenamento.

## Testes

- Comportamento novo em `DeskGeometry`, nos stores ou em regras do Core exige teste em `DearNotes.Tests`.
- Testes de IO usam `TemporaryDirectory` e nunca tocam em `%LocalAppData%`.
