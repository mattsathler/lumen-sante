# Milestone 4 — player-cellphone

**Status:** planejada; implementação não iniciada. **Definida pelo usuário:** 13/12/2026. **Ordem:** depois de [Legacy Version](../concluidas/legacy-version.md), inserida após [player-vehicle](../concluidas/player-vehicle.md). **Alvo:** modo história, ScriptHookVDotNet Enhanced API v3 e .NET Framework 4.8; preservar as edições qualificadas em [Legacy Version](../concluidas/legacy-version.md).

## Objetivo

Substituir a experiência do celular nativo, durante o uso do médico, por um celular próprio moderno: interface 2D sobre o jogo, mouse real e mundo em tempo real. Entregar um shell com aplicativos modulares e o primeiro app funcional, Banco, para consultar saldo e extrato da carteira já existente de cada médico.

Decisões: [veículo e celular do jogador](../../decisoes/veiculo-e-celular-do-jogador.md), [carteira própria](../../decisoes/carteira-e-interfaces-proprias.md) e [identidade das interfaces](../../produto/interface-e-ia.md).

Plano técnico: [integração e contrato modular dos apps](../../arquitetura/veiculo-e-celular-do-jogador.md).

## Dependências e base atual

- Character Selection fornece identidade ativa, seleção/exclusão, editor e transições. O telefone só opera com contexto válido de médico e deve fechar ao perder esse contexto.
- `DoctorWalletStore` já fornece $1.000 iniciais por ID e crédito/débito duráveis. Sua versão atual mantém somente saldos, sem extrato. A criação do histórico e a migração compatível pertencem a esta milestone, sem reabrir a milestone concluída.
- O plugin atualmente bloqueia o controle de abertura vanilla; isso não equivale à substituição completa solicitada. Será necessário conferir entradas por scripts e os demais elementos nativos conflitantes no Enhanced.
- player-vehicle precede esta entrega no roadmap, mas o celular não deve ser necessário para usar/recuperar o Blista. Não adicionar app de veículos nesta etapa.
- Renderizador, mecanismo de mouse e estratégia de supressão vanilla exigem prova técnica. Nenhum motor de UI, navegador/CEF ou dependência externa está escolhido apenas por este documento.

## Escopo funcional

### Celular próprio e tempo real

- Abrir/fechar um celular 2D pelo controle de telefone/configuração documentada, com identidade visual do projeto, tela inicial, navegação de voltar/início e área de conteúdo dos apps.
- A interface moderna deve ser legível e usável no mouse, com foco/seleção/estado de carregamento claros e alvos de clique consistentes. A composição deve funcionar nas resoluções e proporções suportadas; validar escala, área segura e correspondência entre desenho e hit testing.
- O mundo continua em execução, com tempo, trânsito e NPCs ativos. Não abrir pause, definir time scale zero ou congelar o mundo para simular o telefone.
- Capturar clique, movimento e rolagem necessários ao celular. Impedir que os mesmos eventos disparem, mirem ou rotacionem a câmera no jogo. Definir claramente os controles de gameplay conflitantes e devolver seus estados ao fechar.
- O usuário pode voltar do app para a tela inicial e fechar o telefone sem ficar preso em navegação. Morte, cutscene, mudança/exclusão de médico, editor, transição do plugin, falha de UI e unload fecham/liberam o telefone de forma segura.
- A substituição abrange entrada e apresentação do telefone vanilla: nenhuma segunda interface, cursor/câmera ou interação telefônica nativa deve concorrer durante a sessão do médico. Investigar sons/aberturas disparados por scripts; não simplesmente suprimir uma tecla e declarar a substituição concluída.
- Fora da sessão do médico, restaurar o comportamento vanilla e os recursos temporariamente alterados. Não modificar progresso, contatos, contas ou saves dos protagonistas nem encerrar indiscriminadamente scripts do enredo.

### Apps modulares

- Registro de aplicativos por ID único, nome e ícone, com ordenação explícita na tela inicial e criação controlada de sua instância.
- Contratos de abrir, atualizar, renderizar/fornecer view, tratar entrada, voltar e fechar/liberar. O shell não conhece regras específicas de banco; o app não controla o foco global nem a supressão do telefone vanilla.
- Contexto de sessão fornece ID do médico e serviços necessários do plugin. Uma mudança de perfil invalida o contexto antigo e remove assinaturas/callbacks pendentes; não deixar o Banco mostrar dados do médico anterior.
- UI acessa serviços por interfaces/DTOs, sem ler JSON diretamente, alterar dinheiro vanilla ou chamar o ponto de entrada do script. Natives continuam na camada Runtime e na thread apropriada; se houver thread de UI, usar fila de comandos/resultados validada por sessão.
- Adicionar app exige seu módulo e registro, sem alterar o shell, o renderizador ou o código de outro app. O Banco deve ser o primeiro módulo real desse mecanismo.
- Falha de um app é registrada e apresenta uma rota de volta/fechamento utilizável. App duplicado, indisponível ou com erro de inicialização não pode capturar o mouse indefinidamente nem derrubar o plugin.
- Documentar um exemplo de criação/registro/consumo de serviço, usando o Banco como referência e um módulo de teste fora do catálogo de produção. Não expor apps fictícios como funcionalidades entregues.

