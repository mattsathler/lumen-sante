# Ride4U

**Status:** concluída por solicitação explícita do usuário em 19/12/2026. Build e verificações locais passaram; os itens ingame permanecem em aberto porque não houve confirmação de todos esses cenários.

## Objetivo

Adicionar Ride4U à Home do celular do médico para comprar veículos, vender veículos próprios, consultar veículos usados em diferentes condições, encaminhar veículos para reparo, trocar o veículo ativo e gerenciar a frota. Todo serviço mecânico torna o veículo indisponível até passar tempo no relógio do jogo.

## Dependências

- [player-vehicle](../concluidas/player-vehicle.md): coleção persistente de veículos por médico, ID estável por veículo, propriedade comprovável, modificações persistidas, estados de dano e veículo ativo.
- [player-cellphone](../concluidas/player-cellphone.md): telefone 2D, registro modular, entrada, navegação e ciclo de vida de apps.
- [Carteira e interfaces próprias](../../decisoes/carteira-e-interfaces-proprias.md) e [Maze Bank](../concluidas/player-cellphone.md): saldo persistente e histórico financeiro por médico.
- [Plano de integração de veículo/celular](../../arquitetura/veiculo-e-celular-do-jogador.md): limites entre UI, serviços, persistência, runtime e carteira.
- [Ride4U — uso e catálogo](../../produto/ride4u.md): ofertas, valores, serviços e limitações da versão inicial.

## Escopo confirmado

- Adicionar um app de compra e venda de veículos chamado Ride4U.
- Permitir comprar veículos, ampliar a frota, vender veículos próprios e consultar veículos usados, incluindo unidades em condições que precisam de reparo.
- Permitir enviar veículos ao mecânico para reparos, trocar qual veículo é o ativo e gerenciar a frota pelo app.
- A aba Modificar e a validação do editor ficam adiadas até a retomada da personalização.
- Qualquer trabalho mecânico impede solicitar/usar novamente o veículo até que passe o tempo ingame definido para o serviço.
- O catálogo inicial inclui carros de rua e motocicletas; exclui aeronaves, barcos e veículos especiais.
- Compras e serviços debitam o Maze Bank do médico; vendas creditam essa mesma conta.
- A compra adiciona o veículo à frota sem materializá-lo no mundo.
- O veículo ativo pode ser vendido se permanecer ao menos outro veículo elegível na frota; nunca é permitido vender o último veículo elegível.
- Ofertas usadas mostram saúde do motor e carroceria. Um veículo ainda dirigível pode ser usado antes do reparo; os demais ficam indisponíveis até serem reparados.
- A rede fictícia Ride4U tem oficinas em Los Santos e Sandy Shores e oferece serviço remoto pelo app e atendimento presencial.
- O serviço remoto é agendado pelo app: o veículo fica indisponível e retorna ao mesmo local quando o prazo termina. Reparos duram de 1 a 6 horas.
- Os preços de veículos e serviços são fixos por entrada de catálogo, sem uma faixa global. A revenda usa valor fixo por modelo ajustado pela condição; modificações instaladas não aumentam o valor de revenda.

## Implementação atual

- O catálogo inicial tem 24 ofertas novas e 7 usadas, com IDs `ride4u-v1-*`; o runtime omite modelos indisponíveis. Os modelos são uma lista fixa de carros de rua e motocicletas.
- Compra, venda e serviços registram IDs de comando, com estados pendentes recuperáveis. A frota migra do schema v2 para v3 para persistir transações e prazos de oficina.
- Reparar custa $250 e leva de 1 a 6 horas de jogo.
- A revenda usa 40% do preço novo do modelo, escalado pela média da saúde de motor e carroceria; modificações não entram no cálculo.
- As três abas usam espaçamentos da ULSA e ícones Material. Os 24 modelos têm foto local.
- Oficinas candidatas: Los Santos/La Mesa e Sandy Shores/East Joshua Road. Coordenadas e raios ainda não foram verificados no GTA V Enhanced.
- As logos fornecidas foram renomeadas para `ride4u_logo.png` (atalho quadrado) e `ride4u_header.png` (wordmark transparente) e são carregadas pelo app.

## Regras confirmadas para implementação

