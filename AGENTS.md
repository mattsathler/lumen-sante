# Lumen Santé

Plugin C# para GTA V Enhanced, modo história, via ScriptHookVDotNet Enhanced API v3 e .NET Framework 4.8. A DLL de referência fica em `Dependencies/ScriptHookVDotNet3.dll`; não distribuí-la com o plugin.

- Contratos públicos de personagens: `src/LumenSante/Characters/Contracts` (namespace público `LumenSante` preservado).
- Coordenação da abertura: `src/LumenSante/Startup`.
- APIs do GTA e recursos nativos: `src/LumenSante/Runtime`.
- Estado em disco: `src/LumenSante/Persistence`.
- Testes de regressão sem GTA: `tests/LumenSante.StartupChecks`, referenciando o projeto de produção.

Ao definir milestones, leia `Skills/milestone-creator/SKILL.md`. Ao refiná-las, leia `Skills/refine-milestone/SKILL.md`. Ao implementá-las, leia `Skills/milestone-implementer/SKILL.md` e o documento correspondente em `Docs/milestones`. Ao encerrá-las, siga `Skills/close-milestone/SKILL.md`. Testes ingame só podem ser marcados após confirmação do usuário, incluindo pedido direto de encerramento conforme a skill.

Build: `scripts/Build-Plugin.ps1`. Regressões de startup/persistência: `scripts/Validate-Startup.ps1`. Ambos aceitam `-DotNet` para escolher o executável do SDK. Não inferir resultados de natives no Enhanced a partir do simulador.

O repositório antigo é referência histórica; não usá-lo como base de Character Selection. O escopo de Plugin Start termina na infraestrutura/contrato; o provider real de médicos e o criador próprio em mugshot pertencem a Character Selection. A decisão vigente está em `Docs/decisoes/criador-proprio.md`.