### Banco: consulta de saldo e extrato

- Consultar a mesma carteira usada pela HUD: moeda `$`, saldo separado por médico, inicial de $1.000 somente na criação real da carteira. O app não concede dinheiro por abrir/reabrir e não cria um segundo saldo bancário.
- Mostrar identificação do titular, saldo atual e extrato com data/hora, descrição, valor e direção de cada lançamento, com ordenação e paginação/rolagem. Permitir estado vazio e indisponibilidade/erro claros, sem mostrar saldo zero como substituto de uma falha de leitura.
- Atualizar saldo/extrato de forma consistente quando uma operação da carteira for confirmada, inclusive com o app aberto. A HUD e o app leem a mesma fonte de verdade, sem cópias financeiras divergentes.
- Evoluir o armazenamento da carteira para saldo e lançamentos confirmados coerentes, com IDs de transação, timestamps UTC e metadados mínimos de origem/descrição. Exibir datas no contexto local escolhido e documentado; não usar o relógio do jogo para garantir ordem durável de transações.
- Novas carteiras registram a concessão inicial uma vez. Carteiras existentes conservam exatamente o saldo atual, com lançamento de abertura explicitamente identificado como saldo migrado; histórico anterior não pode ser reconstruído/inventado.
- Crédito/débito publica saldo e lançamento somente após gravação durável conjunta. Falha não pode deixar saldo confirmado sem extrato ou extrato confirmado sem saldo. Impedir estouro, saldo negativo e repetição da mesma operação quando houver um ID de comando idempotente; operações legítimas de mesmo valor continuam distintas.
- Manter compatibilidade dos consumidores financeiros existentes ou migrá-los de forma explícita. Proteger versões futuras, recuperar backup e manter os originais corrompidos para diagnóstico, sem resetar carteiras silenciosamente.
- O primeiro app é somente consulta. Não oferecer botões de depósito, saque, transferência, pagamento, empréstimo ou compra não implementados.

## Fora do escopo

Aparelho 3D obrigatório/animação de segurar, contatos/chamadas/mensagens, navegador web, câmera/galeria, GPS/app de veículos, compras de carros, loja de apps, downloads, integração com banco real, conta bancária separada, depósito/saque/transferência, juros/empréstimos e apps externos carregados por DLL. O contrato modular prepara expansão, sem antecipar esses produtos.

## Checklist de implementação — Codex

- [ ] Inspecionar o host Enhanced, as entradas atuais, persistência da carteira e ciclo de personagens/transições.
- [ ] Implementar uma prova executável de UI 2D e mouse dentro do GTA sem pause; registrar renderizador/dependências escolhidos, instalação e limitações. Não considerar o produto entregue com essa prova isolada.
- [ ] Definir e implementar propriedade de foco/cursor, captura de entrada e limpeza idempotente, sem efeitos residuais sobre o jogo.
- [ ] Implementar shell visual, tela inicial, voltar/início, fechamento e escalonamento/hit testing para resoluções suportadas.
- [ ] Implementar supressão/restauração do telefone vanilla no contexto do médico, incluindo caminhos por scripts encontrados na prova.
- [ ] Integrar disponibilidade e fechamento ao editor, cutscene, morte, seleção/exclusão e unload, sem pausar o mundo.
- [ ] Implementar contratos, registro por ID, criação/ciclo de vida e isolamento de erros dos apps.
- [ ] Implementar contexto de médico e interfaces de serviços com invalidação de assinaturas/respostas antigas.
- [ ] Implementar o módulo Banco, sem dependência direta dos arquivos ou da classe principal do script.
- [ ] Evoluir o armazenamento financeiro para saldo e lançamentos duráveis, com migração da versão de saldos e sem inventar histórico.
- [ ] Registrar abertura de carteiras novas/migradas uma única vez e adaptar os caminhos existentes de crédito, débito e exclusão.
- [ ] Implementar consulta consistente de saldo/extrato, ordenação/paginação e atualização após commit, compartilhada com a HUD.
- [ ] Implementar tratamento de leitura indisponível, escrita recusada, corrupção, backup, versão futura e reversão de operação não confirmada.
- [ ] Tratar IDs de transação/comando para reexecução segura, validando dono, valor e contexto antes de confirmar comandos financeiros.
- [ ] Preparar fixtures/comandos de diagnóstico para crédito/débito de teste por médico e falhas controladas, sem editar JSON ou depender de uma compra futura.
- [ ] Documentar como adicionar um app e fornecer módulo de teste/fixture que comprove integração sem alterar o shell/Banco.
- [ ] Documentar instalação, assets/licenças, controles, requisitos do renderizador, dados/migração, diagnóstico e limites comprovados.