| Tema | Decisão confirmada |
|---|---|---|
| Catálogo | Ofertas novas e usadas, com carros de rua e motocicletas; aeronaves, barcos e veículos especiais ficam fora. Preços definidos entrada por entrada. |
| Condição | Mostrar saúde do motor e carroceria. Oferta usada mantém os valores anunciados; dirigir antes do reparo depende de o veículo continuar funcionando. |
| Carteira | Maze Bank do médico paga compras e serviços e recebe vendas; saldo não pode ficar negativo. |
| Compra | Persistir a compra e adicionar à frota sem spawn/materialização automática. |
| Venda | Exigir confirmação e propriedade verificada; crédito por modelo ajustado à condição, sem prêmio pelas modificações. O ativo só pode ser vendido se outro veículo elegível permanecer. |
| Serviços | Reparos levam de 1–6 horas. O prazo usa o relógio ingame e não o avança automaticamente. |
| Acesso à oficina | Reparar exige atendimento presencial para o veículo ativo. Os demais usam serviço remoto, inclusive veículos guardados sem posição salva. |
| Modificações | Editor suspenso nesta versão. |

## Fora do escopo

- Dinheiro de Michael ou sistemas financeiros vanilla do protagonista.
- Empréstimos, financiamento, parcelamento, seguro, roubo/perda definitiva, mercado de jogadores ou transações online.
- Garagens/empresas físicas completas, interiores jogáveis de oficinas, NPCs mecânicos com diálogos ou minigames de reparo.
- Compra/venda de aeronaves, barcos, veículos de missão ou conteúdo que não seja selecionável/restaurável com segurança pela API alvo, até aprovação específica.
- Instalar DLLs/recursos de terceiros ou distribuir ScriptHookVDotNet Enhanced junto do plugin.

## Comportamento observável e critérios de aceite

1. Ride4U aparece como app próprio na Home e não altera a navegação/ciclo do Maze Bank ou da ULSA.
2. O app lista ofertas de veículos novos/usados com modelo, preço, estado e detalhes necessários para decidir.
3. Compra confirmada só é publicada após o commit durável do pagamento aprovado e o registro do veículo na frota do médico; saldo insuficiente, cancelamento ou falha não concede carro nem cobra.
4. Veículo usado mantém o estado de saúde anunciado. Se estiver danificado, o app permite encaminhar para reparo nos termos do catálogo e deixa claro se ele está disponível para uso.
5. Venda exige confirmação, remove somente veículo comprovadamente pertencente ao médico e liquida a quantia acordada pela fonte de pagamento aprovada, sem duplicação.
6. A frota lista veículos próprios, estado, condição, situação de oficina e indicação do ativo; é possível escolher o ativo elegível.
7. Veículo em manutenção não pode ser usado, materializado, recuperado ou ativado antes do término do prazo ingame.
8. Ao fim do prazo ingame, o reparo é aplicado e persistido, e o veículo torna-se elegível para uso/ativação.
9. Loja, Frota e Oficina permitem comprar, usar, vender e reparar com confirmação das transações.
10. A confirmação de reparo aplica uma cobrança única, salva a nova configuração e define prazo de indisponibilidade; cancelamento não altera a configuração nem o saldo.
11. Troca de médico, reinício, reload ou falha de escrita não mistura frotas, duplica compra/venda/débito ou deixa veículo em estado inconsistente.
12. O ciclo de serviço e mudança de veículo ativo não deixa câmera, controles, entidades ou marcadores próprios presos em encerramento/interrupção.

## Checklist de implementação

