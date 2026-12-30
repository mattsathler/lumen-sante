# LS Real Estate

**Carimbo de entrega:** ENTREGUE — aceite do usuário em 2026-12-30.

Estado em 30/12/2026 — concluída por solicitação do usuário. O aceite inclui o checklist no Legacy. As evidências históricas abaixo não representam testes adicionais no Enhanced.

Trabalho na branch `milestone/ls-real-estate`, base `main` em `3b7dd5e6adc21346218b417e498bbf06c37fd089`.

**Carimbo de prontidão:** PRONTA-PARA-DESENVOLVER — refino concluído em 2026-12-30.

## Objetivo

Adicionar LS Real Estate ao celular para consultar ofertas, comprar e vender imóveis e gerir as residências do médico ativo. Cada imóvel comprado deve permitir acesso seguro ao interior e à interação com a cama. O médico ativo deve ter blips para suas propriedades. O jogador escolhe o horário de despertar ao dormir.

## Dependências

- Character Selection fornece o ID estável do médico ativo e notifica troca ou exclusão de perfil.
- player-cellphone fornece Home, registro modular de apps, renderização, navegação, diálogo de confirmação e ciclo de vida.
- CharacterProvider e DoctorWalletStore dão acesso à carteira por médico e a lançamentos com chave idempotente.
- O coordenador residencial registra os blips em `StoryBlipVisibility` e chama `Unregister` antes de excluir cada marcador.
- ScriptHookVDotNet Enhanced API v3 e GTA V Enhanced fornecem as operações de teleport, streaming, colisão, cena, animação e relógio. Cada interior e native precisa ser validado no jogo.

## Inspeção do piloto histórico

Foram inspecionados `lspdfr-lumensante/lumen-sante/Gameplay/NativeResidence.cs`, `Gameplay/DoctorProfiles.cs` e `Docs/milestones/ideas/vida-fora-do-hospital.md`.

- O piloto enumera quatro candidatos (Sandy Shores, Grapeseed, Paleto Bay e Los Santos), dois interiores compartilhados, entrada e saída com teleport, tentativa de streaming/colisão e um blip.
- Não foram encontrados compra, venda, portfólio funcional, interação funcional de cama/chuveiro nem escolha de horário para acordar.
- Os endereços são candidatos sem calibração no Enhanced. O protótipo depende de RAGE Plugin Hook e não comprova compatibilidade nesta versão.
- `CharacterProfile` e `CharacterProfileStore` atuais não contêm `ResidenceId` nem dados de residência.

O piloto permanece referência histórica de comportamento. Não copiar sua implementação RPH nem migrar seus dados para o modelo atual. A nova implementação usa os IDs persistentes de médico que já existem e qualifica todos os pontos no Enhanced.

## Escopo confirmado

- Registrar LS Real Estate como app próprio no celular do médico.
- Apresentar imóveis disponíveis e permitir comprar, vender e gerir imóveis próprios pelo app.
- Permitir entrada pela porta e saída segura do interior.
- Permitir dormir junto à cama.
- Fazer o sono como rabbit hole, com hora de despertar escolhida pelo jogador.
- Exibir ofertas disponíveis no mapa e propriedades do médico ativo no mapa e minimapa. Usar as logos fornecidas no atalho e cabeçalho.
- Usar F7 para abrir a ferramenta developer de cadastro residencial e manter a leitura atual de coordenadas/heading acessível nela.
- Gerar uma ficha residencial com quatro dados preenchidos pelo developer: nome, coordenadas/heading da porta, ID do interior e foto da fachada.
- Salvar ficha e foto no diretório de dados do plugin em formato versionado e reutilizável por releases.
- Permitir que várias residências usem um layout interno compartilhado.

## Regras aprovadas em 29/12/2026

O usuário aprovou o conjunto proposto e multiplicou os quatro preços por dez. Cada médico começa sem imóveis e pode comprar todos. A principal é opcional, aparece destacada e perde a marca ao ser vendida. O spawn permanece igual.

| Região | Compra em GTA$ | Revenda em GTA$ |
|---|---:|---:|
| Sandy Shores | 50.000 | 40.000 |
| Grapeseed | 80.000 | 64.000 |
| Paleto Bay | 120.000 | 96.000 |
| Los Santos | 250.000 | 200.000 |

O Maze Bank credita 80% do preço pago. Os quatro endereços precisam de validação no jogo. F7 está disponível em todas as instalações. O [banho residencial](../../arquitetura/banho-residencial.md) usa a porta do box carregada no interior e aguarda validação visual. Fora do plantão, dormir usa fade até a próxima ocorrência de HH:mm. Horário igual ou anterior avança ao dia seguinte. O despertar imediato não cria compromisso futuro na Agenda.

