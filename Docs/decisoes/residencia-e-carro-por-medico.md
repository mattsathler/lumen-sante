# Residência e carro particular por médico

**Data:** 12/12/2026. **Status:** decisão de produto informada pelo usuário.

## Decisão

Cada médico jogável terá sua própria residência e seu próprio carro particular. Esses bens pertencem ao perfil do médico e acompanham a continuidade da sua vida fora do hospital. O projeto anterior serve como ponto de partida para reutilização e aprofundamento, após inspeção e adaptação ao GTA V Enhanced sem RAGE Plugin Hook.

## Base encontrada no projeto anterior

- `Gameplay/DoctorProfiles.cs` identifica cada médico por GUID e já armazena um `ResidenceId` no perfil.
- `Gameplay/NativeResidence.cs` contém quatro endereços candidatos, entrada e saída, blip, carregamento de interior e lógica de início em casa. A documentação antiga classifica a implementação como experimental, com validação no jogo incompleta.
- `Docs/milestones/ideas/vida-fora-do-hospital.md` descreve persistência e estados de um carro por GUID, mas o veículo aparece como proposta para um ciclo posterior. Não encontrei nessa referência um sistema de carro particular já implementado.

Reaproveitar o modelo de dados, endereços e comportamento onde forem compatíveis. Coordenadas de interiores, streaming, colisão e disponibilidade de modelos precisam ser validados no Enhanced. O código antigo depende de RPH e não deve ser copiado sem adaptação.

## Consequências para o produto

- A seleção de médico deve carregar a residência e o carro daquele perfil, sem misturar bens de outros médicos nem alterar os veículos dos protagonistas do modo história.
- A residência pode servir como ponto de partida e contexto para convocações fora do expediente.
- O carro precisa manter identidade e estado entre sessões, inclusive quando estiver guardado, em uso ou indisponível.

## A definir

- Compra/troca de veículos e residências, garagem e compartilhamento de endereços continuam futuros. O primeiro Blista gratuito, ponto inicial próximo do médico e recuperação gratuita no F6 em ponto seguro fixo foram definidos em 13/12/2026; ver [decisão de veículo e celular](veiculo-e-celular-do-jogador.md) e [milestone player-vehicle](../milestones/concluidas/player-vehicle.md).
- As coordenadas concretas de spawn/recuperação e a estratégia de streaming precisam de validação técnica no Enhanced.
- Política de troca de médico durante a sessão, especialmente quando o personagem está em casa ou no carro.
- Validação dos quatro imóveis no Enhanced.