- [x] Inspecionar `DoctorVehicleStore`, `DoctorVehicleCoordinator`, `NativeDoctorVehicleRuntime`, `DoctorWalletStore`, `PhoneAppRegistry` e as opções da API Enhanced antes de fixar contratos.
- [x] Confirmar e registrar catálogo, preços/fonte de pagamento, compra/entrega, regra de venda, duração, locais e suporte às opções de modificação.
- [x] Definir catálogo v1 com IDs estáveis, modelos permitidos, carros/motos, preço por oferta e condição das usadas.
- [x] Filtrar ofertas com modelos indisponíveis e limitar o catálogo a modelos de rua/motocicletas definidos no manifesto. A validação ingame de cada oferta permanece pendente.
- [x] Registrar Ride4U no catálogo modular do celular com ícone, nome e ciclo de vida próprio.
- [x] Expor serviços/DTOs revogáveis para frota, catálogo, compras, vendas, serviços e modificações; o app não acessa stores ou natives diretamente.
- [x] Implementar compra confirmada, pagamento idempotente Maze Bank e registro pendente recuperável sem spawn automático.
- [x] Ativar veículo comprado pela coordenação de materialização segura já existente, sem duplicar entidade após reload.
- [x] Capturar e exibir saúde do motor e carroceria; persistir modificações enumeradas e configuração compatível com a API atual.
- [x] Implementar venda confirmada, checagem de propriedade/ocupação, crédito idempotente e remoção recuperável.
- [x] Preservar outro veículo elegível ao vender o ativo e impedir a venda do último veículo elegível.
- [x] Mover a entrega e a recuperação do F6 para Buscar e Usar. Em 19/12/2026, `scripts/Build-Plugin.ps1` gerou `artifacts/Enhanced/LumenSante.dll` e `scripts/Validate-Startup.ps1` passou em 437 verificações, incluindo troca, ocupação, entrega em andamento, falha de criação e condição do usado. Motorista e blip aguardam validação no Enhanced.
- [x] Implementar lista da frota, estado, saúde, status de oficina e troca do veículo ativo elegível.
- [x] Implementar pedidos de reparo com prazo ingame persistido e bloqueio do veículo durante o serviço.
- [x] Concluir serviço de forma idempotente após reload/troca de médico e liberar apenas ao atingir o prazo salvo.
- [x] Bloquear Buscar, Usar, recuperação e materialização quando o veículo está em serviço; o app exibe o estado da oficina.
- [x] Mostrar valores de serviço, confirmar ações, cobrar na carteira e aceitar apenas saldo suficiente.
- [x] Coordenar compra, venda, serviço e carteira com comandos idempotentes e retomada dos estados pendentes.
- [x] Revogar callbacks ao fechar app/trocar médico/interromper ou descarregar plugin.
- [x] Integrar a renderização Ride4U ao celular e documentar preços, regras e limitações.

## Validação pelo agente, sem GTA

- [x] Verificar registro único de Ride4U e que Maze Bank/ULSA continuam abrindo e fechando sem regressão.
- [x] Verificar catálogo válido, IDs únicos e rejeição de modelos, preços, condições ou custos inválidos.
- [x] Verificar compra com saldo suficiente, saldo insuficiente, cancelamento, falha de store e repetição do mesmo comando.
- [x] Verificar que transação de compra e propriedade do veículo se recuperam coerentemente após interrupção/reload.
- [x] Verificar estados de veículo novo, usado, danificado, em serviço, reparado, vendido e aposentado.
- [x] Verificar venda de veículo ocupado, desconhecido, de outro médico, ativo e último veículo segundo a regra aprovada.
- [x] Verificar que veículo em serviço não pode ser ativado, chamado, recuperado ou materializado antes do prazo e torna-se elegível depois.
- [x] Verificar que ordem de oficina que atravessa reload/recuo/avanço do relógio não termina cedo nem cobra duas vezes.
- [x] Verificar dados isolados por médico e que callbacks/app não podem escrever após troca de contexto.
- [x] Verificar recuperação de arquivo corrompido, backup, versão futura e escrita falha sem perda da frota/carteira anterior.
- [x] Confirmar build Release Enhanced.
- [x] Executar `scripts/Validate-Startup.ps1` após a implementação: 466 verificações passaram em 19/12/2026.

## Validação ingame, dependente do GTA do usuário

- [ ] Abrir Ride4U na Home; navegar pelas ofertas, detalhes, frota, mecânico e Maze Bank sem foco preso ou saída involuntária do app.
- [ ] Comprar um veículo novo e um usado com saldo suficiente; conferir o modelo e a condição da oferta, o débito no extrato e a entrada na frota.
- [ ] Tentar compra com saldo insuficiente e cancelar outra compra; confirmar ausência de débito e de veículo indevido.
- [ ] Usar Reparar com veículo ativo na oficina e com inativo guardado e confirmar que não pode ser chamado/usado durante o prazo; avançar o relógio naturalmente e conferir reparo e liberação somente ao fim.
- [ ] Confirmar que o F6 não oferece ações de veículo. Na Frota, chamar o ativo com Buscar e conferir motorista, chegada e blip.
- [ ] Usar outro veículo e verificar que o anterior desaparece, o escolhido chega com motorista e o botão muda para Buscar. Repetir com veículo ocupado e durante uma entrega.
- [ ] Vender um veículo desocupado; conferir confirmação, crédito no Maze Bank e remoção da frota. Testar venda recusada para carro ocupado/inelegível.
- [ ] Alternar médicos e recarregar plugin/jogo durante e depois de ordens; confirmar isolamento, prazos e ausência de cobranças duplicadas.
- [ ] Interromper trabalho mecânico sob condições seguras; confirmar cleanup de foco, controles, entidade e marcadores.

