# Milestone 1 — Plugin Start

**Status:** concluída por aceite do usuário em 13/12/2026. **Definida pelo usuário:** 12/12/2026. **Alvo:** GTA V Enhanced, modo história, ScriptHookVDotNet Enhanced, sem RAGE Plugin Hook.

## Objetivo

Implementar a infraestrutura de abertura do plugin: espera pelo jogo estar pronto, transição de câmera vanilla, carregamento do destino informado, recuperação de falhas e contrato para integração futura com personagens. A seleção/restauração de um médico real e a abertura do criador mugshot serão entregues em Character Selection.

## Fluxo A — destino fornecido pelo contrato

1. O plugin é carregado na inicialização do jogo **ou** durante uma sessão já aberta.
2. Aguarda o mundo, o jogador e a câmera estarem prontos, sem iniciar duas vezes para a mesma carga.
3. Consome o identificador e o destino fornecidos pelo contrato de personagens, quando o serviço estiver disponível.
4. A câmera faz o zoom out vanilla sobre a cidade.
5. Aguarda a aplicação do personagem pelo serviço externo, carrega a colisão do destino e faz zoom in até devolver o controle ao jogador.
6. O coordenador associa a posição ao ID informado pelo contrato; a restauração real do médico será validada em Character Selection.

## Fluxo B — criação solicitada ou serviço ausente

1. A abertura começa com o mesmo zoom out.
2. A imagem passa para uma tela escura para transferir a apresentação ao serviço de personagens, quando disponível.
3. O contrato aceita confirmação, cancelamento ou indisponibilidade e executa a recuperação correspondente.
4. Na ausência do serviço, registra o diagnóstico e recupera a imagem e os recursos da transição.
5. A apresentação mugshot, a criação e a restauração real do médico pertencem a [Character Selection](../em-andamento/character-selection.md).

O contrato de entrada permanece preparado para a criação original em mugshot. Sua viabilidade, implementação e aceite pertencem a Character Selection, incluindo a regra que impede substituição automática por um editor próprio.

## Limite entre milestones

Character Selection é responsável pelo provider real, cadastro, aplicação dos médicos e editor original. A ausência desse serviço não bloqueia a implementação de Plugin Start no escopo revisado pelo usuário. Plugin Start valida seu contrato com simulador e recupera a imagem quando o serviço não está disponível. O aceite de retorno a médicos reais e da criação será feito em Character Selection. Os testes ingame da infraestrutura de câmera e recuperação continuam pendentes; esta mudança de escopo não os marca como executados.

## Integração com perfis

- Consumir o ID estável de médico e o estado de seleção fornecidos pelo sistema de personagens.
- Persistir ou fornecer a última posição e orientação por médico, em coordenação com Character Selection, sem armazenar identidade/aparência em duplicata.
- Definir um contrato de integração para que Character Selection seja a fonte única dos perfis.

Persistência completa de identidade, aparência, dinheiro, telefone e contatos pertence a Character Selection. Residência, carro, carreira e agenda pertencem a etapas posteriores; os dados devem poder ser ligados ao mesmo ID estável.

## Regras de segurança da transição

- Não interromper uma cutscene, tela de carregamento, troca de personagem, morte ou missão em andamento. Para carregamento ingame, aguardar um estado seguro; a política final de adiamento deve ser validada no jogo.
- Se o último ID não existir ou a posição for inválida/inacessível, usar um destino seguro registrado para o perfil e informar a recuperação. A coordenada desse destino ainda precisa ser escolhida e validada no Enhanced.
- Transições têm prazo máximo e limpeza garantida de câmera, fade, controles e entidades temporárias. Uma falha devolve o controle ao jogador em vez de mantê-lo em tela escura.
- O plugin não deve iniciar a transição novamente por um simples tick ou recarregamento de dados.

## Checklist de implementação (Codex)

