# Decisão: LS Real Estate

**Data:** 17/12/2026. **Status:** direção de produto confirmada pelo usuário para planejamento; formato do portfólio, catálogo, pagamento, efeitos dos móveis, início do médico e regras do sono aguardam decisão.

## Regras confirmadas

- LS Real Estate é o app imobiliário para consultar imóveis à venda, comprar/vender e gerir as propriedades do médico ativo.
- Casas e apartamentos devem ter interior acessível no jogo por teleport na porta e interações com móveis, principalmente cama e chuveiro.
- Dormir é um rabbit hole; o jogador define o horário para acordar.
- Cada propriedade atual do médico ativo mostra blip no mapa e minimapa.
- Um menu developer aberto por F7 cadastra residências ingame com apenas nome, coordenadas da porta, ID do interior e foto da fachada.
- As fichas geradas e fotos são salvas no diretório do plugin para reutilização em releases futuras. Várias residências devem poder referenciar interiores compartilhados.

## Inspeção do piloto do repositório antigo

O piloto foi inspecionado em `lspdfr-lumensante/lumen-sante/Gameplay/NativeResidence.cs`, `Gameplay/DoctorProfiles.cs` e na proposta `Docs/milestones/ideas/vida-fora-do-hospital.md`. `NativeResidence` tem quatro endereços candidatos, dois interiores compartilhados, teleport com fade, tentativas de streaming/colisão, entrada/saída, blip e uma rotina curta em pé. Não foi encontrado fluxo funcional de compra/venda/portfólio nem interação de cama/chuveiro/horário de despertar. As coordenadas não estavam calibradas, a implementação depende de RPH e sua validação no Legacy era incompleta. Portanto, é referência histórica e comportamental, não base de código aprovada para Character Selection/Enhanced.

## Ferramenta developer de residências

F7 abre o menu developer. O cadastro ingame produz uma ficha portável contendo nome, coordenadas da porta, ID do interior e foto da fachada, gravada com a imagem na pasta de dados do plugin para revisão e incorporação em releases. As residências podem compartilhar um layout/interior, cujos pontos internos e interações de móveis são definidos uma única vez. O detalhe de captura da imagem e a interpretação portável do ID de interior serão qualificados no Enhanced, conforme a [milestone](../milestones/planejadas/ls-real-estate.md).

## Propostas e limites

Portfólio com múltiplas propriedades por médico e principal opcional; usar Maze Bank para compra/venda; requalificar os quatro endereços candidatos; interagir na porta a pé; tomar banho como cena cancelável; dormir até a próxima ocorrência da hora escolhida; preservar o spawn atual nesta etapa. A implementação developer precisa decidir se o F7 exige modo developer e como mapear o ID do interior para um layout reutilizável. As escolhas abertas e validações estão na [milestone LS Real Estate](../milestones/planejadas/ls-real-estate.md).

Os interiores dependem de validação ingame no GTA V Enhanced. O código antigo RPH não deve ser copiado diretamente nem usado como prova de compatibilidade.