## Critério de conclusão

Implementação, build Enhanced e validações executáveis pelo Codex concluídos. A milestone foi encerrada por solicitação explícita do usuário; os itens ingame continuam sem marcação e aguardam confirmação na instalação GTA V Enhanced.

## Evidências

- Ajustes de navegação/localização: `scripts/Build-Plugin.ps1 -Edition Enhanced` passou em 19/12/2026 e gerou `artifacts/Enhanced/LumenSante.dll`; a revisão de código confirmou filtros por categoria, retorno pelo botão direito, limite de 75 m e ciclo de vida dos blips. Os novos comportamentos ainda aguardam validação no jogo.
- `scripts/Validate-Startup.ps1` passou em 466 verificações após acrescentar cobertura das categorias Carros Usados/Carros Novos/Motos e do limite de proximidade. Nenhum teste ingame foi inferido do resultado automatizado.

- Planejamento: coleção e configuração de veículos em `src/LumenSante/Persistence/DoctorVehicleStore.cs`, integração em `src/LumenSante/Runtime/DoctorVehicleCoordinator.cs`/`NativeDoctorVehicleRuntime.cs`, carteira em `src/LumenSante/Persistence/DoctorWalletStore.cs` e apps em `src/LumenSante/Apps/PhoneAppRegistry.cs`.
- Build Enhanced: `scripts/Build-Plugin.ps1 -Edition Enhanced` passou em 19/12/2026 e gerou `artifacts/Enhanced/LumenSante.dll`, com zero avisos e zero erros na última execução.
- `scripts/Validate-Startup.ps1` passou em 466 verificações de startup, persistência, apps, transações Ride4U, filtro do catálogo e entrega a 75 m. A validação ingame permanece pendente; nenhum teste ingame foi inferido dos checks locais.

## Ajustes solicitados em 19/12/2026

### Comportamento e critérios de aceite

13. A Loja filtra o catálogo por Carros Usados, Carros Novos e Motos; a última inclui motos novas e usadas.
14. Buscar/Usar registra a troca de ativo sem despachar motorista quando o veículo existente está a até 75 metros do médico.
15. O botão direito do mouse retorna um nível por vez em modal, telas internas e apps; na Home fecha o telefone.
16. As duas oficinas têm blip de reparo no mapa e minimapa durante uma sessão ativa, com remoção ao sair da sessão ou descarregar o plugin.

### Checklist de implementação

- [x] Classificar cada oferta como carro usado, carro novo ou motocicleta sem incluir motos nas categorias de carros.
- [x] Filtrar a Loja pelas três categorias solicitadas, incluindo ofertas novas e usadas na aba Motos.
- [x] Pular a entrega com motorista e persistir a troca de ativo para veículo existente a até 75 metros.
- [x] Mapear o botão direito para a mesma pilha de retorno de Escape no telefone.
- [x] Criar e limpar blips com ícone de reparo para as duas oficinas no ciclo de vida do médico/plugin.

### Validação pelo agente, sem GTA

- [x] Revisar a classificação dos modelos e confirmar que cada oferta de moto fica somente na aba Motos.
- [x] Revisar o retorno pelo botão direito nos mesmos caminhos de Escape, incluindo modal e navegação interna.
- [x] Confirmar estaticamente que o fluxo de proximidade não inicia entrega e persiste a troca de ativo.
- [x] Confirmar o registro dos blips e o cleanup na troca de sessão e no descarregamento.

### Validação ingame, dependente do GTA do usuário

- [ ] Conferir as três abas da Loja e validar as ofertas listadas em cada categoria.
- [ ] Com um veículo a menos de 75 m, usar Buscar/Usar e confirmar que nenhum motorista é enviado; repetir acima de 75 m e conferir a entrega normal.
- [ ] Pressionar o botão direito em modal, tela interna, raiz do app e Home; confirmar retorno de um nível e fechamento apenas na Home.
- [ ] Conferir os dois blips Ride4U no mapa e minimapa com o médico ativo e seu desaparecimento ao sair da sessão.