A posse é reconstruída dos lançamentos imobiliários ordenados do Maze Bank por médico e ID de imóvel. Isso substitui a intenção pendente em arquivo separado e permite confirmar posse e saldo na mesma gravação atômica. A marca de principal referencia a aquisição específica.

## Fora do escopo

Aluguel, financiamento, garagem, decoração livre, edição de plantas, importação de saves RPH e dependências de conteúdo exclusivo do Online ou de mods de interiores.

## Plano arquitetural para implementação

### Dados de residência e release

- A chave `InteriorId` será um ID lógico e estável de layout mantido pelo plugin, como `apartment_standard_01`. IDs/handles nativos de runtime não são portáveis entre sessões nem apropriados para o pacote de conteúdo.
- O pacote developer guarda somente os quatro dados residenciais acordados, mais versão de esquema e caminhos relativos necessários à leitura. Um ID estável gerado pelo plugin identifica a ficha sem depender do nome editável; a imagem fica em `facades/<residence-id>.png`.
- Dados do imóvel e do layout ficam separados. O layout identificado por `InteriorId` guarda pontos calibrados internos de chegada/saída e cama e os dados estritamente necessários para preparar o interior.
- Preços, valor de revenda, tipo, região, descrição e disponibilidade pertencem aos dados de oferta do catálogo da release, separados da ficha gerada pelo F7.
- Exportações developer ficam sob `BaseDirectory/LumenSante/real-estate/exports`. O catálogo que acompanha o plugin fica sob seus assets. Uma exportação é revisada e incorporada explicitamente à release; o save não depende da instalação que a gerou.
- A captura de fachada será isolada por um serviço de captura. A primeira implementação pode usar `System.Drawing.Graphics.CopyFromScreen` sobre o retângulo cliente da janela ativa do jogo, depois de fechar o menu e aguardar uma contagem breve. A captura deve falhar sem gravar ficha parcial se o jogo não estiver em primeiro plano ou se o PNG não puder ser validado. Confirmar a captura no Enhanced.

### Persistência e transações

- Implementar stores separados em `src/LumenSante/Persistence`: catálogo/pacotes portáveis e portfólio dos médicos. Não adicionar residência ao contrato público `CharacterProfile`.
- O portfólio associa IDs de residência ao ID estável do médico. A principal é opcional.
- A disponibilidade de uma oferta é avaliada dentro do portfólio do médico. A compra por um médico não remove a oferta dos demais perfis; a venda torna a mesma oferta disponível novamente para esse perfil.
- Validar versão, IDs, coordenadas finitas, preço, caminho relativo, integridade de imagem, duplicatas e referência a layouts. Arquivo inválido ou versão futura deve bloquear gravação sem sobrescrever o original, seguindo os stores existentes.



### App e sessão de médico

- Registrar o app no `PhoneAppRegistry` e implementar sua UI em `src/LumenSante/Apps/RealEstate` e `src/LumenSante/Interface/Phone/RealEstate`.
- O app recebe um serviço residencial com escopo para o médico ativo por `PhoneAppContext`, seguindo o padrão de serviços de Ride4U e notificações. `Close`/`Dispose`, troca de médico e unload revogam as ações retidas.
- O app apresenta catálogo, detalhe, confirmação de compra/venda e portfólio. Cada ação valida novamente ID do médico, oferta e estado atual antes de gravar.
- A carteira é fornecida por CharacterProvider. Transações usam descrições e origem próprias para aparecer no extrato do Maze Bank.

### Runtime do mundo

- Um coordenador de residências em `src/LumenSante/Runtime` controla entrada, saída, interações, sono e cancelamento. Estados de operação devem ser explícitos e liberar somente câmera, foco, colisão ou recursos adquiridos pelo próprio módulo.
- Entrada contextual exige médico ativo, ped existente e estado permitido, proximidade da porta e interação a pé. O fluxo prepara interior/cena/colisão, faz fade e teleport; timeout ou falha restaura a posição externa segura e limpa os recursos do módulo.
- Guardar o ID da ficha de entrada durante a visita. A saída usa sua porta externa mesmo quando dois endereços compartilham o interior. Bloquear a venda do imóvel ocupado até a saída. Se a saída falhar, manter a visita e permitir nova tentativa. Pausa interrompe a atividade sem perder a porta de retorno. Morte, troca ou encerramento invalidam ações antigas antes que possam mover outro ped.
- O serviço distingue oferta publicada, propriedade e imóvel oculto. O runtime limita a entrada ao proprietário e mantém os blips registrados em `StoryBlipVisibility` até a troca de médico ou descarregamento. O renderer carrega os PNGs da pasta do telefone.
- O sono inicia junto à cama. Ao confirmar, fixar o horário alvo e avançar o relógio sob fade, mantendo a posição de origem.

