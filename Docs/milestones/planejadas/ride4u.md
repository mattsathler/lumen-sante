# Ride4U

**Status:** planejada. Escopo inicial informado pelo usuário em 17/12/2026. Catálogo, preços, fonte dos pagamentos, entrega de compras, política de venda, locais e duração de serviço são propostas a confirmar durante a implementação.

## Objetivo

Adicionar Ride4U à Home do celular do médico para comprar veículos, vender veículos próprios, consultar veículos usados em diferentes condições, encaminhar veículos para reparo/modificação, trocar o veículo ativo e gerenciar a frota. A personalização no celular deve oferecer a experiência e as opções do Paint'n Spray de GTA V dentro do layout próprio do app. Todo serviço mecânico torna o veículo indisponível até passar tempo no relógio do jogo.

## Dependências

- [player-vehicle](../concluidas/player-vehicle.md): coleção persistente de veículos por médico, ID estável por veículo, propriedade comprovável, modificações persistidas, estados de dano e veículo ativo.
- [player-cellphone](../concluidas/player-cellphone.md): telefone 2D, registro modular, entrada, navegação e ciclo de vida de apps.
- [Carteira e interfaces próprias](../../decisoes/carteira-e-interfaces-proprias.md) e [Maze Bank](../concluidas/player-cellphone.md): saldo persistente e histórico financeiro por médico.
- [Plano de integração de veículo/celular](../../arquitetura/veiculo-e-celular-do-jogador.md): limites entre UI, serviços, persistência, runtime e carteira.

## Escopo confirmado

- Adicionar um app de compra e venda de veículos chamado Ride4U.
- Permitir comprar veículos, ampliar a frota, vender veículos próprios e consultar veículos usados, incluindo unidades em condições que precisam de reparo.
- Permitir enviar veículos ao mecânico para reparos ou modificações, trocar qual veículo é o ativo e gerenciar a frota pelo app.
- Fazer as modificações no celular, sem abrir o menu nativo do mod shop. O app mantém HUD/layout próprios, mas oferece a mesma experiência e opções do Paint'n Spray nativo do GTA V.
- Qualquer trabalho mecânico impede solicitar/usar novamente o veículo até que passe o tempo ingame definido para o serviço.

## Propostas para fechar antes da implementação

| Tema | Proposta inicial | Questão em aberto |
|---|---|---|
| Catálogo | Catálogo finito, versionado e data-driven, separado entre novos e usados; incluir vários tipos de veículos de trânsito suportados, excluindo aeronaves/barcos/especiais até aprovação. | Quais classes/modelos devem estar à venda na primeira versão? |
| Veículos usados | Cada oferta usada exibe preço, modelo, estado mecânico/visual suportado e lista do que precisa de reparo; condição e valor variam por oferta. | Quais estados e defeitos precisam aparecer para o jogador? |
| Preços e carteira | Definir preços e custos no catálogo. Proposta: pagar compras/serviços pela carteira própria do médico no Maze Bank e creditar vendas nessa mesma conta, impedindo saldo negativo. | Confirmar a fonte do pagamento e a faixa de compra, venda, reparo e modificação. O valor da venda deve considerar condição e modificações? |
| Compra/entrega | Após compra confirmada, persistir propriedade antes de materializar; oferecer entrega em vaga segura próxima por motorista, usando o fluxo já existente, ou deixar o veículo em local indicado. | O veículo comprado deve ser entregue ao jogador, aparecer em vaga da cidade ou ser enviado a uma garagem? |
| Venda | Exigir confirmação, impedir venda do veículo ocupado/em uso, creditar uma vez e remover/aposentar a propriedade após commit financeiro. | O veículo ativo pode ser vendido se houver outro veículo? O médico precisa manter ao menos um carro? |
| Tempo de oficina | Ordens têm duração variável em horas do relógio do jogo, especificada antes de confirmar; armazenar ordem e prazo em disco, sem avançar o relógio automaticamente. | Qual duração mínima/máxima para reparo e para cada classe de modificação? |
| Interrupção e uso | Colocar o veículo em estado `InService`, bloqueando spawn, recuperação, troca para ativo e ações do veículo até o prazo terminar; completar/aplicar alterações ao reentrar no mundo quando o prazo já passou. | O carro deve ficar indisponível durante todo o serviço, inclusive se o jogador não estiver usando a oficina? A regra descrita sugere que sim. |
| Mod shop | Carregar categorias e opções disponíveis pelo veículo e expor seleção, prévia e preço no layout Ride4U; confirmar compra da modificação antes de gravar. | Confirmar como tratar itens que dependem de desbloqueios/desafios do GTA Online ou não estão disponíveis no modo história. |
| Oficinas | Usar uma rede de mecânicos ficcional acessível pelo app, escolhendo oficina por oferta e tipo de serviço. | Quais nomes/locais dos mecânicos e o envio é remoto ou exige levar o veículo a um ponto físico? |
| Carros em reparo | Ofertas usadas podem ser compradas no estado anunciado e enviadas para reparo; o reparo pago e a indisponibilidade aplicam-se igualmente a qualquer veículo próprio enviado. | O jogador pode usar um veículo recém-comprado danificado antes de consertá-lo? |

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
8. Ao fim do prazo ingame, o reparo/modificação é aplicado e persistido, e o veículo torna-se elegível para uso/ativação.
9. O app mostra categorias/opções de modificação suportadas pelo veículo equivalentes às do Paint'n Spray do modo história, incluindo custos e prévia no contexto do app, sem abrir a UI nativa.
10. A confirmação de reparo/modificação aplica uma cobrança única, salva a nova configuração e define prazo de indisponibilidade; cancelamento não altera a configuração nem o saldo.
11. Troca de médico, reinício, reload ou falha de escrita não mistura frotas, duplica compra/venda/débito ou deixa veículo em estado inconsistente.
12. O ciclo de serviço e mudança de veículo ativo não deixa câmera, controles, entidades ou marcadores próprios presos em encerramento/interrupção.

