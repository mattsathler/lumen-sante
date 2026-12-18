# Milestone 3 — player-vehicle

**Status:** concluída por aceite do usuário em 13/12/2026: “Beleza! Funcional. Se a posição do carro for permanente por médico, tudo funcional, podemos fechar essa milestone.” Persistência por médico confirmada no código e no arquivo real da instalação. **Definida pelo usuário:** 13/12/2026. **Ordem:** depois de [Character Selection](character-selection.md), antes de [player-cellphone](player-cellphone.md). **Alvo:** GTA V Enhanced, modo história, ScriptHookVDotNet Enhanced API v3 e .NET Framework 4.8.

## Objetivo

Entregar o carro particular inicial de cada médico: um Blista gratuito, utilizável normalmente, com propriedade e estado persistidos e um blip permanente no mapa. Permitir sua recuperação gratuita após perda/destruição. Preparar a coleção de veículos para aquisição futura sem implementar compra ou concessionária.

Decisões de referência: [veículo e celular do jogador](../../decisoes/veiculo-e-celular-do-jogador.md), [bens por médico](../../decisoes/residencia-e-carro-por-medico.md) e [carteira/interfaces próprias](../../decisoes/carteira-e-interfaces-proprias.md).

Plano técnico: [integração de veículo, celular e serviços](../../arquitetura/veiculo-e-celular-do-jogador.md).

## Dependências e integração

- Consumir os IDs estáveis, seleção, restauração, exclusão e retorno ao mundo de Character Selection. Não duplicar perfis nem exigir que o usuário recrie médicos existentes.
- Registrar o blip no mecanismo de propriedade de `StoryBlipVisibility`: o marcador precisa sobreviver à ocultação dos blips externos. Handles de entidade/blip não são identidades persistentes.
- Usar a camada Runtime para GTA e a camada Persistence para estado durável. A referência SHVDN não integra o pacote distribuído.
- O F6 fornece a ação de recuperação; não depende do celular, de residência ou de uma interface de compras ainda inexistente.

## Escopo e comportamento observável

### Concessão e uso

- Na primeira ativação elegível de cada médico, reservar de forma durável um único Blista (`blista`) antes de materializá-lo. Perfis novos e anteriores à milestone recebem a concessão uma vez; reload, falha de spawn ou perda da entidade não concedem outro veículo.
- O primeiro spawn ocorre em vaga/ponto viário seguro próximo do médico, após sua chegada ao mundo, fora do editor mugshot e das transições. Validar espaço, piso, colisão e distância; não sobrepor jogador, tráfego ou objetos. Sem vaga válida, informar e tentar novamente com prazo/retentativa controlados.
- O jogador pode entrar, dirigir, estacionar, deixar longe, danificar e destruir o carro, sem vínculo obrigatório com plantão. Não torná-lo invulnerável nem teletransportá-lo para acompanhar o jogador.
- Concessão e recuperação são gratuitas; a carteira permanece inalterada.

### Persistência e presença

- Identidade do veículo própria e estável, dono por ID de médico, modelo, placa, posição/orientação, estado de disponibilidade e dados de aparência/funcionamento. A persistência foi ampliada na milestone Legacy para uma coleção por médico com exatamente um `ActiveVehicleId` não aposentado; o Blista inicial é ativo por padrão.
- Persistir, no mínimo, cores, placa, modificações suportadas e saúde de motor/carroceria. Catalogar os campos efetivamente restauráveis na API alvo; reprodução exata de deformações de malha, sujeira e todos os efeitos transitórios não é requisito desta etapa.
- Salvar ao estacionar/sair, periodicamente, ao trocar médico, antes da recuperação e no unload quando possível. Definir/documentar a cadência; fechamento abrupto pode perder alterações posteriores ao último checkpoint, sem perder a propriedade já confirmada em disco.
- Manter o carro onde foi deixado entre sessões e grandes deslocamentos. A entidade pode ser desmaterializada pelo streaming, mas o registro e o blip de posição permanecem; restaurar sem duplicar quando necessário.
- Mostrar o veículo do médico ativo no mapa e radar, mesmo distante, com nome/ícone que o distingam de carros do enredo. Estado destruído/perdido deve ser identificado; o marcador não pode apontar para um carro novo inexistente.
- Trocar médico salva e isola seus veículos. Outros médicos não assumem a propriedade nem o marcador. Não remover entidades ocupadas; adiar uma limpeza necessária até ser segura. Não apagar o carro em que o jogador/NPC está para concluir a troca.
- Reload/reinício adota ou restaura somente entidades cuja propriedade puder ser comprovada. Modelo, placa ou proximidade isolados não autorizam limpar carros de terceiros.