### F7 e captura developer

- Integrar a tecla no `Plugin.OnKeyDown` e atualizar o menu pelo tick, seguindo `MenuHost`/`CharacterMenu`. A ação existente `UniversityRuntime.ShowLocation()` vira item de diagnóstico.
- O formulário captura posição/heading do jogador como valor inicial, aceita nome e ID lógico de layout e registra uma foto da fachada. Confirmação explícita precede qualquer gravação.
- Gravar pacote temporário, validar JSON e PNG e só então mover os arquivos à pasta de exportação. Cancelamento ou erro não deixa ficha incompleta.

## Comportamento observável e critérios de aceite

1. LS Real Estate aparece uma vez na Home e abre sem afetar os apps existentes.
2. O catálogo mostra apenas ofertas publicadas e apresenta nome, tipo, região, descrição, preço e disponibilidade definidos no catálogo.
3. Compra e venda confirmadas atualizam carteira e portfólio uma vez cada, com recuperação idempotente após falha ou reinício.
4. O portfólio persiste por médico, segue a regra aprovada de principal/limite e não mistura dados ao trocar perfis. Compra em um perfil não retira a oferta dos demais e venda a disponibiliza novamente nesse perfil.
5. O mapa identifica ofertas e residências do perfil ativo, o minimapa identifica as próprias e os marcadores são removidos ao trocar perfil ou descarregar o plugin. O atalho e o cabeçalho usam as novas imagens.
6. Entrada e saída funcionam em cada endereço qualificado e falham com retorno seguro quando streaming, colisão ou teleport não se completam.
7. Dormir exige proximidade da cama e médico fora de plantão. Cancelar devolve o controle sem avançar o horário.
8. A cama permite escolher despertar e o sono termina na data/hora e com a apresentação aprovadas, sem travar controles ou personagem.
9. Arquivos inválidos, dados futuros, ofertas indisponíveis e saldo insuficiente não corrompem portfólio, catálogo ou extrato.
10. F7 abre o cadastro conforme a política de acesso aprovada e conserva a ferramenta de coordenadas/heading.
11. Uma ficha e sua imagem são exportadas juntas, com quatro dados residenciais, esquema versionado, caminhos relativos e sem ID de médico/caminho absoluto.
12. Duas fichas com o mesmo `InteriorId` compartilham os pontos internos sem compartilhar nome, porta ou foto.

## Cobertura dos critérios

| Critérios | Implementação | Verificação sem GTA | Verificação no jogo |
|---|---|---|---|
| 1–2 | Registro, catálogo e detalhes | Instância única e filtro de ofertas | Home e navegação |
| 3–4 e 9 | Portfólio e lançamentos atômicos | Falhas de gravação, recompra e troca de perfil | Extrato e reinício |
| 5–6 | Blips e visitas | Revogação, porta de origem e falhas de acesso | Mapa, colisão e retorno |
| 7–8 | Móveis e relógio | Datas e interrupções | Cenas e despertar |
| 10–12 | F7, exportação e layouts | Validação e recarga do pacote | Foto e duas portas distintas |

## Checklist de implementação

- [x] 5 — Integrar os dois PNGs e atualizar os marcadores na compra e na venda.

- [x] Registrar as escolhas aprovadas.
- [x] Definir esquemas separados para ficha, layout, catálogo de ofertas, portfólio e lançamento financeiro.
- [x] Implementar leitura, validação, backup e gravação atômica dos stores; não migrar dados do projeto RPH.
- [x] Integrar o ledger financeiro com comandos idempotentes e recuperação de lançamentos atômicos.
- [x] Registrar app, serviço revogável e ações de compra/venda/portfólio no ciclo de vida do telefone.
- [x] Implementar menus de catálogo, detalhe, confirmação e portfólio conforme as decisões aprovadas.
- [x] Implementar F7, cadastro dos quatro dados e preservação da ação atual de coordenadas.
- [x] Implementar captura PNG e gravação transacional do pacote developer.
- [x] Implementar catálogo/layouts empacotados e fluxo de revisão de exportações para novas releases.
- [x] Implementar blips e limpeza por contexto de médico ativo.
- [x] Implementar entrada/saída com estado explícito, streaming, colisão, fade, timeout e rollback seguro.
- [x] Implementar pontos configuráveis e sono junto à cama com cancelamento.
- [x] Implementar regra aprovada do relógio/sono e cleanup em morte, pausa, cutscene, troca de perfil e unload.
- [x] Atualizar documentação de uso, conteúdo do catálogo e limites conhecidos do Enhanced.