- [x] Inspecionar a API v3 disponível e implementar o ciclo de vida do plugin para carga inicial e carga ingame sem duplicar a sequência.
- [x] Implementar persistência versionada da última seleção e última posição válida por médico, incluindo orientação, ou definir esse contrato com o serviço de personagens sem duplicar armazenamento.
- [x] Implementar recuperação de seleção ausente, posição inválida e gravação interrompida sem perder referências válidas aos perfis.
- [x] Implementar espera por estado seguro e pronto do jogo, com adiamento em cutscene, carregamento, morte, troca de personagem ou missão incompatível.
- [x] Implementar transição de câmera de zoom out, deslocamento/carregamento do destino e zoom in; garantir prazo máximo e restauração de câmera, controles e fade em sucesso e falha. Verificação do código concluída; observação das natives no Enhanced continua no checklist ingame.
- [x] Confirmar o contrato de retorno após criação/cancelamento para que a entrada recupere controle e não crie dados de personagem próprios. Testado com provider simulado; implementação real segue pendente.
- [x] Integrar a milestone ao projeto e ao build Release; configurar instalação/saída da DLL conforme o fluxo do repositório.
- [x] Atualizar a documentação de instalação, persistência e recuperação para refletir o comportamento implementado.

## Checklist de validação do Codex

- [x] O build Release compila contra a DLL ScriptHookVDotNet Enhanced configurada, sem erros; registrar avisos relevantes.
- [x] Inspecionar que os dois pontos de entrada (startup e carga ingame) convergem para uma sequência única e idempotente por carregamento do script.
- [x] Inspecionar que a persistência associa posição, orientação e seleção ao ID estável correto sem duplicar perfil ou aparência.
- [x] Inspecionar todos os caminhos de término da transição e confirmar as chamadas de restauração de câmera, fade, congelamento e foco. Testes reais das natives permanecem pendentes.
- [x] Inspecionar o fluxo sem médicos para confirmar que encaminha ao contrato de criação e trata retorno, cancelamento e falha. Provider real ausente é diagnosticado e libera a tela.
- [x] Confirmar que não há referências ao RAGE Plugin Hook/RAGENativeUI no caminho executável da milestone.
- [x] Registrar limitações técnicas ou comportamento que só possa ser confirmado no jogo.

### Progresso registrado

- `PluginStart` usa `StartupFlow` e `NativeStartupWorld`, com subida/descida vanilla, streaming, timeout, rollback e diagnóstico.
- `CharacterSessionStore` mantém somente seleção e posição/orientação por ID. Há flush, substituição atômica, recuperação de backup e proteção de arquivos incompatíveis; falha de abertura não salva a posição do protagonista como médico.
- O build Release passou contra `Dependencies/ScriptHookVDotNet3.dll`, sem avisos ou erros. Após a auditoria, `LumenSante.StartupChecks` executou 41 verificações com sucesso contra o projeto de produção.
- O provider real e o editor original em mugshot foram transferidos para Character Selection por decisão do usuário. Sem esse serviço, o build faz subida, escurece, registra a dependência ausente e recupera a imagem. O teste automatizado usa um provider somente no simulador, sem incluí-lo no plugin distribuído.
- Detalhes e comandos de reprodução estão em [arquitetura/plugin-start.md](../../arquitetura/plugin-start.md).

## Checklist de validação no jogo (usuário)

Encerramento autorizado expressamente pelo usuário em 13/12/2026: “Com essa correção, fechamos a milestone plugin-start”. Os casos abaixo ficam preservados como roteiro de regressão; não houve relato individual da execução de todos eles. O aceite global encerra esta etapa sem converter casos não relatados em testes executados.

