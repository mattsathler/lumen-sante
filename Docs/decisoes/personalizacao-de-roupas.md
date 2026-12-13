# Personalização de roupas dos médicos

**Data:** 12/12/2026. **Status:** decisão de produto informada pelo usuário.

## Decisão

O Lumen Santé terá um menu próprio de personalização de roupas, com experiência semelhante à do EUP. O jogador poderá montar e gerenciar roupas dos médicos criados no plugin. A interface deve seguir a identidade visual do Lumen Santé e permitir prévia antes de salvar.

## Referência no projeto anterior

O repositório `lspdfr-lumensante` já contém uma base a avaliar:

- `Interface/DoctorMenu.cs`: criação, edição, seleção e exclusão de outfits por perfil, além da distinção entre roupa de plantão e casual.
- `Gameplay/DoctorProfiles.cs`: roupas vinculadas ao médico, com nome, ID, peças, texturas, paletas e acessórios; limite antigo de 20 outfits por perfil.
- `Interface/UniformMenu.cs`: editor de uniformes padrão da equipe com personagem de prévia e câmera separada.
- `Gameplay/DoctorAppearance.cs`: captura e aplicação da aparência e das peças.

Esses arquivos dependem de RAGE Plugin Hook e RAGENativeUI. São referência de comportamento e dados, não código aprovado para cópia direta. O limite de 20 roupas também não é automaticamente requisito da nova versão.

## A definir

- Quais peças e acessórios estarão disponíveis no Enhanced e como lidar com variações de modelo.
- Se haverá roupas padrão por especialização, roupas da equipe NPC e regras de uso no plantão.
- Onde o jogador abre o editor, como funciona a prévia e quando a roupa é aplicada.
- Formato de persistência e migração opcional de roupas do projeto anterior.