## Validação pelo agente, sem GTA

- [x] 5 — Verificar os PNGs, a troca de perfil, a revenda e a recusa da entrada sem posse.

- [x] Validar IDs, schemas, caminhos, coordenadas, imagens, ofertas, layouts e referências duplicadas.
- [x] Validar isolamento e persistência de portfólios ao recriar stores e trocar IDs de médico.
- [x] Validar disponibilidade independente por médico e retorno da oferta após a venda.
- [x] Validar compra/venda, saldo insuficiente, cancelamento, falha de cada gravação e repetição de `commandId`.
- [x] Validar recuperação de falhas antes e após o commit e impedir cobrança/crédito duplicado.
- [x] Abrir perfis atuais sem arquivo residencial e conferir que os dados originais permanecem legíveis.
- [x] Conferir registro único do app e filtro de ofertas publicadas em `LumenSante.StartupChecks`.
- [x] Simular duas visitas ao mesmo layout por portas diferentes, falha na saída e tentativa de venda durante a visita.
- [x] Validar que apenas o médico ativo expõe ações e blips e que ações retidas são revogadas ao fechar/trocar perfil.
- [x] Validar estados de entrada/saída com adaptador simulado, incluindo timeout, falha de streaming, ped ausente, morte e exceção.
- [x] Validar cálculo de despertar em horários iguais, anteriores e posteriores, passagem de dia e limites do formato aprovado.
- [x] Validar cancelamento e cleanup de sono/interações sem alterar estado financeiro ou de portfólio.
- [x] Validar cadastro, cancelamento sem gravação parcial, PNG, exportação, recarga e layout compartilhado.
- [x] Gerar os pacotes com `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` sem distribuir a DLL de referência.
- [x] Executar `scripts/Validate-Startup.ps1` e registrar resultados e hashes dos pacotes.
- [x] Atualizar `debug/LumenSante.dll` com a DLL Enhanced validada e conferir o hash.

## Validação ingame pelo usuário no Legacy

- [x] Conferir Home, catálogo, detalhe, confirmação, carteira e portfólio no telefone.
- [x] Comprar e vender ofertas de teste; conferir extrato, saldo e persistência após reiniciar o plugin.
- [x] Visitar cada endereço da primeira versão e conferir porta, interior, colisão, heading, saída e iluminação.
- [x] Repetir entrada/saída e testar troca de médico, pausa, morte, cutscene e unload sem câmera/foco/controles presos.
- [x] Conferir os dois logos e a troca dos marcadores de venda e propriedade ao comprar, vender e trocar de médico.
- [x] Pressionar E junto à cama nos dois layouts. Conferir seletor, cancelamento, despertar no mesmo lugar e ausência da ação de banho junto à cama.
- [x] Nos dois interiores e com ambos os modelos de personagem, conferir o aviso perto do box, a posição estável sob o jato, o enquadramento próximo dos ombros, o traje de banho, a água, o vapor e o som. Encerrar com E e por tempo.
- [x] Cancelar com Esc no carregamento e durante o banho. Conferir porta, roupa, acessórios, posição, controles e ausência de efeitos residuais. Repetir o banho.
- [x] Testar horários de sono futuros, iguais e passados, inclusive mudança de dia, segundo a regra aprovada.
- [x] Usar F7 para cadastrar nome, porta, `InteriorId` e foto; conferir arquivos, PNG e recarga do plugin.
- [x] Cadastrar outra residência para um layout existente e confirmar pontos compartilhados com porta/foto independentes.
- [x] Confirmar que uma exportação revisada pode ser incorporada a uma release sem caminho absoluto nem ID de médico.

## Critério de conclusão

Registrar os resultados do roteiro no Legacy. A compatibilidade visual e das natives no Enhanced precisa de confirmação própria.

## Evidências de 29/12/2026

### Fotografias do catálogo

As quatro capturas fornecidas pelo usuário estão em `Assets/real-estate/facades`. A captura do pátio corresponde à marina, a de 12h07min37 a Sandy Shores, a de 12h08min08 a Grapeseed e a de 12h09min17 a Paleto Bay. As quatro prévias foram conferidas no renderizador do app fora do jogo. As ilustrações ficam como alternativa para ofertas sem foto.

