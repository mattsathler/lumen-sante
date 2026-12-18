# Decisão: Ride4U

**Data:** 17/12/2026. **Status:** direção de produto confirmada pelo usuário para planejamento; catálogo, preços, entrega, venda, regras de oficina e locais precisam de decisão antes da implementação.

## Regras confirmadas

- Ride4U é o app próprio do celular para comprar/vender veículos e gerenciar a frota do médico.
- O jogador pode consultar ofertas de usados em condições que podem exigir reparo, comprar e ampliar a frota, vender veículos próprios, encaminhar veículos ao mecânico para reparo ou modificação, trocar o ativo e administrar a coleção.
- O app oferece no celular as mesmas opções e experiência de modificação do Paint'n Spray nativo de GTA V, desenhadas no HUD/layout próprio.
- Qualquer serviço do mecânico causa indisponibilidade do carro até passar tempo no relógio do jogo; o jogador não pode pedir/usá-lo antes disso.
- Os bens são associados ao médico proprietário e não ao protagonista Michael.

## Propostas para implementação

Consultar a [milestone Ride4U](../milestones/planejadas/ride4u.md) para propostas de catálogo e classes, dados de condição, preços/fonte de pagamento, compra/entrega, venda do veículo ativo/último veículo, duração e locais das oficinas, bloqueio durante serviço e suporte a opções que dependam do modo online.

## Relação com decisões anteriores

Esta decisão expande o escopo que `player-vehicle` deixou explicitamente para etapas futuras. Reutiliza a coleção de veículos por médico, o `ActiveVehicleId`, a carteira própria, o app Maze Bank e o registro modular de apps. Não usa dinheiro ou bens de Michael.
