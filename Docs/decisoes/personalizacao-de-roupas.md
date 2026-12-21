# Personalização de roupas dos médicos

**Data:** 12/12/2026. **Status:** decisão de produto informada pelo usuário.

## Decisão

O Lumen Santé terá um menu próprio de personalização de roupas, com experiência semelhante à do EUP. O jogador poderá montar e gerenciar roupas dos médicos criados no plugin. A interface deve seguir a identidade visual do Lumen Santé e permitir prévia antes de salvar.

Em 20/12/2026, o usuário incluiu no app planejado [Los Santos Health Program (LSHP)](../milestones/planejadas/lshp.md) a configuração dos uniformes de Enfermeiros, Médicos e Cirurgiões. O app reutiliza o mesmo menu de roupas da edição de personagem. Os padrões vêm nos arquivos do plugin, e as alterações do jogador são persistidas em arquivos próprios e permanentes. A edição do uniforme da equipe não altera a roupa do médico jogável.

## Referência no projeto anterior

O repositório `lspdfr-lumensante` já contém uma base a avaliar:

- `Interface/DoctorMenu.cs`: criação, edição, seleção e exclusão de outfits por perfil, além da distinção entre roupa de plantão e casual.
- `Gameplay/DoctorProfiles.cs`: roupas vinculadas ao médico, com nome, ID, peças, texturas, paletas e acessórios; limite antigo de 20 outfits por perfil.
- `Interface/UniformMenu.cs`: editor de uniformes padrão da equipe com personagem de prévia e câmera separada.
- `Gameplay/DoctorAppearance.cs`: captura e aplicação da aparência e das peças.

Esses arquivos dependem de RAGE Plugin Hook e RAGENativeUI. São referência de comportamento e dados, não código aprovado para cópia direta. O limite de 20 roupas também não é automaticamente requisito da nova versão.

## A definir

- Quais peças e acessórios estarão disponíveis no Enhanced e como lidar com variações de modelo.
- Quais componentes e modelos de uniforme cada categoria da equipe poderá usar e quantos presets padrão virão para cada categoria.
- Como o editor compartilhado apresenta a prévia sem alterar o perfil do médico jogável e como os sistemas aplicam cada configuração à equipe.
- Onde o jogador abre o editor das roupas do médico jogável, como funciona a prévia e quando a roupa é aplicada.
- Esquema e locais exatos dos arquivos de uniformes padrão e dos dados permanentes editáveis pelo jogador; migração de roupas do projeto anterior permanece opcional e precisa de decisão específica.