### Recuperação

- Oferecer uma ação contextual no F6 para recuperar o carro inicial perdido ou destruído gratuitamente. Decisão posterior registrada na milestone Legacy: materializar o mesmo Blista reparado em uma via livre a algumas quadras e entregá-lo com motorista; não usar ponto fixo.
- O comando é idempotente: repetição não cria múltiplas entidades ou registros. Preservar o ID do veículo e seus dados de personalização; restaurá-lo em condição utilizável.
- Antes de substituir uma entidade anterior, conferir propriedade e ocupação. Veículo ocupado ou ponto de recuperação bloqueado gera recusa/adiamento informado, sem remover terceiros nem fazer spawn sobre eles.
- Falha de modelo, streaming, arquivo ou spawn mantém um estado recuperável. O registro não indica veículo ativo antes de existir uma materialização válida; o blip deve refletir essa indisponibilidade.

## Fora do escopo

Compra/venda/troca de carros, concessionária, garagem e residência, seguro, cobrança de recuperação, oficina própria, combustível próprio, delivery de carro, roubo com perda definitiva, veículo de serviço/ambulância e app de veículos. Preparar contratos/coleção não equivale a implementar essas funcionalidades.

## Checklist de implementação — Codex

- [x] Inspecionar a API Enhanced instalada e o ciclo atual de personagens/blips antes de escolher natives e pontos de integração.
- [x] Definir registro versionado por veículo/dono e coleção apta a receber compras futuras, sem handles persistidos.
- [x] Implementar concessão durável/idempotente do Blista para perfis novos e já existentes, sem débito.
- [x] Implementar espera de modelo e escolha de vaga inicial segura, com timeout, cancelamento e retentativa limitada.
- [x] Implementar propriedade comprovável das entidades e reconciliação no reload, sem varrer/remover Blistas por modelo apenas.
- [x] Capturar/restaurar posição, orientação, placa, cores, modificações e estado mecânico definido no escopo.
- [x] Integrar snapshots periódicos e checkpoints de saída, troca, recuperação e unload.
- [x] Implementar estados disponível, materialização pendente, perdido e destruído, com transições persistentes coerentes.
- [x] Implementar blip de entidade/posição que continue representando o veículo quando distante ou desmaterializado.
- [x] Integrar registro/desregistro de blips próprios antes da ocultação de marcadores externos.
- [x] Integrar ação de recuperação gratuita no F6, com verificação de ocupação/espaço e proteção contra repetição. O ponto fixo da implementação inicial foi substituído pela entrega em via próxima com motorista.
- [x] Isolar veículos na troca de médico e remover registros do perfil excluído sem atingir veículos de terceiros/ocupados.
- [x] Implementar gravação durável com backup, validação, recuperação de corrupção, proteção de versões futuras e preservação do último estado válido após falha.
- [x] Liberar recursos próprios, modelos e blips no unload; preservar registro e reconciliar entidades sem duplicação no retorno.
- [x] Preparar diagnósticos de ID/dono/estado/posição/entidade/blip e meios seguros de reproduzir perda, destruição e recuperação.
- [x] Atualizar instalação, formato de dados, política de streaming, cadência de salvamento e roteiro de recuperação.

## Checklist de validação local — Codex

- [x] Build Release com `scripts/Build-Plugin.ps1`, usando a referência Enhanced instalada e sem distribuí-la.
- [x] Regressões com `scripts/Validate-Startup.ps1`, acrescentando testes da coordenação de veículos contra produção, sem supor resultado de natives.
- [x] Verificar concessão uma vez, inclusive após falha de spawn, reload repetido e perfis preexistentes.
- [x] Verificar isolamento de dois médicos, identidade da coleção e ausência de alteração no saldo.
- [x] Verificar leitura/gravação, backup, arquivo ausente/corrompido, versões futuras, coordenadas inválidas e erro de disco.
- [x] Verificar reconciliação de entidade desaparecida/reaproveitamento de handle sem assumir propriedade de terceiros.
- [x] Verificar checkpoints e estados perdido/destruído sem perder o registro ou anunciar uma entidade inexistente.
- [x] Verificar recuperação repetida, vaga ocupada, modelo indisponível e entidade ocupada sem duplicação nem remoção indevida.
- [x] Verificar troca/exclusão e limpeza idempotente, inclusive erro parcial de cleanup.
- [x] Verificar integração com o registro de blips próprios por inspeção/testes da coordenação; isso não prova o mapa no Enhanced.
- [x] Registrar evidências locais e limitações da API; o ponto e a apresentação visual permanecem sujeitos à validação ingame.