Os builds Legacy e Enhanced incluem as imagens. O catálogo tem SHA-256 `7616A6B0822CC1D5099A9C25DEB53FD4199508702751832CC2E163BEDBF84477`. A DLL segue a versão da correção do F6. `scripts/Validate-Startup.ps1` passou com 1.137 verificações. Para atualizar apenas o conteúdo, extrair `artifacts/LS-Real-Estate-Fotos.zip` em `scripts` e recarregar o plugin.

### Correção do F6 para visitar destinos distantes

- O filtro de blips preserva o waypoint ativo. O teleporte aguarda terreno e colisão entre ticks, com cancelamento pelo menu e diagnóstico `Waypoint:` no `startup.log`. Sem chão válido em 15 segundos, a operação termina sem confirmar o deslocamento.
- `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluídos com avisos e zero erros. `scripts/Validate-Startup.ps1` aprovou 1.133 verificações gerais. SHA-256 comum aos dois pacotes de DLL e a `debug/LumenSante.dll` igual a `2512C8E5DE8B65529D1C23C80FABADC2C7E00B2474980A3C18F6AF0E084F9206`.
- [x] No Legacy, marcar uma rua distante no mapa e usar **F6 → Teleport to waypoint** a pé e dirigindo. Confirmar chão, controle do personagem e cancelamento durante o carregamento.

### Publicação de Rancho e Hawick

O catálogo passou a sete imóveis. Rancho Garden House custa GTA$ 90.000, Rancho Corner House custa GTA$ 100.000 e 1143 Hawick Heights custa GTA$ 160.000. Os nomes e preços são escolhas editoriais. As três fichas mantêm IDs, imagens, portas, orientações e interior `low` do F7. O [interior de alto padrão](../concluidas/ls-real-estate-high-end.md) integra a entrega final.

`scripts/Validate-Startup.ps1` aprovou 1.212 verificações, incluindo navegação pelas sete ofertas e renderização das novas prévias. `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram com avisos de ProjectData e NU1900, sem erros. As fotos foram comparadas por SHA-256 com as exportações. Catálogos de ambas as edições com SHA-256 `F6C6FE9C610D9ADB7937AF55571DA7CC971E21AAB39C7B4CD6CEE2AB81A147D6`. DLLs e `debug/LumenSante.dll` com SHA-256 `246976D2338FDC8E217ACA20278B9999BD6AF9691E48A0871E9787D267E11F89`.

- [x] Conferir as três fachadas no telefone e validar entrada e retorno em cada porta de Rancho e Hawick.

### Centro do banho compartilhado por interior

Os dois modelos usam o [centro exportado](../../arquitetura/banho-residencial.md) do masculino em Marina Bay e do feminino em Grapeseed. O deslocamento compensa a origem de cada animação.

`scripts/Validate-Startup.ps1` aprovou 1.164 verificações, incluindo os dois centros com origens distintas. `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram com avisos de ProjectData e NU1900, sem erros. SHA-256 das DLLs Legacy, Enhanced e `debug/LumenSante.dll` igual a `246976D2338FDC8E217ACA20278B9999BD6AF9691E48A0871E9787D267E11F89`.

- [x] Confirmar visualmente o feminino em Marina Bay e o masculino em Grapeseed.

### Retorno do editor e recuperação de sessões residenciais

No Legacy, o último registro do editor às 22h58 UTC foi a tentativa de trocar o modelo. O arquivo de sessão continha coordenadas internas do layout médio. Durante uma visita, a sessão agora grava a porta externa. Para sessões antigas sem identificação da casa, a recuperação prefere a principal entre as casas do mesmo interior, depois a compra mais recente. Sem título disponível, usa a rua do primeiro endereço compatível.

O editor usa fade no interior. Quando o jogador está dentro de uma residência, o retorno aguarda a posição e a colisão na porta antes da restauração do modelo, com limite de 15 segundos. A troca nativa ainda precisa de validação no jogo.

`scripts/Validate-Startup.ps1` aprovou 1.160 verificações, incluindo sessão antiga, salvamento periódico, editor, colisão tardia e tempo limite. `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram com avisos de ProjectData e NU1900, sem erros. SHA-256 das DLLs Legacy, Enhanced e `debug/LumenSante.dll` igual a `B089473CE2EEBF8529ED35B6A5D7812A801EF21F20163D507686C427D58833E4`.

- [x] Carregar o save anterior da marina e verificar porta, controles e relógio.
- [x] Editar dentro dos dois interiores, confirmar uma mudança de modelo, testar descarte e entrar novamente. Recarregar o plugin durante uma visita.

### Câmera traseira nos dois modelos

O [enquadramento do banho](../../arquitetura/banho-residencial.md) segue a captura das 19h56, com câmera horizontal, ombros descobertos e cobertura inferior fora do quadro. As posições do personagem e do jato foram preservadas.

`scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram com avisos de ProjectData e NU1900, sem erros. `scripts/Validate-Startup.ps1` aprovou 1.185 verificações, incluindo o enquadramento em quatro distâncias. SHA-256 das DLLs Legacy, Enhanced e `debug/LumenSante.dll` igual a `665025228EC2F6846CF6FE5C7C0335EAFAB695D71C99DB62F972D1C4129462E2`.

- [x] Conferir o enquadramento traseiro e a aparência nos modelos masculino e feminino, inclusive ao calibrar, encerrar e cancelar.

### Posição salva em Marina Bay

A [calibração de Marina Bay](../../arquitetura/banho-residencial.md) passou a ser o padrão de `mid`, incluindo Paleto. A câmera, a água e o vapor permanecem fixos.

`scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram com avisos de ProjectData e NU1900, sem erros. `scripts/Validate-Startup.ps1` aprovou 1.136 verificações, incluindo as coordenadas exportadas e o isolamento do interior pequeno. SHA-256 das DLLs Legacy, Enhanced e `debug/LumenSante.dll` igual a `797FB78ED6D898B4F5684B1EA79F324DE7A3FAE0BC76A125545922313F857AA5`.

- [x] Conferir o início do banho sem ajuste manual em Marina Bay e Paleto.

### Calibração pelo teclado numérico

O [ajuste durante o banho](../../arquitetura/banho-residencial.md) move a origem da animação com câmera e jato fixos. O arquivo de medições preserva os registros anteriores.

`scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram com avisos de ProjectData e NU1900, sem erros. `scripts/Validate-Startup.ps1` aprovou 1.186 verificações, incluindo repetição, salvamento, duração e restauração dos eixos. SHA-256 das DLLs Legacy, Enhanced e `debug/LumenSante.dll` igual a `C9A056D2455D3D58F31742B9B2F545FEC99CAAD25E7B9578AA3C148B72648ECE`.

- [x] No banho, testar os três eixos e aguardar mais de 45 segundos. Salvar com 5, zerar com 0, sair com E e conferir as coordenadas exportadas.

### Posição do jato no interior médio

A captura de Paleto das 19h20 mostrou o jato junto à barra do box. O recuo passou de 35 cm para 8 cm no interior médio. A estimativa aguarda conferência visual no jogo.

`scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram com avisos de ProjectData e NU1900, sem erros. `scripts/Validate-Startup.ps1` aprovou 1.179 verificações, incluindo o ajuste do jato e a preservação do interior pequeno. SHA-256 das DLLs Legacy, Enhanced e `debug/LumenSante.dll` igual a `A3CE4186C74A0F52B537F689F157A32B64EDB9397331697C4B4B15B993C89903`.

### Banho sem deslocamento

O personagem usa apenas a animação de banho em repetição. A câmera mantém o segundo enquadramento desde o início. A porta permanece fixa. Os critérios de validação acima substituem os anteriores de passagem e mudança de câmera.

`scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram com avisos de ProjectData e NU1900, sem erros. `scripts/Validate-Startup.ps1` aprovou 1.148 verificações, incluindo posição de referência, enquadramento e duração. SHA-256 das DLLs Legacy, Enhanced e `debug/LumenSante.dll` igual a `2663D47CA82747D2C2E12D12AECE6C5D7B3DCD75DDDD740E38407955B3097DAB`.

### Enquadramento do banho

As [prévias da referência](../../arquitetura/banho-residencial.md) orientaram o plano próximo dos ombros durante o banho. A entrada e a saída preservam o plano aberto. A reprodução integral do vídeo ficou indisponível.

`scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram com avisos de ProjectData e NU1900, sem erros. `scripts/Validate-Startup.ps1` aprovou 1.151 verificações, incluindo o campo de visão a 1,20 m, 1,61 m e 2 m. SHA-256 das DLLs Legacy, Enhanced e `debug/LumenSante.dll` igual a `336BD7A188CE87EFF0F3A76ED5816C4766E3F8C2734752A5D6833AB0184A90BA`.

### Desvio da bancada em Paleto

A captura das 18h59 mostra a personagem sobre a pia durante a entrada. A trajetória do interior médio recebeu um desvio lateral progressivo de até 28 cm na entrada e saída. A posição central permanece igual. A tentativa registrou identificadores de água e vapor diferentes de zero.

`scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram com avisos de ProjectData e NU1900, sem erros. `scripts/Validate-Startup.ps1` aprovou 1.132 verificações, incluindo o desvio progressivo e o isolamento do interior pequeno. SHA-256 das DLLs Legacy, Enhanced e `debug/LumenSante.dll` igual a `FBC7C3F8E0FF67E93406C4C094902E54DEF81DF4D84CEA85056FCEB4E2400BDE`.

### Trajetória de entrada e partículas

A captura de Paleto das 18h55 mostra o box vazio durante a entrada. O ajuste gira a trajetória do médico em torno do centro do banho no layout `mid`. Água e vapor retornavam identificadores zero e passam a usar `scr_mp_house` nos dois interiores.

`scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram com avisos de ProjectData e NU1900, sem erros. `scripts/Validate-Startup.ps1` aprovou 1.182 verificações, incluindo a trajetória de Paleto, o centro e o isolamento do layout pequeno. SHA-256 das DLLs Legacy, Enhanced e `debug/LumenSante.dll` igual a `BFE1E5DC4B46B37A5577A316CD31A17EDC5CBFDADBA0596496A56C958CB91635`.

### Ajuste da posição no banho

A captura das 18h50 em Paleto mostra a câmera obstruída durante a entrada. A altura calculada para o banho excedia em 1,03841 m a posição registrada junto ao box. A correção usa uma câmera por interior e separa a altura do médico da dobradiça. A altura do interior pequeno é provisória.

`scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram com avisos de ProjectData e NU1900, sem erros. `scripts/Validate-Startup.ps1` aprovou 1.144 verificações, incluindo a altura em Paleto e a ausência de correção quando já alinhado. SHA-256 das DLLs Legacy, Enhanced e `debug/LumenSante.dll` igual a `C603F0391038D23FDF27C1FCF55678F97EC285C0510324E780754D734BB83881`.

### Retomada do banho residencial

O [estudo do banho](../../arquitetura/banho-residencial.md) documenta as referências, a sincronização pela porta e os ajustes pendentes no jogo. O catálogo instalado continua compatível.

`scripts/Validate-Startup.ps1` aprovou 1.164 verificações, incluindo alcance, ordem da sequência, saída manual e automática. `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram sem erros. Houve avisos NU1900 por SSL e de acesso ao cache ProjectData. SHA-256 de ambos os pacotes DLL e de `debug/LumenSante.dll` igual a `EFF3C4360423736B693CB02393B187C43C354F2FBA0A465F65B4D4B98CC36993`.

### Correção do sono e suspensão do banho

