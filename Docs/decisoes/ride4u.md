# Decisão: Ride4U

**Data:** 19/12/2026. **Status:** milestone encerrada por solicitação do usuário; validação ingame ainda pendente nos cenários marcados na milestone.

## Regras confirmadas

- A Loja separa ofertas em Carros Usados, Carros Novos e Motos; a aba Motos inclui motocicletas novas e usadas.
- Buscar ou Usar não despacha motorista quando o veículo escolhido já estiver a até 75 metros do médico; a troca da frota continua sendo registrada.
- Os pontos configurados das oficinas usam blip de reparo no mapa e no minimapa durante a sessão ativa do médico; são removidos ao encerrar a sessão ou descarregar o plugin.

- Ride4U é o app próprio do celular para comprar/vender veículos e gerenciar a frota do médico.
- O jogador pode consultar ofertas de usados em condições que podem exigir reparo, comprar e ampliar a frota, vender veículos próprios, encaminhar veículos ao mecânico para reparo, trocar o ativo e administrar a coleção.
- A aba Modificar está suspensa. A navegação reúne Loja, Frota e Oficina.
- Qualquer serviço do mecânico causa indisponibilidade do carro até passar tempo no relógio do jogo; o jogador não pode pedir/usá-lo antes disso.
- Os bens são associados ao médico proprietário e não ao protagonista Michael.

## Regras fechadas

- O catálogo inicial contém carros de rua e motocicletas. Aeronaves, barcos e veículos especiais ficam fora.
- O Maze Bank do médico paga compras e serviços; vendas creditam essa mesma conta. A conta não pode ficar negativa.
- A compra entra na frota sem materializar o veículo. O ativo só pode ser vendido se outro veículo elegível permanecer; a frota nunca pode ficar sem um veículo elegível.
- Ofertas usadas mostram saúde do motor e carroceria. O veículo pode ser dirigido enquanto ainda funcionar; caso contrário, precisa de reparo.
- A rede fictícia Ride4U tem atendimento presencial em Los Santos e Sandy Shores e serviço remoto agendado pelo app. O carro fica indisponível e retorna ao local salvo quando o prazo termina.
- Reparos levam de 1 a 6 horas ingame. A cobrança ocorre ao iniciar o serviço; uma interrupção reembolsável devolve o valor.
- Reparar usa atendimento presencial para o veículo ativo e remoto para os demais, inclusive os que ainda não saíram da frota.
- Os preços são definidos por entrada de catálogo, sem faixa geral. A revenda usa um valor fixo por modelo ajustado pela condição; modificações não aumentam o crédito de venda.
- A implementação inicial usa $250 por reparo. A revenda considera 40% do preço novo do modelo, ajustado pela média da saúde do motor e carroceria.

Os pontos de oficina configurados como candidatos são La Mesa, em Los Santos, e East Joshua Road, em Sandy Shores. A posição e o raio precisam de confirmação no jogo. A [milestone Ride4U](../milestones/em-andamento/ride4u.md) registra a implementação e as pendências de validação.

## Relação com decisões anteriores

Esta decisão expande o escopo que `player-vehicle` deixou explicitamente para etapas futuras. Reutiliza a coleção de veículos por médico, o `ActiveVehicleId`, a carteira própria, o app Maze Bank e o registro modular de apps. Não usa dinheiro ou bens de Michael.
- Na Frota, Buscar chama o ativo com motorista e Usar guarda o atual e chama o escolhido. A chamada e a recuperação saem do menu de médicos do F6.
