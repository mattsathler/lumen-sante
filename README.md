# Lumen Santé

Recomeço do Lumen Santé para GTA V Enhanced, sem RAGE Plugin Hook. A etapa atual implementa a abertura cinematográfica e o retorno ao personagem.

A organização do planejamento está em [Docs/README.md](Docs/README.md). [Plugin Start](Docs/milestones/concluidas/plugin-start.md) está em implementação; Character Selection será a próxima milestone.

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

O build atual ainda não contém Character Selection nem o criador original em mugshot. Ao carregar sem esse serviço, faz a subida, o fade e recupera a tela com um aviso. O diagnóstico vai para `LumenSante/startup.log` ao lado da DLL. A [arquitetura de entrada](Docs/arquitetura/plugin-start.md) explica o contrato e a recuperação dos dados. Esse artefato permite testar o escopo revisado de Plugin Start: subida, recuperação e sequência única. A restauração de médicos, o zoom in integrado e a criação em mugshot serão validados em Character Selection.