## Checklist de validação local — Codex

- [ ] Build Release e regressões com `scripts/Build-Plugin.ps1` e `scripts/Validate-Startup.ps1`, com o SDK configurado e sem distribuir a DLL da API.
- [ ] Verificar registro único, ordenação, instâncias, abrir/voltar/fechar e liberação de recursos/subscrições dos apps.
- [ ] Verificar com o módulo de teste que um novo app acessa um serviço por contrato sem modificar shell ou Banco.
- [ ] Verificar erro de app/renderizador e entradas indisponíveis sem vazamento de foco nem bloqueio do plugin.
- [ ] Verificar hit testing/escala, clique único, rolagem, limites de lista e cancelamento de entrada em backends controlados; isso não prova o cursor real no GTA.
- [ ] Verificar fechamento/invalidação por seleção/exclusão e rejeição de respostas atrasadas de outro médico.
- [ ] Verificar migração da carteira atual preservando saldos, abertura única e ausência de histórico fictício.
- [ ] Verificar crédito/débito com saldo/lançamento no mesmo commit, repetição de comando, erro de gravação, negativos e overflow.
- [ ] Verificar backup, corrupção, versão futura, arquivo ausente e exclusão de carteira/histórico isolada por ID.
- [ ] Verificar snapshots de consulta, paginação e atualização do app/HUD após commit sem leituras de disco por frame.
- [ ] Verificar por inspeção que nenhuma operação usa dinheiro nativo ou pausa o mundo, e que a integração de GTA respeita a thread do host.
- [ ] Registrar prova do renderizador e dos caminhos vanilla, com limitações reais; não inferir sucesso no Enhanced por simulação.

## Checklist ingame — usuário

- [ ] Com médico ativo, abrir/fechar pelo controle documentado: aparecer somente o celular próprio, com mouse, sem telefone vanilla concorrente.
- [ ] Observar trânsito/NPCs/tempo enquanto navega e rola o extrato: o mundo continua ativo, sem pause ou congelamento global.
- [ ] Clicar e rolar o telefone: não atirar, mirar ou girar a câmera por vazamento do mesmo evento; ao fechar, recuperar controles e cursor anteriores.
- [ ] Abrir Banco: conferir titular e mesmo saldo da HUD. Reabrir e reiniciar o jogo sem ganhar outros $1.000.
- [ ] Carregar uma carteira anterior à migração: confirmar saldo preservado e lançamento explícito de saldo migrado, sem movimentações inventadas.
- [ ] Usar os diagnósticos preparados de crédito/débito: conferir saldo/extrato ao vivo, uma única movimentação por comando e persistência após reiniciar.
- [ ] Trocar entre dois médicos e excluir um perfil: conferir conta/extrato isolados e ausência de dados antigos na nova sessão.
- [ ] Voltar do Banco, fechar, abrir outra interface, morrer ou entrar em transição: conferir fechamento seguro e nenhum cursor/controle preso.
- [ ] Reproduzir erro de app/arquivo pelos meios preparados e executar Reload com o telefone aberto: conferir recuperação sem saldo falso, foco preso ou app residual.
- [ ] Testar nas resoluções habituais, incluindo proporção diferente se disponível: conferir escala, leitura e clique exatamente sobre o alvo exibido.
- [ ] Verificar os caminhos de abertura por scripts identificados na prova e a restauração vanilla fora da sessão do médico; relatar conflitos com mods usados normalmente.

## Critérios de aceite e conclusão

O celular próprio substitui a experiência vanilla no contexto do médico, funciona com mouse e mantém o mundo em tempo real. Fecha e restaura foco/controles em todos os caminhos previstos. O shell aceita outro módulo por registro/contrato, e o Banco usa essa mesma arquitetura para mostrar saldo e extrato reais da carteira existente, sem duplicação de saldo, histórico fictício ou vazamento entre médicos.

Os checklists mapeiam UI/entrada, substituição, modularidade, integração financeira, persistência e recuperação. Considerar implementada apenas com todo o trabalho/verificação do Codex concluído; concluir a milestone somente após confirmação ingame do usuário. Um mock de celular, prova isolada de mouse ou simples bloqueio da tecla vanilla não cumpre os critérios.

## Registro e decisões restantes

- 13/12/2026: documentação criada por solicitação do usuário. Confirmadas interface 2D sem pause e consulta de saldo/extrato da carteira existente. Não há implementação ou teste desta milestone.
- Renderizador, dependências, método de cursor e interceptação vanilla serão decisões técnicas fundamentadas pela prova no Enhanced. Layout específico do aparelho/Banco deve ser preparado para revisão visual; não há marca bancária nem motor de UI aprovados por inferência.