## Checklist ingame — usuário

O usuário confirmou funcionamento e autorizou o encerramento global. Os cenários detalhados abaixo são preservados como roteiro adicional: não foram relatados individualmente e seus campos não representam testes executados. O aceite explícito encerra esta entrega sem inventar essas evidências.

- [x] Funcionamento confirmado e encerramento autorizado pelo usuário após confirmar a implementação da posição persistente por médico.

- [ ] Ativar um médico existente e criar outro: cada um recebe um Blista próprio em vaga segura, sem reduzir os $1.000 iniciais ou outro saldo existente.
- [ ] Dirigir livremente, estacionar longe e viajar: confirmar presença do marcador correto no mapa/radar, inclusive com os blips externos ocultos.
- [ ] Deixar o carro em local identificável, executar Reload e reiniciar o GTA: confirmar um único veículo, mesma propriedade/posição e estado restaurado.
- [ ] Alternar entre dois médicos: conferir bens e marcadores isolados e ausência de exclusão de veículo ocupado.
- [ ] Danificar/personalizar pelos meios disponíveis, salvar/recarregar e conferir os campos que o escopo declara persistidos.
- [ ] Destruir e simular perda pelos diagnósticos preparados: recuperar pelo F6, gratuitamente, com motorista vindo de algumas quadras; repetir a ação e conferir ausência de duplicatas.
- [ ] Verificar ausência de via próxima livre e tentar recuperar: receber recusa/adiamento sem sumiço de veículos de terceiros ou spawn sobre eles.
- [ ] Executar Reload durante materialização/recuperação e excluir um médico: conferir limpeza dos recursos próprios e preservação dos demais perfis/veículos.

## Critérios de aceite e conclusão

O Blista pertence ao médico, pode ser usado normalmente, conserva identidade/posição/estado definido entre sessões e tem marcador durável. Médico novo/existente recebe exatamente uma concessão gratuita. Perda/destruição têm recuperação utilizável pelo F6 sem custo/duplicação. Troca, reload e exclusão não misturam donos nem alteram carros de terceiros. A estrutura admite outros veículos sem oferecer compras nesta milestone.

Cada comportamento acima é coberto pelos checklists de implementação/local/ingame. Considerar implementada somente após todos os itens do Codex e suas evidências; concluir e mover para `concluidas` somente após confirmação do usuário no Enhanced.

## Registro e decisões restantes