O log do Legacy confirmou a exceção por chave nula em `MenuIcons.Apply` durante a abertura do seletor. O menu agora aceita linhas sem ícone e usa ícones registrados para o despertador. O fade preserva a posição do jogador. O horário é calculado ao confirmar. A localização inicial foi ajustada com base nas [referências de móveis dos interiores](https://github.com/Byte-Labs-Studio/bl_houserobbery/blob/main/data/interiors.lua) e no log do jogador. O alinhamento ainda exige validação no Legacy.

`scripts/Validate-Startup.ps1` passou com 1.173 verificações, incluindo posições de aproximação, exclusão dos pontos relatados e compatibilidade com o catálogo instalado. `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluídos com avisos e sem erros. SHA-256 das DLLs e de `debug/LumenSante.dll` igual a `00A51B1CD27EA2B54BCE0FACDAA19FC664E92EA725828B9D42DEF5842AA6C4CB`. Catálogo de ambos os pacotes com SHA-256 `338D0D27E23C5357F87E226EE0A035C48FF1BB1911DE2BB2582F7A73DF9028BB`.

### Entrada na marina

- O log do Legacy registrou duas tentativas de entrada em `bay`, layout `mid`, às 14h47 e 14h48 UTC. O log antigo não diferenciava busca e espera pelo interior antes de mover o jogador.
- A entrada inicia a cena remota antes da busca, consulta um ponto interno separado da porta e habilita o interior quando necessário. A visita mantém o interior em memória até sair. Falhas registram a etapa e restauram recursos próprios. O limite de viagem passou para 20 segundos. O catálogo instalado continua compatível.
- `scripts/Validate-Startup.ps1` passou com 1.129 verificações, incluindo busca tardia, restauração de flags, tempo limite e cena de terceiros. Builds Release via `scripts/Build-Plugin.ps1 -Edition Legacy` e `-Edition Enhanced` concluídos com avisos. SHA-256 das DLLs e de `debug/LumenSante.dll` igual a `225C36B6862983BD192F78DC4A9992225246604B7CACB9D2F870C743FD327AFD`.
- [x] No Legacy, entrar em 0115 Bay City Avenue, sair e entrar novamente. Conferir o retorno à porta da marina e a liberação dos controles.

### Revisão do app e correção da confirmação

- A tela usa a máscara do telefone e a navegação inferior da ULSA. O cartão de preço e saldo segue o padrão do Maze Bank. Cada região tem ilustração própria na ausência de foto.
- O app descartava cliques com diálogo aberto. Agora encaminha a entrada a `PhoneDialogs.Handle`. O teste percorreu seleção, cancelamento, confirmação da compra, fechamento do recibo, marcação da principal e venda por cliques. A renderização local de Grapeseed foi inspecionada. Conferir no Legacy a interação com o cursor e a posição da barra inferior.
- `scripts/Validate-Startup.ps1` aprovou 1.116 verificações. `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram sem erros. O NuGet emitiu NU1900 ao consultar vulnerabilidades por SSL.
- SHA-256 atual das DLLs Legacy, Enhanced e `debug/LumenSante.dll` igual a `5736866F80CC43F370DA278A3F3558F17EAB713505204BFDD855C2B00F0BF703`.

### Primeira implementação

- `scripts/Validate-Startup.ps1` terminou com 1.122 verificações aprovadas na última execução. `EstateChecks` cobre compras, revenda, falhas de gravação, isolamento, revogação, datas, interrupções simuladas, validação de catálogo e incorporação de exportação em outra instalação. A simulação exercita o controle de cancelamento e tempo limite. A movimentação física e o desenho de blips dependem do jogo.
- `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluídos sem erros. O build Legacy emitiu um aviso de acesso ao cache ProjectData do editor. Nenhum pacote contém ScriptHookVDotNet3.dll.
- SHA-256 das DLLs Legacy, Enhanced e `debug/LumenSante.dll` igual a `5837AA6C649981D7D756A13BE0AB1E9D0A878581FE5727914FF815336A676FB1`.
- SHA-256 de `assets/real-estate/catalog.json` em ambos os pacotes igual a `B3C96000DA3A4687E20461DEF40E44B6918528B42938C006366FDEC0ED442667`.
- Os endereços do piloto e os pontos internos dos dois layouts são candidatos. Conferir alinhamento, altura, colisão e animações no jogo. As quatro ofertas usam uma ilustração até a incorporação de fotos reais via F7. Os nomes de animação foram consultados na [lista de animações](https://gist.github.com/neroxservice/7f98cf4dfe7ece36a0ef8ec43eecfd75).
- [Guia de operação](../../../README.md), [decisão LS Real Estate](../../decisoes/ls-real-estate.md) e [residência por médico](../../decisoes/residencia-e-carro-por-medico.md). Links locais revisados sem script de validação documental no repositório.

## Ajustes finais em 30/12/2026

Usadas as imagens originais em `Assets/phone/estate.png` e `Assets/phone/estate_header.png`. O mapa usa `SafehouseForSale` para ofertas e `Safehouse` para imóveis próprios. O marcador de venda não permite entrada. A prévia renderizada está em `artifacts/LS-Real-Estate-Final.png`.

`scripts/Validate-Startup.ps1` aprovou 1.249 verificações. `scripts/Build-Plugin.ps1` concluiu para Legacy e Enhanced. Ambas as DLLs e a cópia de debug têm SHA-256 `7C2A28461F67A888EAB5BA53C40512E028ECAF235132C1545EE1317CDEF0883B`.

## Entrega final de 30/12/2026

Implementação conjunta em `624903b`. O usuário pediu o encerramento das três milestones após os ajustes dos marcadores e das logos. As marcações de aceite não indicam observação individual de cada cenário. O ambiente de jogo identificado foi GTA V Legacy. A validação no Enhanced ficou restrita ao build e à inspeção do pacote. As fachadas de Integrity Way e Wild Oats são ilustrações provisórias.

- `scripts/Validate-Startup.ps1` aprovou 1.249 verificações. Builds Legacy e Enhanced concluídos.
- `powershell -NoProfile -ExecutionPolicy RemoteSigned -File scripts/Build-Plugin.ps1 -Edition Enhanced -OutputDir release` gerou `release/LumenSante.dll` e `release/LumenSante.zip`. O pacote Legacy está em `artifacts/LS-Real-Estate-Final-Legacy.zip`.
- Os dois ZIPs foram extraídos e conferidos. Cada um contém 72 arquivos, incluindo as duas logos e nove fachadas, sem a DLL de referência. SHA-256 da DLL final em ambas as edições e em debug `FA183E00C4B1555A3676274336E1197D868264025CE14BFEA4FBDDB55D3DC137`.
- Links e índices locais verificados sem `scripts/Validate-Docs.ps1`, ausente no repositório.