- [ ] Inicialização: iniciar o GTA Enhanced com o plugin carregado; confirmar uma única subida vanilla quando o mundo estiver pronto.
- [ ] Carga ingame: carregar/recarregar o plugin em uma sessão segura; confirmar que a mesma sequência acontece uma vez, sem ficar preso em fade ou controles bloqueados.
- [ ] Serviço ausente: no build sem Character Selection, confirmar subida, tela escura breve, recuperação da imagem e diagnóstico em `scripts/LumenSante/startup.log`.
- [ ] Após a recuperação: confirmar movimento e câmera livres, sem congelamento residual ou tela escura.
- [ ] Interrupção: tentar carga ingame durante os estados de jogo cobertos pela milestone e confirmar adiamento ou recuperação segura, sem transição duplicada.

## Critérios de aceite

- Carregar o plugin durante o jogo executa o mesmo fluxo uma vez, quando o estado do jogo permitir.
- O contrato e o simulador verificam destino por ID, retorno após confirmação/cancelamento e proteção contra gravação de posição após falha.
- Sem serviço de personagens, a subida e a recuperação são observáveis e deixam o jogador com controle normal.
- Cancelamento do fluxo seguinte, posição inválida e timeout da câmera não deixam o jogador preso nem mantêm o estado de transição ativo.
- A subida vanilla é observada no Enhanced nesta etapa. A chegada com zoom in a um médico real e o fluxo de criação são testes de integração de Character Selection.

Cada critério deve permanecer coberto pelos checklists acima. Só a validação no GTA V Enhanced depende do usuário; implementação e verificações de repositório/build pertencem ao Codex.

## Registro de validação

- Reteste de 13/12/2026: a captura do usuário mostrava o aviso genérico de recuperação, com o GTA ainda aberto. A ausência esperada de Character Selection foi reclassificada como finalização normal; não há stack trace nessa captura que comprove abort do runtime.
- Referência de compilação alinhada à API Enhanced 3.9.0 da instalação que usa runtime 3.9.0.6/1.1.0.6. Log passa a usar a pasta informada pelo host e registrar a versão da API e o unload.
- Verificação após a correção: 42 cenários, incluindo ausência de Character Selection sem falso aviso de falha. Encerramento aceito pelo usuário em 13/12/2026; sem inventar resultados individuais dos testes ingame.

- Build Release: concluído em 12/12/2026, 0 avisos e 0 erros.
- Verificação automatizada: `scripts/Validate-Startup.ps1`, 41 verificações aprovadas (coordenador e armazenamento; sem runtime GTA).
- Auditoria de organização e bugs: [relatório](../../auditorias/organizacao-e-startup.md), com correções e limites da validação.
- Implementação e verificações do Codex: concluídas no escopo revisado; os dois itens de integração com personagens foram transferidos, sem serem marcados como feitos.
- Aceite final: usuário encerrou expressamente a milestone em 13/12/2026 após a correção do aviso de abertura. Casos ingame individuais não relatados permanecem como roteiro de regressão acima.

## Base antiga e validação técnica

O projeto antigo tem `Gameplay/NativeStartupIntro.cs`, que usa `START_PLAYER_SWITCH` com descida para uma residência já carregada; ele **não** implementa o fluxo completo de zoom out, viagem e zoom in desta milestone. Não usar o código ou os modelos de perfil do repositório antigo como base. Character Selection fornece perfis, aparência e criação; Plugin Start integra esse fluxo e cuida da entrada e transição.

A [documentação pública do ScriptHookVDotNet Enhanced](https://github.com/Chiheb-Bacha/ScriptHookVDotNetEnhanced) confirma execução de scripts .NET no Legacy e Enhanced, mas não comprova acesso ao criador original do GTA Online no modo história. A [descrição do criador do GTA Online](https://thegta.wiki/wiki/character-creator/) confirma a apresentação em mugshot, não sua reutilização por mods. Fazer uma prova in-game antes de escolher a implementação final dessa tela.

## Fora desta milestone

Seleção e restauração reais de médicos, provider de personagens e criação original em mugshot: responsabilidade de Character Selection. Também ficam fora plantão, pacientes, exames, roupas, residência, carro, carreira e callouts.
