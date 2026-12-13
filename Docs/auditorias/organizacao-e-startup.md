# Auditoria de organização e inicialização

Escopo: implementação atual de Plugin Start, persistência de retorno, scripts de build, testes, organização e referências da documentação. As alterações de escopo já aprovadas para Character Selection foram preservadas.

## Organização aplicada

- `Characters/Contracts`: tipos públicos, separados por responsabilidade. Namespace público `LumenSante` preservado para manter o contrato já documentado.
- `Startup`: orquestração e interface de acesso ao mundo, sem chamadas de GTA no coordenador.
- `Persistence`: leitura, validação, gravação e recuperação de sessão.
- `Runtime`: implementação de `IStartupWorld` usando natives do GTA.
- `tests/LumenSante.StartupChecks`: projeto com referência à DLL de produção, separado em casos de persistência, fluxo, regressões da auditoria e simuladores.
- `scripts`: comandos reproduzíveis de build e testes. A pasta antiga `tools/StartupChecks` continha apenas artefatos gerados após a migração e foi removida após conferência do caminho e conteúdo.
- `AGENTS.md`: mapa do código e instruções para localizar as skills e verificações aplicáveis.

## Bugs corrigidos

| Impacto | Achado | Correção e evidência |
|---|---|---|
| Alto | Principal com versão futura era recuperado de backup antigo, substituindo dados incompatíveis | Bloquear downgrade e escritas. O teste reproduziu a falha antes da correção e passou depois. |
| Alto | `{}` era aceito como sessão vazia por causa dos valores padrão do desserializador | Exigir esquema explícito; preservar arquivos inválidos e usar backup válido quando houver. Regressão aprovada. |
| Alto | Posição com campos ausentes ganhava zeros do desserializador | Exigir X, Y, Z e Heading numéricos antes de aceitar o registro. Regressão aprovada. |
| Alto | Rollback após troca externa de ped ou início de missão/cutscene teleportava o personagem controlado por outro fluxo | Rollback somente para o mesmo ped e fora de estado externo incompatível. Dois cenários de regressão aprovados. |
| Alto | Erro numa native de limpeza podia pular outros peds e esquecer recursos ainda adquiridos | Liberar recursos independentemente, reter os que falharam e repetir a limpeza com limite. Simulador confirma recuperação transitória e limite para falha persistente; chamadas reais exigem GTA. |
| Médio | Seleção/posição eram confirmadas em disco antes de terminar a limpeza da chegada | Confirmar somente depois da limpeza bem-sucedida. Falha injetada não grava a posição nova. |
| Médio | Exceção em CloseCreation apagava o marcador de editor aberto antes de liberá-lo | Manter o marcador até fechar com sucesso e repetir a liberação sem impedir limpeza nativa. Regressão aprovada. |
| Médio | Tempo detectado em pause consumia prazo de subida/descida | Suspender avanço dos prazos durante ticks pausados. Teste de pausa prolongada aprovado. O comportamento do agendamento de ticks no GTA permanece sujeito à validação ingame. |

## Verificações

- `scripts/Validate-Startup.ps1 -DotNet 'C:\Program Files\dotnet\dotnet.exe'`: 41 verificações aprovadas; build de produção e testes com 0 avisos e 0 erros.
- Build Release independente via `scripts/Build-Plugin.ps1`.
- Links Markdown locais de README, Docs e Skills verificados após as mudanças.
- Nenhuma referência executável a RAGE Plugin Hook/RAGENativeUI introduzida.
- Removida referência não utilizada a `System.Windows.Forms`; saída de build determinística explicitada.

## Limites e pendências

O simulador verifica regras e tratamento de falhas da DLL real. Ele não valida o comportamento visual das natives, a colisão real, a liberação efetiva de controles ou a compatibilidade do Enhanced instalado. Esses itens permanecem no checklist ingame de Plugin Start.

O provider real de médicos e a criação original em mugshot pertencem a Character Selection. A ausência deles é comportamento documentado do build atual, que recupera a tela e informa indisponibilidade. Não é uma integração já concluída.

Erros permanentes nas APIs do jogo podem impedir a liberação efetiva de recursos apesar de todas as tentativas; o limite evita um loop contínuo de falhas. O log registra essas situações. A auditoria não declara ausência de bugs futuros ou compatibilidade universal com outros mods.