## Checklist de implementação

- [ ] Inspecionar `DoctorVehicleStore`, `DoctorVehicleCoordinator`, `NativeDoctorVehicleRuntime`, `DoctorWalletStore`, `PhoneAppRegistry` e as opções reais da API Enhanced antes de fixar contratos.
- [ ] Confirmar e registrar catálogo, preços/fonte de pagamento, compra/entrega, regra de venda, duração de oficina, locais e suporte às opções de modificação antes de implementar esses detalhes.
- [ ] Definir catálogo versionado de ofertas com IDs, modelos permitidos, classe, preço, condição usada e reparos necessários.
- [ ] Validar todos os modelos no modo história e apresentar fallback seguro para modelo indisponível/veículo não suportado.
- [ ] Registrar Ride4U no catálogo modular do celular com ícone, nome e ciclo de vida próprio.
- [ ] Expor ao app serviços/DTOs revogáveis para frota, catálogo, ofertas, preços, compras, vendas, serviços e modificações; não permitir acesso direto a stores/natives pelo app.
- [ ] Implementar compra com confirmação, pagamento idempotente pela fonte aprovada e registro persistente do veículo sem estado parcial.
- [ ] Integrar compra de veículo à materialização/entrega segura e impedir veículos duplicados após reload/falha de spawn.
- [ ] Implementar captura e exibição de saúde, dano e modificações que a API atual consegue restaurar, distinguindo claramente campos não persistidos.
- [ ] Implementar venda com confirmação, checagem de propriedade e ocupação, liquidação idempotente pela fonte aprovada e aposentadoria/remoção durável do veículo.
- [ ] Preservar pelo menos um veículo próprio e válido, se essa regra for confirmada, impedindo venda que deixe a frota sem carro.
- [ ] Implementar lista da frota, estado de saúde/oficina e troca do veículo ativo apenas para veículos elegíveis.
- [ ] Implementar pedidos de reparo e modificação com duração de relógio de jogo persistida e bloqueio do veículo até o prazo terminar.
- [ ] Aplicar fim de serviço de forma idempotente após reload, troca de médico ou mudança do relógio, sem liberar antes do prazo.
- [ ] Bloquear chamada F6, recuperação e materialização do veículo em serviço, com retorno informativo ao jogador.
- [ ] Implementar editor de modificação no celular cobrindo as opções de Paint'n Spray suportadas no modo história pelo veículo atual.
- [ ] Implementar prévia temporária de pintura/modificação que possa ser cancelada sem alterar o registro persistente.
- [ ] Calcular e mostrar preço total, validar saldo e só persistir a nova modificação após confirmação e débito bem-sucedido.
- [ ] Garantir que o preço/lista de opções respeite compatibilidade e limites por modelo e não mostre opções inválidas.
- [ ] Implementar coordenação de escrita entre carteira e loja/veículo, com comandos idempotentes e recuperação de transações parciais.
- [ ] Limpar previews, foco, entidades/blips e callbacks em fechar app, trocar médico, interrupção, unload e exceções.
- [ ] Atualizar renderização/layout do celular e instruções de uso e persistência.

