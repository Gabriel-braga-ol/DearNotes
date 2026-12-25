<img src="docs/logo.png" width="96" alt="Logo do DearNotes">

# DearNotes

Aplicativo de notas para Windows, feito em **C# com WPF (.NET 10)**, com salvamento automático, notas cifradas no disco e um painel lateral para manter as mais importantes sempre à mão.

**[Conheça o DearNotes no site](https://gabriel-braga-ol.github.io/DearNotes/)**

## Demonstração

<img src="docs/screenshots/desk.gif" width="800" alt="Demonstração do DearNotes: a janela principal com a lista de notas e o Desk abrindo as notas fixadas na lateral da tela">

## Funcionalidades

- Notas com título e texto, salvas automaticamente enquanto você digita.
- Notas cifradas no seu computador, sem conta e sem nuvem.
- Busca por título ou conteúdo, atualizada durante a edição.
- Checklists dentro do texto, com atalhos e caixas clicáveis.
- Cor em cada nota, escolhida em uma paleta.
- **Desk:** painel na lateral da tela com as notas fixadas, sem limite de quantidade.
- Filtro para ver todas as notas ou só as que estão no Desk.
- Edição de uma nota do Desk em janela própria, ao mesmo tempo que outra na janela principal.
- Desk em qualquer monitor e em qualquer lado da tela, com a posição lembrada ao reabrir.
- Opção de manter o Desk por cima dos outros aplicativos.
- Escolha das fontes dos títulos e do texto, aplicada na hora.
- Uso do Desk pelo teclado, com foco visível e descrições para leitores de tela.
- Backup protegido por senha, que pode ser restaurado em outro computador.
- Confirmação antes de excluir e aviso quando não é possível salvar.

## Baixar

Para Windows de 64 bits (x64), sem precisar instalar o .NET, na [página de releases](https://github.com/Gabriel-braga-ol/DearNotes/releases/latest):

| Opção | Arquivo | Atualização |
| --- | --- | --- |
| Instalador (a partir da versão seguinte à 1.0.0) | `GabrielBraga.DearNotes-win-Setup.exe` | Automática |
| Executável avulso | `DearNotes-<versão>-win-x64.exe` | Feche o aplicativo e troque o arquivo |

O instalador não pede administrador e cria atalhos no Menu Iniciar e na área de trabalho. Ao abrir, o aplicativo instalado consulta o GitHub e baixa a versão nova, se houver; nenhuma nota é enviada. Ela é instalada quando você fecha o aplicativo ou clica em **Reiniciar e atualizar**. O executável avulso não acessa a internet.

As duas opções usam as mesmas notas, que ficam em outra pasta: atualizar ou desinstalar não as apaga.

Os arquivos ainda não são assinados, então o Windows pode mostrar um aviso do SmartScreen. Para conferir o executável avulso antes de abrir, compare o resultado de `Get-FileHash` com o `.sha256` da mesma release.

## Executar pelo código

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

### Testes

```powershell
dotnet test ".\DearNotes.slnx"
```

Os demais comandos, como a verificação de formatação, estão no [AGENTS.md](AGENTS.md#comandos).

## Como usar

Clique em **+** para criar uma nota e escreva no painel à direita. No topo do editor ficam **Fixar no Desk** e **Excluir**; no rodapé, as cores. A engrenagem, ao lado do **+**, abre as Configurações.

| Onde | Atalho | Ação |
| --- | --- | --- |
| Janela principal | **Ctrl+S** | Salva na hora, sem esperar o salvamento automático |
| Lista de notas | **Delete** | Exclui a nota selecionada, com confirmação |
| Texto da nota | `[] ` no início da linha | Cria um item de checklist |
| Texto da nota | **Ctrl+Shift+C** | Transforma as linhas selecionadas em itens, ou de volta em texto |
| Texto da nota | **Ctrl+Enter** ou clique na caixa | Marca ou desmarca o item |
| Texto da nota | **Enter** em um item vazio | Encerra a checklist |
| Desk | **Enter** ou **Espaço** | Abre e recolhe o leque; em uma carta, abre a nota |
| Desk | **Tab** ou setas | Percorre as cartas |
| Desk | Roda do mouse | Rola o leque |
| Desk | Arrastar com o botão direito | Muda a altura, o lado ou o monitor |
| Desk, editor do Desk e Configurações | **Escape** | Recolhe o leque ou fecha a janela |

### Modo Desk

Recolhido, o Desk é uma faixa fina na borda da tela, com uma pílula na cor de cada nota fixada. Aproxime o ponteiro para abrir o leque, passe sobre uma aba para ver a nota e clique nela para editar. O **+** cria uma nota já fixada; com mais de oito notas, o bloco **+N mais** mostra as próximas. Os detalhes estão em [Desk, janelas e monitores](docs/arquitetura/desk.md).

### Backup

Em **Configurações > Backup**, **Exportar** grava todas as notas em um arquivo `.dearnotes`, protegido por uma senha de pelo menos 8 caracteres. **Restaurar** mescla o arquivo às notas atuais:

- Notas que não estão no computador são adicionadas, inclusive as que você excluiu depois do backup.
- Se a mesma nota existe nos dois lugares, fica a versão alterada por último.
- Nenhuma nota do computador é apagada.

Guarde a senha: sem ela, o backup não pode ser aberto.

## Onde ficam os dados

Tudo fica no seu computador, em `%LocalAppData%\DearNotes`:

| Arquivo | O que guarda |
| --- | --- |
| `notes.json` | As notas, cifradas, e quais estão fixadas no Desk |
| `notes.key` | A chave que abre as notas, protegida pela sua conta do Windows |
| `desk_position.json` | Monitor, lado e altura do Desk |
| `settings.json` | As escolhas da janela de Configurações |
| `notes-invalid-<id>.json` | Cópia de um arquivo de notas que não pôde ser lido |
| `logs\app.log` | Registro de falhas, sem título nem conteúdo das notas |

> [!IMPORTANT]
> Para guardar uma cópia ou trocar de computador, use o [backup](#backup). Se copiar os arquivos à mão, leve `notes.json` e `notes.key` **juntos**: sem a chave, as notas não podem ser recuperadas. A chave só abre na mesma conta do Windows; recriar o perfil ou reinstalar o sistema também pode invalidá-la.

## Destaques técnicos

- **MVVM em três projetos:** interface WPF, núcleo sem dependência de janelas e testes, com um único pacote externo no aplicativo, o do instalador. [Visão geral](docs/arquitetura/visao-geral.md)
- **Criptografia em repouso:** AES-GCM de 256 bits, com a chave protegida pelo DPAPI e detecção de arquivos adulterados. [Persistência](docs/arquitetura/persistencia.md)
- **Autosave em segundo plano:** gravação a partir de cópias imutáveis, sem travar a interface, com novas tentativas em caso de falha. [Persistência](docs/arquitetura/persistencia.md#autosave-em-segundo-plano)
- **Geometria testável:** o posicionamento do Desk em vários monitores e escalas de DPI é cálculo puro, testado sem abrir janelas. [Desk](docs/arquitetura/desk.md#geometria)
- **Checklist sobre um campo de texto comum:** as caixas são desenhadas sobre o `TextBox`, e o conteúdo é gravado em markdown. [Editor](docs/arquitetura/editor-e-checklist.md)
- **CI no Windows:** formatação, build com avisos tratados como erro e testes a cada push e pull request. [Ferramentas](docs/arquitetura/visao-geral.md#ferramentas-e-qualidade)

## Próximas etapas

- [ ] Assinar o executável.
- [ ] Avaliar a troca do `notes.json` por SQLite quando surgirem histórico de versões, anexos, busca em grande volume ou sincronização, sem perder a criptografia.

## Licença

O código está sob a [licença MIT](LICENSE). As fontes embutidas seguem a SIL Open Font License 1.1, com o texto de cada uma em [`DearNotes/Fonts`](DearNotes/Fonts).

## Autor

Desenvolvido por **Gabriel Braga** como projeto de aprendizado em C#/.NET e portfólio.