- Encerramento em 13/12/2026 por aceite explícito. Confirmado no arquivo real `doctor-vehicles.json`: registro `Available` com `OwnerId`, `Location` (X/Y/Z) e `Heading`. No código, checkpoints a cada 5 segundos, saída do veículo, troca e unload; testes locais cobrem leitura após recriar o store e isolamento por médico. Fechamento abrupto pode perder mudanças posteriores ao último checkpoint. O aceite global não implica execução individual dos cenários adicionais acima. Os incidentes e mensagens de pendência abaixo preservam o histórico da investigação e foram superados pelo retorno funcional do usuário.
- Retorno ingame após reativação: usuário confirmou ausência de crash nessa tentativa, porém sem carro visível e com blip acompanhando o jogador. Os logs mostram criação e personalização concluídas, seguidas de rejeição do snapshot e exclusão da entidade pelo próprio runtime. Corrigida a transição de `Reserved` para `Available` antes de validar o snapshot com posição. Eliminado o fallback do blip para a posição do jogador; reservas sem posição não exibem marcador. Build e 153 verificações locais passaram; spawn/persistência/blip da correção aguardam confirmação no Enhanced.
- Reativação autorizada pelo usuário: restaurada a integração do veículo na carga, atualização e F6 com proteções contra exceções gerenciadas na inicialização, ações e unload, além do try/catch existente no tick. Consulta do chão usa a ordem correta dos argumentos. Marcadores `Vehicle native stage` em `characters.log` registram uma vez por carga a entrada/retorno das etapas críticas. Build Release e 153 verificações locais passaram; isso não protege nem comprova ausência de falhas nativas no processo GTA. Validação ingame continua pendente.
- 13/12/2026: implementados o store versionado `doctor-vehicles.json`, coordenador, runtime Enhanced, integração ao F6/blips, diagnósticos e testes sem GTA. Build Release passou e `Validate-Startup.ps1` passou 151 verificações.
- Diagnóstico ingame dos logs: o Blista foi reservado (`Reserved`, sem posição), mas a identificação da entidade falhou. A primeira correção acertou o tipo para `DECOR_TYPE_INT` (`3`), porém os logs/hash da DLL mostraram que a tabela global de decorators continuava bloqueada no início do plugin. O runtime agora usa `DecoratorInterface.IsLocked` da API instalada para desbloquear a tabela somente durante o registro e restaurar o bloqueio logo depois. O F6 também referenciava `directions_car.png`, ausente dos assets copiados; o ícone foi trocado para o asset disponível `directions_walk.png`. A DLL com essa correção foi copiada para `scripts/LumenSante.dll` e seu hash SHA-256 foi conferido contra o build local. O registro `Reserved` existente será reaproveitado; reiniciar o GTA é necessário para carregar a nova DLL. O novo caminho de desbloqueio ainda precisa de confirmação ingame.
- Diagnóstico do primeiro abort do script: `ScriptHookVDotNet.log` registra `ArgumentNullException` em `Array.ConvertAll`, vindo de `World.GetAllVehicles(null)` durante `DoctorVehicleCoordinator.Update`; as consultas de área e de blips também passavam `null` explicitamente, embora o parâmetro `params` deva ser omitido. Corrigidas para chamadas sem filtro; o coordenador também contém exceções gerenciadas por tick.
- Incidente subsequente: o processo GTA fechou sem exceção gerenciada no log. `startup.log` mostra `Startup: Finished` imediatamente antes do fim dos registros; a hipótese de trabalho é falha nativa no caminho de enumeração de entidades do SHVDN Enhanced, ainda não provada por crash dump. Para segurança, o construtor do plugin não instancia mais o runtime/coordenador de veículos, nem chama natives do veículo. Dados de `doctor-vehicles.json` foram preservados. A DLL de segurança foi instalada em `scripts/LumenSante.dll`; o SHA-256 corresponde ao build local. Reinicie e confirme estabilidade antes de qualquer reativação.
- A suíte local passou 153 verificações, incluindo contenção de exceção simulada na coordenação. Isso não valida segurança nativa no Enhanced. A criação, blip e recuperação do Blista estão suspensos na DLL de segurança.
- Revisão posterior encontrou erro concreto na chamada de `GET_GROUND_Z_FOR_3D_COORD`: `false` estava no quarto argumento, reservado a `float* groundZ`, e o `OutputArgument` vinha depois. Corrigida a ordem para `x, y, z, ground, false, false`. O erro pode provocar escrita nativa em endereço nulo; sem dump não é possível atribuir definitivamente o fechamento à enumeração de entidades ou a essa chamada. A hipótese anterior sobre enumeração deixa de ser tratada como causa confirmada. A DLL instalada continua com veículos desativados, enquanto as chamadas nativas são revisadas.
- Histórico supersedido pela implementação da milestone Legacy: a recuperação deixou de usar a âncora de Pillbox Hill e agora compartilha a entrega por motorista em via próxima. Validar no jogo o spawn, trajeto, parada próxima, marcador e ausência de duplicatas.
- 18/12/2026: ao selecionar “Trazer meu Blista”, o usuário recebeu “Aguarde a verificação segura do veículo e tente novamente.” A varredura de entidades tem intervalo de um segundo; durante esse intervalo, `TryFindOwned` reportava busca incompleta mesmo após uma enumeração bem-sucedida. O runtime agora preserva o resultado da última varredura concluída e só pede espera se ainda não há resultado válido. Build Enhanced e 432 checks passaram; a nova DLL está em `artifacts/Enhanced/LumenSante.dll` e ainda precisa ser instalada/testada no GTA V Enhanced.
- Checkpoints periódicos ocorrem a cada 5 segundos, além de saída do veículo, troca, recuperação e unload. A prova local cobre a lógica simulada; natives, streaming e aparência continuam sem validação no jogo.
- Diagnóstico: `Ctrl+F9` inclui `LumenDoctorVehicle` em `scripts/LumenSante/diagnostics/`. Teste ingame controlado: com UI fechada e médico ativo, `Ctrl+Shift+F10` simula perda apenas do veículo próprio desocupado; a recuperação é oferecida pelo F6.
