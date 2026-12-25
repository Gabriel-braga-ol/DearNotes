# Persistência, criptografia e configurações

Leia antes de mexer em gravação, leitura, criptografia, backup, formato dos arquivos, configurações, log ou encerramento.
Um erro aqui pode tornar as notas do usuário irrecuperáveis: confira também os testes dos stores e da criptografia.
As regras curtas ficam no [AGENTS.md](../../AGENTS.md); aqui estão os detalhes e os motivos.

## Arquivos de dados

A lista de arquivos e o cuidado com backups estão no [README](../../README.md#onde-ficam-os-dados). Nunca versione esses arquivos nem os trate como código.

### `notes.json`

Envelope JSON com o documento de notas cifrado:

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

Depois de decifrado, o conteúdo é o documento versionado:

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

`Content` é texto simples; os itens de checklist ficam nele em markdown, sem mudar o formato do arquivo.

### `desk_position.json`

- Guarda o identificador do monitor, o lado e a posição vertical, proporcional à área disponível.
- Sem o monitor salvo, ou em um arquivo antigo sem o identificador, o Desk usa o monitor principal. Arquivo ausente ou inválido resulta na posição padrão: lado direito, centralizado, no monitor principal.

### `settings.json`

```json
{
  "DeskAlwaysOnTop": false,
  "TitleFont": "Inter",
  "BodyFont": "Excalifont"
}
```

## Repositório: fonte única de verdade

- `NotesRepository` é a coleção compartilhada e o único ponto de autosave.
- Os ViewModels dependem de `INotesRepository`, não da implementação.
- `NotesAutoSaver` apenas executa as gravações em segundo plano; não crie timers de salvamento nem cópias da lista em ViewModels ou Views.

## `Note` é compartilhada por referência

- Os objetos são os mesmos entre MainWindow e Desk.
- Não clone notas para editar; alterações disparam `PropertyChanged` e o autosave.

## Autosave em segundo plano

- A gravação começa **1 segundo após a última alteração**. Se falhar, há novas tentativas em intervalos crescentes, até 30 s.
- `NoteStorage` escreve em `notes.json.tmp` e depois substitui o arquivo principal.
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
- A chave de 256 bits é aleatória, fica em `notes.key`, protegida no escopo do usuário atual, e é zerada da memória após cada operação.
- Cada gravação usa um nonce aleatório; a tag de autenticação detecta alterações no arquivo.

## Envelope versionado

- Mudanças no envelope exigem incremento de `ProtectedNotesFile.CurrentFormatVersion`, migração dos arquivos existentes (incluindo os cifrados), testes com o formato anterior e atualização deste documento.
- O `SchemaVersion` interno continua versionando o documento de notas.

## Compatibilidade de dados

- `FormatVersion` (envelope) e `SchemaVersion` (documento) estão na versão **1**. Mudanças no documento seguem as mesmas exigências do envelope.
- Os formatos legados — lista simples de notas e documento versionado em texto puro — continuam sendo lidos e são cifrados no próximo salvamento. Na lista simples, cada nota recebe um identificador e a data atual como criação e atualização.
- Uma cor ausente ou fora do formato `#RRGGBB` não invalida o arquivo: `NoteStorage` substitui só essa cor por `NotePalette.DefaultColor`, gravada no próximo salvamento.
- Versões futuras são tratadas como dados inválidos, com cópia de segurança preservada; são mantidas no máximo **5** cópias `notes-invalid-<id>.json`, e as mais antigas são removidas.
- A cópia inválida preserva os bytes originais (cifrados ou em texto puro), e o aplicativo informa onde ela ficou.
- Mudanças de nome ou de pasta de armazenamento exigem migração automática e preservação dos arquivos antigos.

### Migração do SideNotes

- Na primeira execução como DearNotes, `StorageMigration` copia `notes.json` e `desk_position.json` de `%LocalAppData%\SideNotes`, se existirem.
- Os arquivos antigos ficam como cópia de segurança, e uma marca interna evita repetir a cópia.
- Se a migração falhar, o aplicativo encerra sem prosseguir.

## Backup protegido por senha

`NotesBackupStore` (Core) grava e lê o arquivo `.dearnotes`, no local escolhido pelo usuário:

```json
{
  "Protection": "password-aes-gcm",
  "FormatVersion": 1,
  "KeyDerivation": "pbkdf2-sha256",
  "Iterations": 600000,
  "Salt": "…",
  "KeyId": "A1B2C3D4E5F60708",
  "Nonce": "…",
  "Tag": "…",
  "Ciphertext": "…"
}
```

- O conteúdo cifrado é o mesmo documento versionado de `notes.json`; `NotesDocumentSerializer` serve aos dois, com as mesmas validações.
- A chave vem da senha, por `PasswordKeyProvider` (PBKDF2 com SHA-256 e salt aleatório a cada exportação), e não do DPAPI, para que o arquivo abra em outro computador. `notes.key` nunca entra no backup.
- `Iterations` fica no arquivo para que o padrão possa aumentar sem invalidar backups antigos; a leitura recusa valores acima de 10 milhões, que prenderiam o aplicativo.
- Senha incorreta e arquivo alterado são indistinguíveis e geram `CryptographicException`; formato desconhecido ou incompleto gera `InvalidDataException`.
- Mudar o envelope exige nova `BackupFile.CurrentFormatVersion`, leitura da versão anterior e teste. Uma nova versão do documento também precisa continuar lendo backups antigos.
- A gravação usa um `.tmp` trocado pelo arquivo final, para preservar um backup anterior se houver falha.

### Restauração por mesclagem

- `NotesMergePlan` compara pelo `Id`: notas ausentes são adicionadas e, nas repetidas, vale a de `UpdatedAt` mais recente; em caso de empate, fica a atual. Nenhuma nota é removida.
- Não há registro de exclusões: uma nota excluída depois do backup volta ao restaurá-lo.
- A atualização usa `Note.RestoreFrom` no objeto existente, que é compartilhado entre as janelas, e mantém a data do backup em vez de marcar uma nova alteração.
- `NotesRepository.MergeNotes` recalcula o plano ao aplicar, pois o Desk pode editar uma nota enquanto a confirmação está aberta.

### Fluxo

- `BackupViewModel` conduz as duas ações, com caminho e senha pedidos por `IBackupDialogService`. A derivação da chave e o acesso ao arquivo rodam fora da thread da interface, a partir de cópias das notas.
- A exportação só aceita a extensão `.dearnotes`, para que não seja possível sobrescrever `notes.json`.
- A senha não é gravada nem registrada no log. `BackupPasswordWindow` a lê no code-behind porque o `PasswordBox` não permite binding.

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
- O arquivo é rotacionado ao atingir cerca de 1 MB.

## Instância única

- O aplicativo usa um `Mutex` nomeado; uma segunda abertura só avisa que ele já está em execução.
- Não contorne essa proteção nem abra duas instâncias sobre o mesmo armazenamento.

## Testes

- Testes de IO usam `TemporaryDirectory` e nunca tocam em `%LocalAppData%`.
