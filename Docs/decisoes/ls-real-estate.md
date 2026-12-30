# Decisão: LS Real Estate

**Carimbo de prontidão:** PRONTA-PARA-DESENVOLVER — refino concluído em 2026-12-29.

## Direção de produto confirmada

- LS Real Estate é o app imobiliário para o médico ativo consultar, comprar, vender e gerir propriedades.
- Cada propriedade deve ter interior acessível pela porta, interação com a cama e blip no mapa/minimapa enquanto o dono estiver ativo.
- Dormir é um rabbit hole e o jogador escolhe a hora de despertar.
- F7 abre uma ferramenta developer para cadastrar uma residência ingame com nome, coordenadas/heading da porta, ID do interior e foto da fachada.
- Ficha e foto ficam no diretório de dados do plugin em pacote reutilizável por releases. Residências podem compartilhar um layout interno.

## Inspeção do piloto histórico

Foram lidos `lspdfr-lumensante/lumen-sante/Gameplay/NativeResidence.cs`, `Gameplay/DoctorProfiles.cs` e `Docs/milestones/ideas/vida-fora-do-hospital.md`. O piloto contém quatro endereços candidatos, dois interiores compartilhados, fluxo experimental de entrada/saída, tentativa de streaming/colisão e blip. Não contém compra/venda ou portfólio funcional nem interação funcional de cama/chuveiro e horário de sono. Depende de RAGE Plugin Hook e os pontos não foram calibrados no Enhanced.

O material serve para referência de comportamento e pesquisa de endereços. Não copiar sua implementação para ScriptHookVDotNet Enhanced e não tratar os quatro candidatos como interiores aprovados.

## Decisões técnicas de refinamento — 29/12/2026

### Identidade e dados

- `InteriorId` é um ID lógico e estável de layout do plugin. Handles e IDs nativos de runtime não entram no pacote portável.
- O pacote gerado pelo F7 contém os quatro dados residenciais preenchidos pelo developer. Versão do esquema e caminhos relativos são metadados de formato. Um ID estável gerado pelo plugin identifica a ficha, independente do nome, e a imagem fica em caminho relativo.
- Pontos internos de chegada/saída e móveis ficam no registro do layout compartilhado, não duplicados nas fichas de endereço.
- Preços, revenda, tipo, região, descrição e disponibilidade pertencem ao catálogo de ofertas da release, fora do pacote de quatro dados do F7.
- Portfólio e catálogo ficam em stores separados do `CharacterProfile`. A posse associa o ID da residência ao ID persistente do médico.
- A oferta é calculada por médico: a compra em um perfil não remove a mesma residência do catálogo de outro perfil; vender torna a oferta disponível novamente nesse perfil.
- O `CharacterProfile` atual não possui `ResidenceId`. Não haverá migração de saves do repositório antigo; a milestone parte do store atual e mantém os perfis existentes intactos.

### Serviços e runtime

- O app será registrado no `PhoneAppRegistry`; suas ações usarão serviço residencial revogável ao fechar o app ou trocar o médico.

- O runtime de residência e os stores mantêm responsabilidades distintas. O runtime controla teleport, streaming, interação, sono e blips. Os stores validam e gravam definições e propriedade.
- A captura de fachada ficará atrás de um serviço isolado. A proposta técnica é capturar o retângulo cliente da janela ativa do jogo após fechar o menu developer usando `System.Drawing.Graphics.CopyFromScreen`, validar o PNG e gravar pacote+imagem sem estado parcial. A integração precisa ser confirmada no Enhanced.

## Regras aprovadas em 29/12/2026

O usuário aprovou o conjunto proposto e multiplicou os quatro preços por dez. Cada médico começa sem imóveis e pode comprar todos. A principal é opcional, aparece destacada e perde a marca ao ser vendida. O spawn permanece igual.

| Região | Compra em GTA$ | Revenda em GTA$ |
|---|---:|---:|
| Sandy Shores | 50.000 | 40.000 |
| Grapeseed | 80.000 | 64.000 |
| Paleto Bay | 120.000 | 96.000 |
| Los Santos | 250.000 | 200.000 |

O Maze Bank credita 80% do preço pago. Os quatro endereços precisam de validação no jogo. F7 está disponível em todas as instalações. O [banho residencial](../arquitetura/banho-residencial.md) usa a porta do box carregada no interior e aguarda validação visual. Fora do plantão, dormir usa fade até a próxima ocorrência de HH:mm. Horário igual ou anterior avança ao dia seguinte. O despertar imediato não cria compromisso futuro na Agenda.

A posse é reconstruída dos lançamentos imobiliários ordenados do Maze Bank por médico e ID de imóvel. Isso substitui a intenção pendente em arquivo separado e permite confirmar posse e saldo na mesma gravação atômica. A marca de principal referencia a aquisição específica.

## Limites

O código RPH não é fonte de implementação nem evidência de compatibilidade. Endereços, interiores, colisão, teleport, cena, blips, relógio e captura de imagem dependem de validação no GTA V Enhanced. A decisão e o plano completo ficam na [milestone LS Real Estate](../milestones/em-andamento/ls-real-estate.md).

Em 30/12/2026 o usuário pediu marcadores de venda para imóveis publicados que o médico ainda não possui. A regra anterior de mostrar só o portfólio foi substituída. O mapa principal distingue oferta e propriedade, o minimapa continua com as residências próprias e só o proprietário pode entrar pela rua. Usar as duas imagens fornecidas pelo usuário no atalho e no cabeçalho.
