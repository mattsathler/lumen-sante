# Lumen Santé

Recomeço do Lumen Santé para GTA V Enhanced, sem RAGE Plugin Hook. A etapa atual implementa a abertura cinematográfica e o retorno ao personagem.

A organização do planejamento está em [Docs/README.md](Docs/README.md). [Plugin Start](Docs/milestones/concluidas/plugin-start.md) foi encerrada pelo usuário em 13/12/2026; [Character Selection](Docs/milestones/em-andamento/character-selection.md) está em implementação, com criador próprio preparado para validação no jogo.

## Estrutura e build

O código fica dividido em arquivos de `src/LumenSante/`. O build produz uma DLL única; o código-fonte não precisa ser monolítico.

```text
src/LumenSante/
  Characters/Contracts/  Contrato público de personagens
  Startup/              Fluxo e coordenação da abertura
  Persistence/          Estado de sessão em disco
  Runtime/              Integração com GTA e natives
  Properties/           Metadados internos do assembly
  Plugin.cs             Entrada do ScriptHookVDotNet
tests/                  Verificações da DLL de produção
scripts/                Build e validação
Docs/                   Produto, decisões, milestones e auditorias
Skills/                 Instruções de trabalho do projeto
Assets/                 Identidade visual
Dependencies/           API externa de compilação
```

Durante a investigação de Character Selection, **Ctrl+F9** grava um relatório somente de leitura em `scripts/LumenSante/diagnostics/`. Consulte o [estudo de viabilidade](Docs/arquitetura/character-selection-viabilidade.md) para os limites desse diagnóstico.

**F6** abre o gerenciamento de médicos após a abertura do plugin. Sem perfis, o criador abre automaticamente depois da subida e do fade. Use setas para navegar/alterar, Enter para confirmar e Esc para voltar. É possível criar, selecionar, editar e excluir médicos; exclusão e descarte exigem confirmação. A prévia usa a sala mugshot, com câmera aproximada nas opções faciais. O antigo teste Ctrl+F8 foi retirado.

1. Instale o SDK do .NET com suporte a projetos `net48` e o .NET Framework 4.8 Developer Pack.
2. Coloque `ScriptHookVDotNet3.dll` da versão instalada do ScriptHookVDotNet Enhanced em `Dependencies/`.
3. Execute `dotnet build src/LumenSante/LumenSante.csproj -c Release`.
4. Copie `src/LumenSante/bin/Release/net48/LumenSante.dll` para a pasta `scripts` do GTA V Enhanced.

No jogo, instale versões compatíveis do Script Hook V e ScriptHookVDotNet Enhanced. Use a DLL de API e o runtime da mesma distribuição.

O comportamento de inicialização, posição persistida e testes no jogo está descrito na milestone em andamento. A validação da transição exige GTA V Enhanced; a compilação local pode ser feita sem iniciar o jogo.

Build e verificações do coordenador:

```powershell
./scripts/Build-Plugin.ps1
./scripts/Validate-Startup.ps1
```

Se `dotnet` no PATH apontar para outro SDK, os scripts aceitam `-DotNet 'C:\Program Files\dotnet\dotnet.exe'`.

Os perfis ficam em `scripts/LumenSante/characters.json`; seleção e posições ficam em `character-session.json`; carteiras por médico ficam em `doctor-wallets.json`. Faça backup da pasta `LumenSante` com o plugin descarregado. As gravações preservam a versão anterior em `.bak`; uma recuperação mantém o original inválido como `.invalid-<id>`. Se nenhuma cópia for válida, a escrita é bloqueada para preservar os arquivos. Logs: `characters.log` e `startup.log` na mesma pasta.

O build contém o criador e o provider de aparência integrado ao Plugin Start. Cada médico recebe R$ 1.000 numa carteira própria, com saldo mostrado ao lado do minimapa; o telefone vanilla é bloqueado enquanto um médico está ativo. Esses comportamentos precisam de validação ingame. O cabeçalho do pause ainda pode mostrar Michael; a substituição está pendente. Compras e telefone próprios pertencem a etapas posteriores. Consulte a [decisão de carteira e interfaces](Docs/decisoes/carteira-e-interfaces-proprias.md), a [validação do criador](Docs/arquitetura/criador-proprio.md) e a [investigação do pause](Docs/arquitetura/identidade-pause-e-dinheiro.md).