## Validação pelo agente, sem GTA

- [ ] Verificar registro único de Ride4U e que Maze Bank/ULSA continuam abrindo e fechando sem regressão.
- [ ] Verificar catálogo válido, IDs únicos e rejeição de modelos, preços, condições ou custos inválidos.
- [ ] Verificar compra com saldo suficiente, saldo insuficiente, cancelamento, falha de store e repetição do mesmo comando.
- [ ] Verificar que transação de compra e propriedade do veículo se recuperam coerentemente após interrupção/reload.
- [ ] Verificar estados de veículo novo, usado, danificado, em serviço, reparado, vendido e aposentado.
- [ ] Verificar venda de veículo ocupado, desconhecido, de outro médico, ativo e último veículo segundo a regra aprovada.
- [ ] Verificar que veículo em serviço não pode ser ativado, chamado, recuperado ou materializado antes do prazo e torna-se elegível depois.
- [ ] Verificar que ordem de oficina que atravessa reload/recuo/avanço do relógio não termina cedo nem aplica modificação duas vezes.
- [ ] Verificar prévia cancelada sem mudança persistente e modificação confirmada com débito, configuração e prazo consistentes.
- [ ] Verificar cobertura de todas as categorias/opções de modificação liberadas no contrato para modelos de amostra das classes suportadas.
- [ ] Verificar dados isolados por médico e que callbacks/app não podem escrever após troca de contexto.
- [ ] Verificar recuperação de arquivo corrompido, backup, versão futura e escrita falha sem perda da frota/carteira anterior.
- [ ] Confirmar build Release Enhanced e executar `scripts/Validate-Startup.ps1` após a implementação.

## Validação ingame, dependente do GTA do usuário

- [ ] Abrir Ride4U na Home; navegar pelas ofertas, detalhes, frota, mecânico e Maze Bank sem foco preso ou saída involuntária do app.
- [ ] Comprar um veículo novo e um usado com saldo suficiente; conferir o modelo e a condição da oferta, o débito no extrato e a entrada na frota.
- [ ] Tentar compra com saldo insuficiente e cancelar outra compra; confirmar ausência de débito e de veículo indevido.
- [ ] Enviar veículo danificado para reparo e confirmar que não pode ser chamado/usado durante o prazo; avançar o relógio naturalmente e conferir reparo e liberação somente ao fim.
- [ ] Abrir as categorias de modificação no app e comparar opções/preços disponíveis com o Paint'n Spray nativo para o mesmo modelo.
- [ ] Testar prévia, cancelamento e confirmação de pintura/modificações; conferir visual após o prazo, persistência e extrato.
- [ ] Trocar o veículo ativo entre dois veículos elegíveis e conferir carro, blip, F6 e estado no app.
- [ ] Vender um veículo desocupado; conferir confirmação, crédito no Maze Bank e remoção da frota. Testar venda recusada para carro ocupado/inelegível.
- [ ] Alternar médicos e recarregar plugin/jogo durante e depois de ordens; confirmar isolamento, prazos e ausência de cobranças duplicadas.
- [ ] Interromper preview e trabalho mecânico sob condições seguras; confirmar cleanup de foco, controles, entidade e recursos de modificação.

## Critério de conclusão

Todos os itens de implementação e validação sem GTA devem ter evidência registrada e o build Enhanced deve passar. Os itens ingame só podem ser marcados após confirmação do usuário na instalação GTA V Enhanced. Uma verificação local das opções disponíveis não demonstra que a UI substitui corretamente o Paint'n Spray no Enhanced.

## Evidências

- Planejamento: coleção e configuração de veículos em `src/LumenSante/Persistence/DoctorVehicleStore.cs`, integração em `src/LumenSante/Runtime/DoctorVehicleCoordinator.cs`/`NativeDoctorVehicleRuntime.cs`, carteira em `src/LumenSante/Persistence/DoctorWalletStore.cs` e apps em `src/LumenSante/Apps/PhoneAppRegistry.cs`.
- Build, checks sem GTA e validação ingame: pendentes de implementação.
